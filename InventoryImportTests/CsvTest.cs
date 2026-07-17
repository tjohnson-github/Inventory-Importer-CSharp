using LibInventoryImport;

namespace InventoryImportTests
{
    [TestClass]
    [DeploymentItem("TestFiles")]
    public class CsvTest
    {
        [TestMethod]
        public void TestCsvExcelEquality()
        {
            MappingTest.AssertEqual(
                Table.ReadFile("CsvTest.xlsx"),
                Table.ReadFile("CsvTest.csv")
            );
        }

        [TestMethod]
        public void TestSerialize()
        {
            Table original = Table.ReadFile("CsvTest.csv");

            original.ToString();

            using StringReader stringReader = new(original.ToString());

            Table copy = CSV.ReadFromStream(stringReader);

            MappingTest.AssertEqual(
                original,
                copy
            );
        }
    }
}
