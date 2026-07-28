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
        Importer importer = TestUtil.CreateImporter();
        SnapshotTest(
            importer,
            "MapperInput.csv",
            "MapperSnapshot.csv",
            Department.GARDEN_SUPPLIES,
            [ new(0, 1), new(0, 2), new(3, 3), new(4, 3), new(12, 3) ],
            importer.locations[0]
        );
    }

    [TestMethod]
    public void AdvancedMapping()
    {
        Importer importer = TestUtil.CreateImporter();
        SnapshotTest(
            importer,
            "MapperInputAdvanced.csv",
            "MapperSnapshotAdvanced.csv",
            Department.GARDEN_SUPPLIES,
            [new(0, 1), new(0, 2)],
            importer.locations[0]
        );
    }

    private static void SnapshotTest(Importer importer, string inputFilename, string snapshotFilename, Department department, HashSet<Address> expectedWarnings, params Location[] locations)
    {
        Table sourceTable = Table.ReadFile(inputFilename);

        Mapping? mapping = importer.GetMapping(sourceTable);

        Assert.IsNotNull(mapping);

        Mapper mapper = new(sourceTable, mapping, importer.vendors[0], department, TaxCode.TX, locations);

        MappedTable outputTable = Mapping.Map(
            DateTime.Parse("05/20/2025"),
            [mapper],
            importer.prePricedItems
        ).First().Value;

        Console.WriteLine(outputTable);

        Table snapshot = Table.ReadFile(snapshotFilename);

        Console.WriteLine(string.Join(
            ", ",
            outputTable.warnings.Select(a => $"{a.Key}: {a.Value}")
        ));

        foreach (Address address in expectedWarnings)
        {
            if (!outputTable.warnings.ContainsKey(address))
            {
                Assert.Fail($"outputTable didn't have a warning at {address}");
            }
        }

        foreach ((Address address, _) in outputTable.warnings)
        {
            if (!expectedWarnings.Contains(address))
            {
                Assert.Fail($"Didn't expect there to be a warning at {address}");
            }
        }

        TestUtil.AssertEqual(snapshot, outputTable);
    }
}
