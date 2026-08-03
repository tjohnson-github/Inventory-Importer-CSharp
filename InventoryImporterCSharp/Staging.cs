using Google;
using LibInventoryImport;
using System.Collections.ObjectModel;
using System.Configuration;
using System.Windows;

namespace InventoryImporterCSharp
{
    public class Staging
    {
        public required ObservableCollection<VendorFile> VendorFiles { get; set; } = [];

        private static readonly string standardMappingsSpreadsheetId = ConfigurationManager.AppSettings.Get("standardMappingsSpreadsheetId")
            ?? throw new ConfigurationErrorsException("standardMappingsSpreadsheetId");

        private static readonly string advancedMappingsSpreadsheetId = ConfigurationManager.AppSettings.Get("advancedMappingsSpreadsheetId")
            ?? throw new ConfigurationErrorsException("advancedMappingsSpreadsheetId");

        private static readonly string prePricedItemsSpreadsheetId = ConfigurationManager.AppSettings.Get("prePricedItemsSpreadsheetId")
           ?? throw new ConfigurationErrorsException("prePricedItemsSpreadsheetId");

        private static readonly string sqlConnectionString = ConfigurationManager.AppSettings.Get("sqlConnectionString")
            ?? throw new ConfigurationErrorsException("sqlConnectionString");

        public string StandardMappingsUri => $"https://docs.google.com/spreadsheets/d/{standardMappingsSpreadsheetId}";

        public string AdvancedMappingsUri => $"https://docs.google.com/spreadsheets/d/{advancedMappingsSpreadsheetId}";

        public static readonly Importer importer;

        static Staging()
        {
            try
            {
                importer = Importer.Create(
                    standardMappingsSpreadsheetId,
                    advancedMappingsSpreadsheetId,
                    prePricedItemsSpreadsheetId,
                    sqlConnectionString
                );
            }
            catch (Exception e)
            {
                MessageBox.Show(
                    $"Details: {e}",
                    "Error loading mappings, pre-priced items, vendors and/or locations.",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );

                throw e;
            }
        }

        public Staging()
        {
            AssignMappings();
        }

        public void UpdateMappings()
        {
            importer.RefreshMappings(standardMappingsSpreadsheetId, advancedMappingsSpreadsheetId);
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
