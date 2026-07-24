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

            while (!stoppingToken.IsCancellationRequested)
            {
                if (logger.IsEnabled(LogLevel.Information))
                {
                    logger.LogInformation("Worker running at: {time}", DateTimeOffset.Now);
                    DoWork(importer);
                }
                await Task.Delay(300000, stoppingToken);
            }
        }

        private void DoWork(Importer importer)
        {
            DateTime dateTime = DateTime.Now;

            using ImapClient imapClient = new();
            imapClient.Connect("imap.gmail.com", 993);
            imapClient.Authenticate(options.Value.GmailUsername, options.Value.GmailPassword);

            using SmtpClient smtpClient = new();
            smtpClient.Connect("smtp.gmail.com", 587);
            smtpClient.Authenticate(options.Value.GmailUsername, options.Value.GmailPassword);

            IList<UniqueId> uids = RetrieveEmailUids(imapClient, options.Value.Alias);

            List<KeyValuePair<string, Table>> attachments = RetrieveAttachments(imapClient, uids);

            if (attachments.Count != 0)
            {
                IEnumerable<Mapper> mappers = GetMappers(importer, attachments);

                if (mappers.Count() != 0)
                {
                    Dictionary<Location, MappedTable> outputTables = Mapping.Map(dateTime, mappers, importer.prePricedItems);

                    if (outputTables.Count != 0)
                    {
                        if (outputTables.Count > 1)
                        {
                            throw new Exception("Expected no more than one output table!");
                        }

                        Console.WriteLine(outputTables.Values.First());

                        /* Notify(
                            smtpClient,
                            outputTables.Values.First(),
                            options.Value.Alias,
                            options.Value.SubscriberEmail
                        ); */
                    }
                }
            }

            IMailFolder all = imapClient.GetFolder(SpecialFolder.All)
                ?? throw new NullReferenceException("imapClient.GetFolder(SpecialFolder.All)");

            imapClient.Inbox.Open(FolderAccess.ReadWrite);

            foreach (UniqueId uid in uids)
            {
                imapClient.Inbox.MoveTo(uid, all);
            }
        }

        private static IList<UniqueId> RetrieveEmailUids(ImapClient client, string alias)
        {
            SearchQuery query = SearchQuery.ToContains(alias);

            IMailFolder all = client.GetFolder(SpecialFolder.All)
                ?? throw new NullReferenceException("client.GetFolder(SpecialFolder.All)");

            all.Open(FolderAccess.ReadWrite);
            client.Inbox.Open(FolderAccess.ReadWrite);

            return client.Inbox.Search(query);
        }

        private static List<KeyValuePair<string, Table>> RetrieveAttachments(ImapClient client,IList<UniqueId> uids)
        {
            List<KeyValuePair<string, Table>> attachments = [];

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

                                    attachments.Add(new(filename, table));
                                }

                                break;
                        }
                    }
                }
            }

            return attachments;
        }

        private static IEnumerable<Mapper> GetMappers(Importer importer, List<KeyValuePair<string, Table>> attachments)
        {
            IEnumerable<Mapper?> mappers = attachments.Select((attachment) =>
            {
                Mapping? mapping = importer.mappings.FirstOrDefault(
                    mapping => mapping?.Matches(attachment.Value)
                        ?? throw new NullReferenceException("mapping"),
                    null
                );

                Mapper? mapper = null;

                if (mapping != null)
                {
                    FilenameUtil.GuessMappingParameters(
                        importer,
                        attachment.Key,
                        out Department department,
                        out Vendor vendor,
                        out string vendorName
                    );

                    mapper = new(
                         attachment.Value,
                         mapping,
                         vendor,
                         department,
                         TaxCode.TX,
                         [ dummyLocation ]
                     );
                }

                return mapper;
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

            Console.WriteLine("Sent to " + subscriberEmail);
        }
    }
}
