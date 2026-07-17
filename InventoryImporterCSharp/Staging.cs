using LibInventoryImport;
using System.Collections.ObjectModel;
using System.Configuration;

namespace InventoryImporterCSharp
{
    public class Staging
    {
        public required ObservableCollection<VendorFile> VendorFiles { get; set; } = [];

        private static readonly string standardMappingsSpreadsheetId = ConfigurationManager.AppSettings.Get("standardMappingsSpreadsheetId")
            ?? throw new ConfigurationErrorsException("standardMappingsSpreadsheetId");

        private static readonly string advancedMappingsSpreadsheetId = ConfigurationManager.AppSettings.Get("advancedMappingsSpreadsheetId")
            ?? throw new ConfigurationErrorsException("advancedMappingsSpreadsheetId");

        private static readonly string sqlConnectionString = ConfigurationManager.AppSettings.Get("sqlConnectionString")
            ?? throw new ConfigurationErrorsException("sqlConnectionString");

        public static readonly Importer importer = new(
            standardMappingsSpreadsheetId,
            advancedMappingsSpreadsheetId,
            sqlConnectionString
        );

        public Staging()
        {
            AssignMappings();
        }

        public void UpdateMappings()
        {
            importer.mappings = Mapping.GetMappings(standardMappingsSpreadsheetId, advancedMappingsSpreadsheetId);
            AssignMappings();
        }

        public void AssignMappings()
        {
            List<VendorFile> vendorFiles = [.. VendorFiles];

            VendorFiles.Clear();

            foreach (VendorFile vendorFile in vendorFiles)
            {
                vendorFile.FindMapping();
                VendorFiles.Add(vendorFile);
            }
        }
    }
}
