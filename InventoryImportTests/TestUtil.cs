using LibInventoryImport;

namespace InventoryImportTests
{
    public static class TestUtil
    {
        public static void AssertEqual(Table expected, Table actual)
        {
            string tablesString = $"{Environment.NewLine}Expected:{Environment.NewLine}{expected}{Environment.NewLine}Actual:{Environment.NewLine}{actual}";

            Assert.AreEqual(
                expected.RowCount,
                actual.RowCount,
                $"Expected {expected.RowCount} rows, got {actual.RowCount}{tablesString}"
            );

            Assert.AreEqual(
                expected.columnCount,
                actual.columnCount,
                $"Expected {expected.columnCount} columns, got {actual.columnCount}{tablesString}"
            );

            List<string> differences = [];

            for (int rowIndex = 0; rowIndex < expected.RowCount; rowIndex++)
            {
                for (int columnIndex = 0; columnIndex < expected.columnCount; columnIndex++)
                {
                    Address address = new(columnIndex, rowIndex);
                    string expectedCell = expected[address].Replace("\r\n", "\n");
                    string actualCell = actual[address].Replace("\r\n", "\n");

                    if (!expectedCell.Equals(actualCell))
                    {
                        differences.Add($"{address}: Expected {expectedCell}, got {actualCell}");
                    }
                }
            }

            Assert.HasCount(
                0,
                differences,
                $"{string.Join(Environment.NewLine, differences)}{tablesString}"
            );
        }

        public static Importer CreateImporter()
            => Importer.Create(
                Excel.ReadFile("JFGC Formatting Rubrics.xlsx")
                    .Select(worksheet => worksheet.Value),
                Excel.ReadFile("JFGC Single Product Multiple Rows Transformer.xlsx"),
                Excel.ReadFile("Quality 2026.xlsx")
                    .Select(worksheet => worksheet.Value),
                [ new("001010", "ARETT"), new("001011", "lksjhlfkjshdfkljhsf")],
                [ new("0", "Olney") ]
            );
    }
}
