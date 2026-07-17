using ClosedXML.Excel;
using LibInventoryImport;

namespace InventoryImportTests;

[TestClass]
[DeploymentItem("TestFiles")]
public class MappingTest
{
    static readonly string standardMappingsSpreadsheetId = "1VQ1VjEOhKf-h_-4yqCqcrgsnSzFc9sFrUctkM4Vg20Q";
    static readonly string advancedMappingsSpreadsheetId = "1AGsshYKzQZR8XDQbTTnfnjBafUcOJkKxi19cXrK2SQA";

    [TestMethod]
    public void BasicMapping()
    {
        SnapshotTest(
            "Arett-767_Garden Supplies-25.xlsx",
            "Inv-2025-767_garden supplies_25--Olney-SQL Full.xlsx",
            Department.GARDEN_SUPPLIES,
            new("001010", "ARETT"),
            new Location("0", "Olney")
        );
    }

    private static void SnapshotTest(string inputFilename, string snapshotFilename, Department department, Vendor vendor, params Location[] locations)
    {
        List<Mapping> mappings = Mapping.GetMappings(standardMappingsSpreadsheetId, advancedMappingsSpreadsheetId);

        using XLWorkbook workbook = new(inputFilename);
        IXLWorksheet worksheet = workbook.Worksheets.First();
        Table sourceTable = Table.CreateFromExcelSpreadsheet(worksheet);

        Mapping? mapping = mappings.FirstOrDefault(mapping => mapping.Matches(sourceTable), null);

        Assert.IsNotNull(mapping);

        Mapper mapper = new(sourceTable, mapping, vendor, department, TaxCode.TX, locations);

        Table outputTable = Mapping.Map(
            DateTime.Parse("05/20/2025"),
            [mapper]
        ).First().Value;

        using XLWorkbook snapshotWorkbook = new(snapshotFilename);
        IXLWorksheet snapshotWorksheet = snapshotWorkbook.Worksheets.First();
        Table snapshot = Table.CreateFromExcelSpreadsheet(snapshotWorksheet);

        AssertEqual(snapshot, outputTable);
    }

    private static void AssertEqual(Table expected, Table actual)
    {
        Assert.AreEqual(expected.RowCount, actual.RowCount);
        Assert.AreEqual(expected.columnCount, actual.columnCount);
        for (int rowIndex = 0; rowIndex < expected.RowCount; rowIndex++)
        {
            for (int columnIndex = 0; columnIndex < expected.columnCount; columnIndex++)
            {
                if ((OutputColumn)columnIndex == OutputColumn.PROF_DAT_1)
                {
                    continue;
                }

                Address address = new(columnIndex, rowIndex);
                string expectedCell = expected[address];
                string actualCell = actual[address];
                Assert.AreEqual(expectedCell, actualCell, $"at {address}");
            }
        }
    }
}
