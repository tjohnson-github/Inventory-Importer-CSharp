using DocumentFormat.OpenXml.Spreadsheet;
using FuzzySharp;
using Microsoft.Data.SqlClient;

namespace LibInventoryImport
{
    public class Importer
    {
        public List<Mapping> mappings;
        public List<Vendor> vendors;
        public List<Location> locations;
        public Dictionary<string, decimal> prePricedItems;

        public Importer(
            string standardMappingsSpreadsheetId,
            string advancedMappingsSpreadsheetId,
            string prePricedItemsSpreadsheetId,
            string sqlConnectionString
        )
        {
            IEnumerable<Table> standardMappingsTables = GoogleSheets.ReadGoogleSheets(standardMappingsSpreadsheetId)
                .Select(worksheet => worksheet.Value);

            IEnumerable<KeyValuePair<string, Table>> advancedMappingsTables = GoogleSheets.ReadGoogleSheets(advancedMappingsSpreadsheetId);

            mappings = Mapping.GetMappings(
                standardMappingsTables,
                advancedMappingsTables
            );

            prePricedItems = PrePricedItem.GetPrePricedItems(
                GoogleSheets.ReadGoogleSheets(prePricedItemsSpreadsheetId)
                .Select(worksheet => worksheet.Value)
            );

            using SqlConnection connection = new(sqlConnectionString);
            connection.Open();
            vendors = [.. Vendor.GetVendors(connection)];
            locations = [.. Location.GetLocations(connection)];
        }

        public void RefreshMappings(
            string standardMappingsSpreadsheetId,
            string advancedMappingsSpreadsheetId
        )
        {
            IEnumerable<Table> standardMappingsTables = GoogleSheets.ReadGoogleSheets(standardMappingsSpreadsheetId)
                .Select(worksheet => worksheet.Value);

            IEnumerable<KeyValuePair<string, Table>> advancedMappingsTables = GoogleSheets.ReadGoogleSheets(advancedMappingsSpreadsheetId);

            mappings = Mapping.GetMappings(
                standardMappingsTables,
                advancedMappingsTables
            );
        }

        public void GuessMappingParameters(string filename, out Department department, out Vendor vendor, out string vendorName)
        {
            string name = Path.GetFileNameWithoutExtension(filename);

            string[] bigParts = name.Split("_");
            vendorName = bigParts[0].Split("-")[0];
            string deptNumberString = bigParts[^1].Split("-")[^1];

            if (int.TryParse(deptNumberString, out int deptNumber))
            {
                department = (Department)deptNumber;
            }
            else
            {
                department = Department.CUT_FLOWERS;
            }

            int bestRatio = int.MinValue;
            vendor = default;

            for (int vendorIndex = 0; vendorIndex < vendors.Count; vendorIndex++)
            {
                int ratio = Fuzz.PartialRatio(vendorName.ToUpper(), vendors[vendorIndex].NAM.ToUpper());

                if (ratio > bestRatio)
                {
                    bestRatio = ratio;
                    vendor = vendors[vendorIndex];
                }
            }
        }
    }
}
