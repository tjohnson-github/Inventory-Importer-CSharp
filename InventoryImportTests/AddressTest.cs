using LibInventoryImport;

namespace InventoryImportTests
{
    [TestClass]
    public sealed class AddressTest
    {
        [TestMethod]
        public void Parses()
        {
            Address address = new("B10");
            Assert.AreEqual(1, address.columnIndex);
            Assert.AreEqual(9, address.rowIndex);
        }

        [TestMethod]
        public void DoesntParse()
        {
            Assert.Throws<FormatException>(() => { Address address = new("B"); });
            Assert.Throws<FormatException>(() => { Address address = new("10"); });
            Assert.Throws<FormatException>(() => { Address address = new("+"); });
            Assert.Throws<FormatException>(() => { Address address = new("A3, B10"); });
        }
    }
}
