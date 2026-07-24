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
    }
}
