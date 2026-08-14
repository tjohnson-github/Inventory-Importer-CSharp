using LibInventoryImport;

namespace InventoryImportTests
{
    [TestClass]
    public sealed class MarkupTest
    {
        [TestMethod]
        public void MarksUp()
        {
            Assert.AreEqual(9.99m, Markup.CalculateMarkup(3.48m, Department.CUT_FLOWERS));
            Assert.AreEqual(10.99m, Markup.CalculateMarkup(3.49m, Department.CUT_FLOWERS));
        }

        [TestMethod]
        public void MarksUpZero()
        {
            Assert.AreEqual(0, Markup.CalculateMarkup(0, Department.CUT_FLOWERS));
        }

        [TestMethod]
        public void HigherMarkupMeansHigherPrice()
        {
            int higherPriceCount = 0;

            for (decimal i = 0.03m; i < 20; i += 0.03m)
            {
                decimal lowerBound = Markup.CalculateMarkup(i, Department.CUT_FLOWERS);
                decimal value = Markup.CalculateMarkup(i, Department.PUMPKINS);

                if (value > lowerBound)
                {
                    higherPriceCount++;
                }

                Assert.IsGreaterThanOrEqualTo(lowerBound, value);
            }

            Assert.IsGreaterThan(0, higherPriceCount);
        }
    }
}
