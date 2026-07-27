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
        public void RetrivesTables()
        {
            BodyBuilder builder = new();
            MimeEntity attachment = builder.Attachments.Add("CsvTest.csv");

            Tuple<MimeMessage, string, MimeEntity> a
                = new(null, null, attachment);

            List<Tuple<MimeMessage, string, MimeEntity, Table>> tables
                = Worker.RetrieveTables([a]);

            Assert.HasCount(1, tables);

            MappingTest.AssertEqual(
                Table.ReadFile("CsvTest.csv"),
                tables[0].Item4
            );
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
