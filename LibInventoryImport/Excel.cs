using ClosedXML.Excel;

namespace LibInventoryImport
{
    public static class Excel
    {
        public static void WriteFile(Table table, string filename)
        {
            using XLWorkbook workbook = ToExcelWorkbook(table);
            workbook.SaveAs(filename);
        }

        public static Table ReadFile(string filename)
        {
            using XLWorkbook workbook = new(filename);
            IXLWorksheet worksheet = workbook.Worksheets.First();

            return CreateFromExcelSpreadsheet(worksheet);
        }

        public static Table ReadFromStream(Stream stream)
        {
            using XLWorkbook workbook = new(stream);
            IXLWorksheet worksheet = workbook.Worksheets.First();

            return CreateFromExcelSpreadsheet(worksheet);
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

            return Table.Create(data);
        }

        public static XLWorkbook ToExcelWorkbook(Table table)
        {
            XLWorkbook workbook = new();
            IXLWorksheet worksheet = workbook.AddWorksheet();

            for (int rowIndex = 0; rowIndex < table.RowCount; rowIndex++)
            {
                for (int columnIndex = 0; columnIndex < table.columnCount; columnIndex++)
                {
                    worksheet.Cell(rowIndex + 1, columnIndex + 1).Value = table[new(columnIndex, rowIndex)];
                }
            }

            return workbook;
        }
    }
}
