using ClosedXML.Excel;
using Google.Apis.Auth.OAuth2;
using Google.Apis.Services;
using Google.Apis.Sheets.v4;
using Google.Apis.Sheets.v4.Data;

namespace LibInventoryImport
{
    public class Table
    {
        public readonly int columnCount;
        public int RowCount => data.Count;
        private readonly List<List<string>> data;

        public Table(int columnCount, List<List<string>> data)
        {
            this.columnCount = columnCount;
            this.data = data;
        }

        public void AddRow(List<string> row)
        {
            data.Add(row);
        }

        public static IEnumerable<KeyValuePair<string, Table>> CreateFromGoogleSheet(string spreadsheetId)
        {
            GoogleCredential credential = GoogleCredential.GetApplicationDefault()
                .CreateScoped([ SheetsService.Scope.SpreadsheetsReadonly ]);

            using SheetsService sheetsService = new(new BaseClientService.Initializer()
            {
                HttpClientInitializer = credential,
                ApplicationName = "InventoryImporter"
            });

            Spreadsheet spreadsheet = sheetsService.Spreadsheets.Get(spreadsheetId).Execute();

            foreach (Google.Apis.Sheets.v4.Data.Sheet sheet in spreadsheet.Sheets)
            {
                ValueRange valueRange = sheetsService.Spreadsheets.Values.Get(
                    spreadsheetId,
                    sheet.Properties.Title
                ).Execute();

                yield return new(sheet.Properties.Title, Create(valueRange.Values));
            }
        }

        public static Table CreateFromExcelSpreadsheet(IXLWorksheet worksheet)
        {
            IXLCell lastCell = worksheet.LastCellUsed();
            int rowCount = lastCell.WorksheetRow().RowNumber();
            int columnCount = lastCell.WorksheetColumn().ColumnNumber();

            IList<IList<object>> data = [];
            for (int rowIndex = 0; rowIndex < rowCount; rowIndex++)
            {
                List<object> row = [];
                for (int columnIndex = 0; columnIndex < columnCount; columnIndex++)
                {
                    row.Add(worksheet.Cell(rowIndex + 1, columnIndex + 1).GetString());
                }
                data.Add(row);
            }

            return Create(data);
        }

        public XLWorkbook ToWorksheet()
        {
            XLWorkbook workbook = new();
            IXLWorksheet worksheet = workbook.AddWorksheet();

            for (int rowIndex = 0; rowIndex < RowCount; rowIndex++)
            {
                List<string> row = data[rowIndex];
                for (int columnIndex = 0; columnIndex < columnCount; columnIndex++)
                {
                    worksheet.Cell(rowIndex + 1, columnIndex + 1).Value = row[columnIndex];
                }
            }

            return workbook;
        }

        public string this[Address address]
        {
            get
            {
                if (address.rowIndex >= RowCount)
                {
                    return string.Empty;
                }

                List<string> row = data[address.rowIndex];

                if (address.columnIndex >= row.Count)
                {
                    return string.Empty;
                }

                return row[address.columnIndex];
            }
        }

        public static Table Create(IList<IList<object>> data)
        {
            int rowCount = data.Count;
            int columnCount = data.Select(row => row.Count).Max();

            List<List<string>> outputData = [.. data.Select(
                row => row.Select(
                    cell => cell?.ToString()?.Trim() ?? string.Empty
                ).ToList()
            )];

            return new Table(columnCount, outputData);
        }
        public override string ToString()
        {
            return string.Join(
                Environment.NewLine,
                data.Select(row => string.Join(",", row))
            );
        }
    }
}
