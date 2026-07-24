using LibInventoryImport;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Net.Smtp;
using MailKit.Search;
using Microsoft.Extensions.Options;
using MimeKit;

namespace EmailImporter
{
    public class Worker(ILogger<Worker> logger, IOptions<AppSettings> options) : BackgroundService
    {
        private static readonly Location dummyLocation = new("Dummy LOC_ID", "Dummy DESCR");

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            Importer importer = new(
                options.Value.StandardMappingsSpreadsheetId,
                options.Value.AdvancedMappingsSpreadsheetId,
                options.Value.PrePricedItemsSpreadsheetId,
                options.Value.SqlConnectionString
            );

            Dictionary<string, Vendor> vendorsByEmail = options.Value.VendorSettings
                .Select(pair => new KeyValuePair<string, Vendor>(
                    pair.Key,
                    importer.vendors.First(v => v.VEND_NO.Equals(pair.Value.VendorNumber))
                ))
                .ToDictionary();

            while (!stoppingToken.IsCancellationRequested)
            {
                if (logger.IsEnabled(LogLevel.Information))
                {
                    logger.LogInformation("DoWork started at {time}.", DateTimeOffset.Now);
                    string result = DoWork(importer, vendorsByEmail);
                    logger.LogInformation("DoWork finished at {time}. {result}.", DateTimeOffset.Now, result);
                }
                await Task.Delay(300000, stoppingToken);
            }
        }

        private string DoWork(Importer importer, Dictionary<string, Vendor> vendorsByEmail)
        {
            string result;

            DateTime dateTime = DateTime.Now;

            using ImapClient imapClient = new();
            imapClient.Connect("imap.gmail.com", 993);
            imapClient.Authenticate(options.Value.GmailUsername, options.Value.GmailPassword);

            using SmtpClient smtpClient = new();
            smtpClient.Connect("smtp.gmail.com", 587);
            smtpClient.Authenticate(options.Value.GmailUsername, options.Value.GmailPassword);

            IList<UniqueId> uids = RetrieveEmailUidsFromInbox(imapClient, options.Value.Alias);

            if (uids.Count == 0)
            {
                return $"No emails processed.";
            }

            List<Tuple<string, string, Table>> attachments = RetrieveAttachments(imapClient, uids);

            if (attachments.Count != 0)
            {
                IEnumerable<Mapper> mappers = GetMappers(importer, attachments, options.Value.VendorSettings, vendorsByEmail);

                if (mappers.Count() != 0)
                {
                    Dictionary<Location, MappedTable> outputTables = Mapping.Map(dateTime, mappers, importer.prePricedItems);

                    if (outputTables.Count != 0)
                    {
                        if (outputTables.Count > 1)
                        {
                            throw new Exception("Expected no more than one output table!");
                        }

                        Notify(
                            smtpClient,
                            outputTables.Values.First(),
                            options.Value.Alias,
                            options.Value.SubscriberEmail
                        );

                        result = "Notified subscriber.";
                    }
                    else
                    {
                        result = "No output tables generated.";
                    }
                }
                else
                {
                    result = "No mappers generated.";
                }
            }
            else
            {
                result = "No attachments processed.";
            }

            IMailFolder all = imapClient.GetFolder(SpecialFolder.All)
                ?? throw new NullReferenceException("imapClient.GetFolder(SpecialFolder.All)");

            foreach (UniqueId uid in uids)
            {
                imapClient.Inbox.MoveTo(uid, all);
            }

            return result;
        }

        private static IList<UniqueId> RetrieveEmailUidsFromInbox(ImapClient client, string alias)
        {
            SearchQuery query = SearchQuery.ToContains(alias);
            client.Inbox.Open(FolderAccess.ReadWrite);
            return client.Inbox.Search(query);
        }

        private static List<Tuple<string, string, Table>> RetrieveAttachments(ImapClient client, IList<UniqueId> uids)
        {
            List<Tuple<string, string, Table>> attachments = [];

            foreach (UniqueId uid in uids)
            {
                MimeMessage message = client.Inbox.GetMessage(uid);

                foreach (MimeEntity bodyPart in message.BodyParts)
                {
                    if (bodyPart.IsAttachment && bodyPart.ContentDisposition?.FileName is string filename)
                    {
                        string extension = Path.GetExtension(filename);
                        switch (extension)
                        {
                            case ".xlsx":
                            case ".xlsm":
                            case ".xltx":
                            case ".xltm":
                            case ".csv":

                                bool base64 = bodyPart.Headers
                                    .FirstOrDefault(header => header.Id == HeaderId.ContentTransferEncoding)?.Value
                                    == "base64";

                                using (MemoryStream stream = new())
                                {
                                    bodyPart.WriteTo(FormatOptions.Default, stream, true);
                                    stream.Seek(0L, SeekOrigin.Begin);

                                    Table table;

                                    if (base64)
                                    {
                                        using StreamReader streamReader = new(stream);
                                        byte[] decoded = Convert.FromBase64String(streamReader.ReadToEnd());
                                        using MemoryStream decodedStream = new(decoded);
                                        table = Table.ReadStream(decodedStream, extension);
                                    }
                                    else
                                    {
                                        table = Table.ReadStream(stream, extension);
                                    }

                                    attachments.Add(new(
                                        ((MailboxAddress)message.From.First(m => m is MailboxAddress)).Address,
                                        filename,
                                        table
                                    ));
                                }

                                break;
                        }
                    }
                }
            }

            return attachments;
        }

        private IEnumerable<Mapper> GetMappers(
            Importer importer,
            List<Tuple<string, string, Table>> attachments,
            Dictionary<string, VendorSettings> vendorInfos,
            Dictionary<string, Vendor> vendorsByEmail
        )
        {
            IEnumerable<Mapper?> mappers = attachments.Select((attachment) =>
            {
                if (
                    vendorInfos.TryGetValue(attachment.Item1, out VendorSettings? vendorSettings)
                    && vendorsByEmail.TryGetValue(attachment.Item1, out Vendor? vendor)
                )
                {
                    Mapping? mapping = importer.mappings.FirstOrDefault(
                        mapping => mapping?.Matches(attachment.Item3)
                            ?? throw new NullReferenceException("mapping"),
                        null
                    );

                    Mapper? mapper = null;

                    if (mapping != null)
                    {
                        mapper = new(
                             attachment.Item3,
                             mapping,
                             vendor
                                ?? throw new NullReferenceException("vendor"),
                             vendorSettings?.Department
                                ?? throw new NullReferenceException("vendorSettings"),
                             TaxCode.TX,
                             [dummyLocation]
                        );
                    }
                    else if (logger.IsEnabled(LogLevel.Warning))
                    {
                        logger.LogWarning("No mapping found for {filename} despite the fact that vendor settings were found for {email}", attachment.Item2, attachment.Item1);
                    }

                    return mapper;
                }
                else if (logger.IsEnabled(LogLevel.Information))
                {
                    logger.LogInformation("No vendor settings found for {email}", attachment.Item1);
                }

                return null;
            });

            return mappers
                .Where(mapper => mapper != null)
                .Select(mapper => mapper ?? throw new NullReferenceException("mapper"));
        }

        private static void Notify(SmtpClient client, MappedTable outputTable, string alias, string subscriberEmail)
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(null, alias));
            message.To.Add(new MailboxAddress(null, subscriberEmail));
            message.Subject = "New vendor files";

            BodyBuilder builder = new()
            {
                TextBody = "One or more new vendor files were received by vendorconf@johnsonsflorists.com. Their staged counterpart has been attached to this email."
            };

            using MemoryStream stream = new();
            using StreamWriter writer = new(stream);
            CSV.WriteToStream(outputTable, writer);
            stream.Seek(0, SeekOrigin.Begin);
            builder.Attachments.Add("staged.csv", stream.ToArray(), new("text", "csv"));

            message.Body = builder.ToMessageBody();

            client.Send(message);
        }
    }
}
