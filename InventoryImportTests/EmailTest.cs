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
            MimeEntity attachment = builder.Attachments.Add(filename);

            MimeMessage mimeMessage = new();
            mimeMessage.From.Add(new MailboxAddress(null, "test@test"));

            Tuple<MimeMessage, string, MimeEntity> a
                = new(mimeMessage, filename, attachment);

            List<Tuple<MimeMessage, string, MimeEntity, Table>> tables
                = Worker.RetrieveTables([a]);

            Assert.HasCount(1, tables);

            TestUtil.AssertEqual(
                Table.ReadFile(filename),
                tables[0].Item4
            );

            Dictionary<string, VendorSettings> vendorSettings = [];
            vendorSettings.Add("test@test", new VendorSettings()
            {
                Department = Department.GARDEN_SUPPLIES,
                VendorNumber = importer.vendors[0].VEND_NO,
                TaxCode = TaxCode.TX
            });

            Dictionary<string, Vendor> vendorsByEmail = Worker.GetVendorsByEmail(importer, vendorSettings);

            List<Tuple<MimeMessage, string, MimeEntity, Mapper>> mappers
                = Worker.GetMappers(null, importer, tables, vendorSettings, vendorsByEmail);

            Assert.HasCount(1, mappers);
        }

        [TestMethod]
        public void CreatesEmail()
        {
            MimeMessage message = Worker.CreateMessage(
                new(0, [[]]),
                [],
                "testemail@somedomain.com",
                "testemail2@somedomain.com"
            );

            Assert.AreEqual(
                "testemail2@somedomain.com",
                ((MailboxAddress)message.To.First()).Address
            );

            Assert.HasCount(
               1,
              message.Attachments
            );

            Assert.AreEqual("testemail@somedomain.com", Worker.GetFromEmail(message));
        }
    }
}
