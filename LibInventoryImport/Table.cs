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

        public void SetRow(int index, List<string> row)
        {
            data[index] = row;
        }

        public void AddRow(List<string> row)
        {
            data.Add(row);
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

        public static Table ReadFile(string filename)
            => Path.GetExtension(filename) switch
            {
                ".xlsx" or ".xlsm" or ".xltx" or ".xltm" => Excel.ReadFile(filename).First().Value,
                _ => CSV.ReadFile(filename)
            };

        public static Table ReadStream(Stream stream, string extension)
            => extension switch
            {
                ".xlsx" or ".xlsm" or ".xltx" or ".xltm" => Excel.ReadFromStream(stream).First().Value,
                _ => CSV.ReadStream(stream)
            };

        public override string ToString()
        {
            using StringWriter stringWriter = new();
            CSV.WriteToStream(this, stringWriter);
            return stringWriter.ToString();
        }
    }
}
