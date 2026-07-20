using ClosedXML.Excel;
using LibInventoryImport;

namespace InventoryImportTests;

[TestClass]
[DeploymentItem("TestFiles")]
public class MappingTest
{
    [TestMethod]
    public void BasicMapping()
    {
        SnapshotTest(
            "Arett-767_Garden Supplies-25.xlsx",
            "Inv-2025-767_garden supplies_25--Olney-SQL Partial.csv",
            Department.GARDEN_SUPPLIES,
            new("001010", "ARETT"),
            new Location("0", "Olney")
        );
    }

    private static void SnapshotTest(string inputFilename, string snapshotFilename, Department department, Vendor vendor, params Location[] locations)
    {
        Table table = Excel.ReadFile("JFGC Formatting Rubrics.xlsx");

        List<Mapping> mappings = Mapping.GetMappings([table], []);

        Table sourceTable = Table.ReadFile(inputFilename);

        Mapping? mapping = mappings.FirstOrDefault(mapping => mapping.Matches(sourceTable), null);

        Assert.IsNotNull(mapping);

        Mapper mapper = new(sourceTable, mapping, vendor, department, TaxCode.TX, locations);

        Table outputTable = Mapping.Map(
            DateTime.Parse("05/20/2025"),
            [mapper]
        ).First().Value;

        Table snapshot = Table.ReadFile(snapshotFilename);

        AssertEqual(snapshot, outputTable);
    }

    public static void AssertEqual(Table expected, Table actual)
    {
        Assert.AreEqual(expected.RowCount, actual.RowCount);
        Assert.AreEqual(expected.columnCount, actual.columnCount);
        for (int rowIndex = 0; rowIndex < expected.RowCount; rowIndex++)
        {
            for (int columnIndex = 0; columnIndex < expected.columnCount; columnIndex++)
            {
                Address address = new(columnIndex, rowIndex);
                string expectedCell = expected[address];
                string actualCell = actual[address];
                Assert.AreEqual(expectedCell, actualCell, $"at {address}");
            }
        }
    }
}
