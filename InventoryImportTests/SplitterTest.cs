using LibInventoryImport;

namespace InventoryImportTests
{
    [TestClass]
    public class SplitterTest
    {
        [TestMethod]
        public void Splits()
        {
            int total = 0;
            foreach (int amount in Splitter.Split(413, 12))
            {
                Assert.IsGreaterThanOrEqualTo(34, amount);
                Assert.IsLessThanOrEqualTo(35, amount);
                total += amount;
            }
            Assert.AreEqual(413, total);
        }
    }
}
