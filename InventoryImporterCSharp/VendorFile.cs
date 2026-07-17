using ClosedXML.Excel;
using LibInventoryImport;
using System.IO;

namespace InventoryImporterCSharp
{
    public class VendorFile
    {
        public string Filename { get; set; }

        public Table sourceTable;

        public Mapping? mapping;

        public string vendorName;

        public List<Location> locations = [];

        public string MappingName => mapping?.Name ?? "No mapping found!";

        public Vendor Vendor { get; set; }
        public Department Department { get; set; }
        public string Locations => locations.Any() ? string.Join(", ", locations) : "No locations selected!";
        public TaxCode TaxCode { get; set; }

        public VendorFile(string filename)
        {
            Filename = filename;
            sourceTable = Table.ReadFile(filename);

            FindMapping();

            Staging.importer.GuessMappingParameters(filename, out Department department, out Vendor vendor, out vendorName);
            Department = department;
            Vendor = vendor;
        }

        public void FindMapping()
        {
            mapping = Staging.importer.mappings.FirstOrDefault(
                mapping => mapping.Matches(sourceTable),
                null
            );
        }

        public override string ToString() => Filename;
    }
}
