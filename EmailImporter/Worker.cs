using FuzzySharp;
using FuzzySharp.PreProcess;
using LibInventoryImport;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Net.Smtp;
using MailKit.Search;
using Microsoft.Extensions.Options;
using MimeKit;
using System.Text;

namespace EmailImporter
{
    public class Worker(ILogger<Worker> logger, IOptions<AppSettings> options) : BackgroundService
    {
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                if (logger.IsEnabled(LogLevel.Information))
                {
                    logger.LogInformation("Loading mappings, pre-priced items, vendors and locations...");
                }

                Importer importer = Importer.Create(
                    options.Value.StandardMappingsSpreadsheetId,
                    options.Value.AdvancedMappingsSpreadsheetId,
                    options.Value.PrePricedItemsSpreadsheetId,
                    options.Value.SqlConnectionString
                );

                Dictionary<string, Vendor> vendorsByEmail = GetVendorsByEmail(
                    importer,
                    options.Value.VendorSettings
                );

                while (!stoppingToken.IsCancellationRequested)
                {
                    if (logger.IsEnabled(LogLevel.Information))
                    {
                        logger.LogInformation("DoWork started at {time}.", DateTimeOffset.Now);
                    }

                    string result = DoWork(importer, vendorsByEmail);

                    if (logger.IsEnabled(LogLevel.Information))
                    {
                        logger.LogInformation("DoWork finished at {time}. {result}", DateTimeOffset.Now, result);
                    }

                    await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
                }
            }
            catch (OperationCanceledException)
            {
                // When the stopping token is canceled, for example, a call made from services.msc,
                // we shouldn't exit with a non-zero exit code. In other words, this is expected...
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "{Message}", ex.Message);
                Environment.Exit(1);
            }
        }

        public static Dictionary<string, Vendor> GetVendorsByEmail(Importer importer, Dictionary<string, VendorSettings> vendorSettings)
            => vendorSettings
                .Select(pair => new KeyValuePair<string, Vendor>(
                    pair.Key,
                    importer.vendors.First(v => v.VEND_NO.Equals(pair.Value.VendorNumber))
                ))
                .ToDictionary();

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

            List<Tuple<MimeMessage, string, MimeEntity>> attachments = RetrieveAttachments(imapClient, uids);

            if (attachments.Count != 0)
            {
                List<Tuple<MimeMessage, string, MimeEntity, Table>> tables = RetrieveTables(attachments);
                List<Tuple<MimeMessage, string, MimeEntity, Mapper>> mappers = GetMappers(logger, importer, tables, options.Value.VendorSettings, vendorsByEmail);

                if (mappers.Count() != 0)
                {
                    Dictionary<Location, MappedTable> outputTables = Mapping.Map(
                        dateTime,
                        mappers.Select(mapper => mapper.Item4),
                        importer.prePricedItems
                    );

                    if (outputTables.Count != 0)
                    {
                        Dictionary<string, MappedTable> outputTablesByFilename = FilenameUtil.AssignNames(
                            dateTime,
                            attachments.Select(attachment => attachment.Item2),
                            outputTables
                        );

                        Notify(
                            smtpClient,
                            outputTablesByFilename,
                            mappers,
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
                if (logger.IsEnabled(LogLevel.Information))
                {
                    logger.LogInformation("Moved {uid} to All Mail folder", uid);
                }
            }

            return result;
        }

        private static IList<UniqueId> RetrieveEmailUidsFromInbox(ImapClient client, string alias)
        {
            SearchQuery query = SearchQuery.ToContains(alias);
            client.Inbox.Open(FolderAccess.ReadWrite);
            return client.Inbox.Search(query);
        }

        private List<Tuple<MimeMessage, string, MimeEntity>> RetrieveAttachments(ImapClient client, IList<UniqueId> uids)
        {
            List<Tuple<MimeMessage, string, MimeEntity>> attachments = [];

            foreach (UniqueId uid in uids)
            {
                MimeMessage message = client.Inbox.GetMessage(uid);

                if (message.HtmlBody == null)
                {
                    if (logger.IsEnabled(LogLevel.Information))
                    {
                        logger.LogInformation(
                            "Skipping {message} (body parts: {bodyPartCount}) because it lacked html...",
                            message.Subject,
                            message.BodyParts.Count()
                        );
                    }
                    continue;
                }

                if (logger.IsEnabled(LogLevel.Information))
                {
                    logger.LogInformation(
                        "Retrieving attachments from {message} (body parts: {bodyPartCount})...",
                        message.Subject,
                        message.BodyParts.Count()
                    );
                }

                foreach (MimeEntity bodyPart in message.BodyParts)
                {
                    string? filename = bodyPart.ContentDisposition?.FileName ?? bodyPart.ContentType.Name;

                    if (!bodyPart.IsAttachment)
                    {
                        if (logger.IsEnabled(LogLevel.Information))
                        {
                            logger.LogInformation(
                                "Ignoring body part {bodyPart} because it isn't an attachment",
                                filename ?? bodyPart.ContentType.ToString()
                            );
                        }
                        continue;
                    }
                    else if (filename is null)
                    {
                        if (logger.IsEnabled(LogLevel.Information))
                        {
                            logger.LogInformation(
                                "Ignoring body part {bodyPart} because it doesn't have a filename",
                                bodyPart.ContentType.ToString()
                            );
                        }
                    }
                    else
                    {
                        string extension = Path.GetExtension(filename).ToLower();
                        switch (extension)
                        {
                            case ".xlsx":
                            case ".xlsm":
                            case ".xltx":
                            case ".xltm":
                            case ".csv":

                                if (logger.IsEnabled(LogLevel.Information))
                                {
                                    logger.LogInformation("Added {filename}", filename);
                                }

                                attachments.Add(new(
                                    message,
                                    filename,
                                    bodyPart
                                ));

                                break;

                            default:
                                if (logger.IsEnabled(LogLevel.Information))
                                {
                                    logger.LogInformation("Ignoring attachment {filename} due to its extension", filename);
                                }
                                break;
                        }
                    }
                }
            }

            return attachments;
        }

        public static List<Tuple<MimeMessage, string, MimeEntity, Table>> RetrieveTables(List<Tuple<MimeMessage, string, MimeEntity>> attachments)
        {
            List<Tuple<MimeMessage, string, MimeEntity, Table>> tables = [];

            foreach ((MimeMessage message, string filename, MimeEntity attachment) in attachments)
            {
                bool base64 = attachment.Headers
                    .FirstOrDefault(header => header.Id == HeaderId.ContentTransferEncoding)?.Value
                    == "base64";

                using MemoryStream stream = new();

                IMimeContent content = ((MimePart)attachment).Content
                    ?? throw new NullReferenceException("Content");
                content.DecodeTo(stream);

                stream.Seek(0L, SeekOrigin.Begin);

                Table table = Table.ReadStream(stream, Path.GetExtension(filename));

                tables.Add(new(
                    message,
                    filename,
                    attachment,
                    table
                ));
            }

            return tables;
        }


        public static List<Tuple<MimeMessage, string, MimeEntity, Mapper>> GetMappers(
            ILogger<Worker> logger,
            Importer importer,
            List<Tuple<MimeMessage, string, MimeEntity, Table>> tables,
            Dictionary<string, VendorSettings> vendorInfos,
            Dictionary<string, Vendor> vendorsByEmail
        )
        {
            List<Tuple<MimeMessage, string, MimeEntity, Mapper>> mappers = [];

            foreach ((MimeMessage message, string filename, MimeEntity attachment, Table table) in tables)
            {
                string email = GetFromEmail(message);

                if (
                    vendorInfos.TryGetValue(email, out VendorSettings? vendorSettings)
                    && vendorsByEmail.TryGetValue(email, out Vendor? vendor)
                )
                {
                    if (vendorSettings.ForceHeader is List<string> header)
                    {
                        table.SetRow(0, header);
                    }

                    if (importer.GetMapping(table) is Mapping mapping)
                    {
                        Location location = importer.locations.MaxBy(location
                            => Fuzz.WeightedRatio(
                                location.DESCR,
                                message.HtmlBody
                                    ?? throw new NullReferenceException("message.HtmlBody"),
                                PreprocessMode.Full
                            )
                        ) ?? throw new NullReferenceException("importer.locations.MaxBy");

                        mappers.Add(new(
                            message,
                            filename,
                            attachment,
                            new(
                                 table,
                                 mapping,
                                 vendor
                                    ?? throw new NullReferenceException("vendor"),
                                 vendorSettings?.Department
                                    ?? throw new NullReferenceException("vendorSettings"),
                                 vendorSettings?.TaxCode
                                    ?? throw new NullReferenceException("vendorSettings"),
                                 [location]
                            )
                       ));
                    }
                    else if (logger.IsEnabled(LogLevel.Warning))
                    {
                        logger.LogWarning("No mapping found for {filename} despite the fact that vendor settings were found for {email}", filename, email);
                    }
                }
                else if (logger.IsEnabled(LogLevel.Information))
                {
                    logger.LogInformation("No vendor settings found for {email}", email);
                }
            }

            return mappers;
        }

        public static MimeMessage CreateMessage(Dictionary<string, MappedTable> outputTables, List<Tuple<MimeMessage, string, MimeEntity, Mapper>> mappers, string alias, string subscriberEmail)
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(null, alias));
            message.To.Add(new MailboxAddress(null, subscriberEmail));
            message.Subject = "New vendor files";

            StringBuilder stringBuilder = new();
            stringBuilder.AppendLine("One or more new vendor files were received by vendorconf@johnsonsflorists.com. These files and their staged counterpart has been attached to this email.");

            BodyBuilder builder = new();

            foreach (
                IGrouping<MimeMessage, Tuple<MimeMessage, string, MimeEntity, Mapper>> grouping
                in mappers.GroupBy(m => m.Item1)
            )
            {
                stringBuilder.AppendLine();
                stringBuilder.AppendLine($"Email '{grouping.Key.Subject}' received from {GetFromEmail(grouping.Key)} at {grouping.Key.Date}:");

                using MemoryStream stream = new();
                using StreamWriter writer = new(stream);
                writer.Write(grouping.Key.HtmlBody);
                writer.Flush();
                builder.Attachments.Add($"{grouping.Key.Subject}.html", stream.ToArray(), new("text", "html"));

                foreach ((_, string filename, MimeEntity attachment, Mapper mapper) in grouping)
                {
                    stringBuilder.AppendLine($"Attachment: {filename} (vendor {mapper.vendor}, department {(int)mapper.department}, tax code {mapper.taxCode})");
                    builder.Attachments.Add(attachment);
                }
            }

            foreach ((string filename, MappedTable outputTable) in outputTables)
            {
                if (outputTable.warnings.Any())
                {
                    stringBuilder.AppendLine();
                    stringBuilder.AppendLine($"Warnings in {filename}:");
                    foreach ((Address address, string warning) in outputTable.warnings)
                    {
                        stringBuilder.AppendLine($"{address}: {warning}");
                    }
                }

                using MemoryStream stream = new();
                using StreamWriter writer = new(stream);
                CSV.WriteToStream(outputTable, writer);
                writer.Flush();

                builder.Attachments.Add(filename, stream.ToArray(), new("text", "csv"));
            }

            builder.TextBody = stringBuilder.ToString();
            message.Body = builder.ToMessageBody();

            return message;
        }

        private void Notify(SmtpClient client, Dictionary<string, MappedTable> outputTables, List<Tuple<MimeMessage, string, MimeEntity, Mapper>> mappers, string alias, string subscriberEmail)
        {
            MimeMessage message = CreateMessage(outputTables, mappers, alias, subscriberEmail);
            client.Send(message);
        }

        public static string GetFromEmail(MimeMessage message)
            => ((MailboxAddress)message.From.First(m => m is MailboxAddress)).Address;
    }
}
