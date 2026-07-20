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
            "MapperInput.csv",
            "MapperSnapshot.csv",
            Department.GARDEN_SUPPLIES,
            new("001010", "ARETT"),
            new Location("0", "Olney")
        );
    }

    private static void SnapshotTest(string inputFilename, string snapshotFilename, Department department, Vendor vendor, params Location[] locations)
    {
        Table standardMappingsTable = new(7, [
            ["Test",     "UPC", "Qty Ord.", "Description", "Cost", "Retail", "Image Url"],
            [string.Empty, "1",       "13",           "3",    "4",      "5",        "14"],
        ]);

        List<Mapping> mappings = Mapping.GetMappings([standardMappingsTable], []);

        Table prePricedItemsTable = Excel.ReadFile("Quality 2026.xlsx");

        Table sourceTable = Table.ReadFile(inputFilename);

        Mapping? mapping = mappings.FirstOrDefault(mapping => mapping.Matches(sourceTable), null);

        Dictionary<string, decimal> prePricedItems = PrePricedItem.GetPrePricedItems([prePricedItemsTable]);

        Assert.IsNotNull(mapping);

        Mapper mapper = new(sourceTable, mapping, vendor, department, TaxCode.TX, locations);

        Table outputTable = Mapping.Map(
            DateTime.Parse("05/20/2025"),
            [mapper],
            prePricedItems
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
