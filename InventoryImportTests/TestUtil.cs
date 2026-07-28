using LibInventoryImport;

namespace InventoryImportTests
{
    public static class TestUtil
    {
        public static void AssertEqual(Table expected, Table actual)
        {
            Assert.AreEqual(expected.RowCount, actual.RowCount);
            Assert.AreEqual(expected.columnCount, actual.columnCount);
            for (int rowIndex = 0; rowIndex < expected.RowCount; rowIndex++)
            {
                for (int columnIndex = 0; columnIndex < expected.columnCount; columnIndex++)
                {
                    Address address = new(columnIndex, rowIndex);
                    string expectedCell = expected[address].Replace("\r\n", "\n");
                    string actualCell = actual[address].Replace("\r\n", "\n");

                    Assert.AreEqual(expectedCell, actualCell, $"at {address}");
                }
            }
        }

        public static Importer CreateImporter()
            => Importer.Create(
                Excel.ReadFile("JFGC Formatting Rubrics.xlsx")
                    .Select(worksheet => worksheet.Value),
                Excel.ReadFile("JFGC Single Product Multiple Rows Transformer.xlsx"),
                Excel.ReadFile("Quality 2026.xlsx")
                    .Select(worksheet => worksheet.Value),
                [ new("001010", "ARETT") ],
                [ new("0", "Olney") ]
            );
    }
}
