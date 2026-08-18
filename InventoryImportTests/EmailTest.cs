using EmailImporter;
using LibInventoryImport;
using MimeKit;

namespace InventoryImportTests
{
    [TestClass]
    [DeploymentItem("TestFiles")]
    public sealed class EmailTest
    {
        [TestMethod]
        public void RetrivesTablesCSV()
        {
            RetrivesTables("MapperInput.csv");
        }

        [TestMethod]
        public void RetrivesTablesExcel()
        {
            RetrivesTables("MapperInput.xlsx");
        }

        public void RetrivesTables(string filename)
        {
            Importer importer = TestUtil.CreateImporter();

            BodyBuilder builder = new();
            builder.HtmlBody = "<html></html>";
            MimeEntity attachment = builder.Attachments.Add(filename);

            MimeMessage mimeMessage = new(
                [new MailboxAddress(null, "from@test")],
                [new MailboxAddress(null, "to@test")],
                "Test Subject",
                builder.ToMessageBody()
            );


            List<Tuple<MimeMessage, string, MimeEntity>> attachments = [
                new(mimeMessage, filename, attachment)
            ];

            List<Tuple<MimeMessage, string, MimeEntity, Table>> tables
                = Worker.RetrieveTables(attachments);

            Assert.HasCount(1, tables);

            TestUtil.AssertEqual(
                Table.ReadFile(filename),
                tables[0].Item4
            );

            Dictionary<string, VendorSettings> vendorSettings = [];
            vendorSettings.Add("from@test", new VendorSettings()
            {
                Department = Department.GARDEN_SUPPLIES,
                VendorNumber = importer.vendors[0].VEND_NO,
                TaxCode = TaxCode.TX
            });

            Dictionary<string, Vendor> vendorsByEmail = Worker.GetVendorsByEmail(importer, vendorSettings);

            List<Tuple<MimeMessage, string, MimeEntity, Mapper>> mappers
                = Worker.GetMappers(null, importer, tables, vendorSettings, vendorsByEmail);

            Assert.HasCount(1, mappers);

            DateTime dateTime = DateTime.Now;

            Dictionary<Location, MappedTable> outputTables = Mapping.Map(
                DateTime.Now,
                mappers.Select(mapper => mapper.Item4),
                importer.prePricedItems
            );

            Assert.HasCount(1, outputTables);

            Dictionary<string, MappedTable> outputTablesByFilename = FilenameUtil.AssignNames(
                dateTime,
                attachments.Select(attachment => attachment.Item2),
                outputTables
            );

            Assert.HasCount(1, outputTablesByFilename);

            MimeMessage message = Worker.CreateMessage(
                outputTablesByFilename,
                mappers,
                "testemail@somedomain.com",
                "testemail2@somedomain.com"
            );

            Assert.HasCount(3, message.Attachments);

            Assert.AreEqual("testemail@somedomain.com", Worker.GetFromEmail(message));
        }
    }
}
