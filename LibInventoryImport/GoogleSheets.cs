using Google.Apis.Auth.OAuth2;
using Google.Apis.Services;
using Google.Apis.Sheets.v4;
using Google.Apis.Sheets.v4.Data;

namespace LibInventoryImport
{
    public static class GoogleSheets
    {
        public static IEnumerable<KeyValuePair<string, Table>> ReadGoogleSheets(string spreadsheetId)
        {
            GoogleCredential credential = GoogleCredential.GetApplicationDefault()
                .CreateScoped([SheetsService.Scope.SpreadsheetsReadonly]);

            using SheetsService sheetsService = new(new BaseClientService.Initializer()
            {
                HttpClientInitializer = credential,
                ApplicationName = "InventoryImporter"
            });

            Spreadsheet spreadsheet = sheetsService.Spreadsheets.Get(spreadsheetId).Execute();

            foreach (Sheet sheet in spreadsheet.Sheets)
            {
                ValueRange valueRange = sheetsService.Spreadsheets.Values.Get(
                    spreadsheetId,
                    sheet.Properties.Title
                ).Execute();

                yield return new(sheet.Properties.Title, Table.Create(valueRange.Values));
            }
        }
    }
}
