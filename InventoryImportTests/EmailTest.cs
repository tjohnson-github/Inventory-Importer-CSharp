using EmailImporter;
using LibInventoryImport;
using MimeKit;

namespace InventoryImportTests
{
    [TestClass]
    public sealed class EmailTest
    {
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

            Assert.AreEqual("testemail@somedomain.com", Worker.GetFromEmail(message));
        }
    }
}
