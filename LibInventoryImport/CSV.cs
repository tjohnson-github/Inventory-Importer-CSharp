using System.Text;

namespace LibInventoryImport
{
    public static class CSV
    {
        public static void WriteFile(Table table, string filename)
        {
            using StreamWriter streamWriter = new(filename);
            WriteToStream(table, streamWriter);
        }

        public static void WriteToStream(Table table, TextWriter stream)
        {
            for (int rowIndex = 0; rowIndex < table.RowCount; rowIndex++)
            {
                for (int columnIndex = 0; columnIndex < table.columnCount; columnIndex++)
                {
                    if (columnIndex != 0)
                    {
                        stream.Write(",");
                    }

                    EscapeField(table[new(columnIndex, rowIndex)], stream);
                }

                stream.WriteLine();
            }
        }

        public static Table ReadFile(string filename)
        {
            using StreamReader streamReader = new(filename);
            return ReadTextReader(streamReader);
        }

        public static Table ReadStream(Stream stream)
        {
            using StreamReader streamReader = new(stream);
            return ReadTextReader(streamReader);
        }

        public static Table ReadTextReader(TextReader reader)
        {
            List<List<string>> data = [];

            List<string> row = [];
            StringBuilder field = new();
            UnescapeState unescapeState = UnescapeState.READY;

            void FlushField()
            {
                row.Add(field.ToString().Trim());
                unescapeState = UnescapeState.READY;
                field.Clear();
            }

            void FlushRow()
            {
                while (row.Count != 0 && row[^1].Length == 0)
                {
                    row.RemoveAt(row.Count - 1);
                }

                data.Add(row);
                row = [];
            }

            void ReadLf()
            {
                int backslashN = reader.Read();
                if (backslashN != '\n')
                {
                    throw new FormatException($"Expected CR to be followed by LF; got {(backslashN == -1 ? "end of file" : (char)backslashN)}");
                }
            }

            int c;
            do
            {
                c = reader.Read();

                switch (unescapeState)
                {
                    case UnescapeState.READY:
                        switch (c)
                        {
                            case '\r':
                                ReadLf();
                                FlushRow();
                                break;
                            case '\n':
                            case -1:
                                FlushRow();
                                break;
                            case '"':
                                unescapeState = UnescapeState.UNESCAPING;
                                break;
                            case ',':
                                FlushField();
                                break;
                            default:
                                unescapeState = UnescapeState.NOT_UNESCAPING;
                                field.Append((char)c);
                                break;
                        }
                        break;

                    case UnescapeState.NOT_UNESCAPING:
                        switch (c)
                        {
                            case ',':
                                FlushField();
                                break;
                            case '\r':
                                ReadLf();
                                FlushField();
                                FlushRow();
                                break;
                            case '\n':
                            case -1:
                                FlushField();
                                FlushRow();
                                break;
                            default:
                                field.Append((char)c);
                                break;
                        }
                        break;

                    case UnescapeState.UNESCAPING:
                        switch (c)
                        {
                            case '"':
                                unescapeState = UnescapeState.REACHED_RIGHT_DOUBLE_QUOTE;
                                break;
                            case -1:
                                throw new FormatException("Unexpected end of file in escaped field!");
                            default:
                                field.Append((char)c);
                                break;
                        }
                        break;

                    case UnescapeState.REACHED_RIGHT_DOUBLE_QUOTE:
                        switch (c)
                        {
                            case '"':
                                unescapeState = UnescapeState.UNESCAPING;
                                field.Append('"');
                                break;
                            case ',':
                                FlushField();
                                break;
                            case '\r':
                                ReadLf();
                                FlushField();
                                FlushRow();
                                break;
                            case '\n':
                            case -1:
                                FlushField();
                                FlushRow();
                                break;
                            default:
                                throw new FormatException($"Unexpected character {c} after escaped field!");
                        }
                        break;
                }
            } while (c != -1);

            // if the file ends with a line break, the code above generates an extra row which needs to be removed
            if (data[^1].Count == 0)
            {
                data.RemoveAt(data.Count - 1);
            }

            int columnCount = data.Count == 0
                ? 0
                : data.Select(row => row.Count).Max();

            return new(columnCount, data);
        }

        private enum UnescapeState
        {
            READY,
            NOT_UNESCAPING,
            UNESCAPING,
            REACHED_RIGHT_DOUBLE_QUOTE
        }

        public static void EscapeField(string str, TextWriter writer)
        {
            bool escapingNeeded = str.Any(c => c switch
            {
                '\r' or '\n' or '"' or ',' => true,
                _ => false
            });

            if (escapingNeeded)
            {
                writer.Write('"');
                foreach (char c in str)
                {
                    writer.Write(c == '"' ? "\"\"" : c);
                }
                writer.Write('"');
            }
            else
            {
                writer.Write(str);
            }
        }
    }
}
