using DocumentFormat.OpenXml.InkML;
using Microsoft.Data.SqlClient;

namespace LibInventoryImport
{
    public class Importer(
        List<Mapping> mappings,
        List<Vendor> vendors,
        List<Location> locations,
        Dictionary<string, decimal> prePricedItems
    )
    {
        public List<Mapping> mappings = mappings;
        public List<Vendor> vendors = vendors;
        public List<Location> locations = locations;
        public Dictionary<string, decimal> prePricedItems = prePricedItems;

        public static Importer Create(
            string standardMappingsSpreadsheetId,
            string advancedMappingsSpreadsheetId,
            string prePricedItemsSpreadsheetId,
            string sqlConnectionString
        )
        {
            using SqlConnection connection = new(sqlConnectionString);
            connection.Open();
            List<Vendor> vendors = [.. Vendor.GetVendors(connection)];
            List<Location> locations = [.. Location.GetLocations(connection)];

            return Create(
                GoogleSheets.ReadGoogleSheets(standardMappingsSpreadsheetId)
                    .Select(worksheet => worksheet.Value),
                GoogleSheets.ReadGoogleSheets(advancedMappingsSpreadsheetId),
                GoogleSheets.ReadGoogleSheets(prePricedItemsSpreadsheetId)
                    .Select(worksheet => worksheet.Value),
                vendors,
                locations
            );
        }

        public static Importer Create(
            IEnumerable<Table> standardMappingsTables,
            IEnumerable<KeyValuePair<string, Table>> advancedMappingsTables,
            IEnumerable<Table> prePricedItemsTables,
            List<Vendor> vendors,
            List<Location> locations
        )
        {
            return new(
                Mapping.GetMappings(
                    standardMappingsTables,
                    advancedMappingsTables
                ),
                vendors,
                locations,
                PrePricedItem.GetPrePricedItems(
                    prePricedItemsTables
                )
            );
        }

        public Mapping? GetMapping(Table vendorFile)
            => mappings.FirstOrDefault(
                mapping => mapping?.Matches(vendorFile)
                    ?? throw new NullReferenceException("mapping"),
                null
            );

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
