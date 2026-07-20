using System.Diagnostics;
using System.Text.RegularExpressions;

namespace LibInventoryImport
{
    public class Mapping
    {
        public static readonly List<string> headerRow = [.. Enum.GetNames<OutputColumn>()];
        public static readonly int destinationColumnCount = headerRow.Count;

        public string vendorName = string.Empty;
        public string rubricName = string.Empty;

        public int headerRowCount = 1;
        public int rowsPerLineItem = 1;

        public List<Header> headers = [];

        public Dictionary<OutputColumn, Source> sources = [];

        public string Name => (vendorName == null)
            ? rubricName
            : ((rubricName == null)
                ? vendorName
                : $"{vendorName} {rubricName}"
            );

        public readonly struct Header
        {
            public readonly Address address;
            public readonly string str;
            public readonly Func<string, bool> match;

            public Header(Address address, string str, Func<string, bool> match)
            {
                this.address = address;
                this.str = str;
                this.match = match;
            }

            public override string ToString() =>
               $"{address} {str}";
        }

        public class Source
        {
            public readonly Address[] addresses;
            public readonly Regex? regex;

            public Source(Regex? regex = null, params Address[] addresses)
            {
                this.addresses = addresses;
                this.regex = regex;
            }

            public override string ToString() =>
               $"[{string.Join(", ", addresses)}]{((regex == null) ? "" : $" {regex}")}";
        }

        public static List<Mapping> GetMappings(
            IEnumerable<Table> standardMappingsTables,
            IEnumerable<KeyValuePair<string, Table>> advancedMappingsTables
        )
        {
            IOrderedEnumerable<Mapping> standardMappings = standardMappingsTables
                .SelectMany(GetStandardMappings)
                .OrderByDescending(mapping => mapping.headers.Count);

            IOrderedEnumerable<Mapping> advancedMappings = advancedMappingsTables
                .Select(pair => GetAdvancedMapping(pair.Key, pair.Value))
                .OrderByDescending(mapping => mapping.headers.Count);

            return [.. standardMappings, .. advancedMappings];
        }

        public static IEnumerable<Mapping> GetStandardMappings(Table table)
        {
            Address first = new(0, 0);

            for (first.rowIndex = 0; first.rowIndex < table.RowCount; first.rowIndex += 2)
            {
                first.columnIndex = 0;
                Address second = new(0, first.rowIndex + 1);

                string vendorName = table[first];
                string rubricName = table[second];

                if (vendorName.Equals(string.Empty) && rubricName.Equals(string.Empty))
                {
                    continue;
                }

                Mapping mapping = new()
                {
                    vendorName = vendorName,
                    rubricName = rubricName
                };

                for (int columnIndex = 1; columnIndex < table.columnCount; columnIndex++)
                {
                    first.columnIndex = columnIndex;
                    second.columnIndex = columnIndex;

                    if (columnIndex >= table.columnCount)
                    {
                        throw new ArgumentException($"Table row didn't end with a STOP! at row {first}");
                    }

                    string sourceName = table[first];

                    if (sourceName.Equals("STOP"))
                    {
                        break;
                    }

                    string destinationName = table[second];

                    Address sourceAdress = new(columnIndex - 1, 0);
                    if (int.TryParse(destinationName, out int destinationOneBasedColumnIndex))
                    {
                        if (destinationOneBasedColumnIndex >= 1 && destinationOneBasedColumnIndex <= 13)
                        {
                            mapping.sources.Add(
                                (OutputColumn)(destinationOneBasedColumnIndex - 1),
                                new(null, sourceAdress)
                            );
                        }
                    }
                    else if (!destinationName.Equals(string.Empty))
                    {
                        throw new ArgumentException($"Invalid destination column \"{destinationName}\"! at {second}");
                    }

                    mapping.headers.Add(new(sourceAdress, sourceName, header => header.Equals(sourceName)));
                }

                yield return mapping;
            }
        }

        public static Mapping GetAdvancedMapping(string name, Table table)
        {
            int headerRowCount = int.Parse(table[new(0, 1)]);
            int rowsPerLineItem = int.Parse(table[new(1, 1)]);

            List<Header> headers = [];
            Dictionary<OutputColumn, Source> sources = [];

            Mapping mapping = new()
            {
                headerRowCount = headerRowCount,
                rowsPerLineItem = rowsPerLineItem,
                rubricName = name
            };

            Address address = new(3, 1);
            for (; address.rowIndex < table.RowCount; address.rowIndex++)
            {
                string sourceAddressesString = table[new(address.columnIndex + 1, address.rowIndex)];

                IEnumerable<Address> sourceAddresses = sourceAddressesString
                    .Split(",")
                    .Select<string, Address>(sourceAddressString => new(sourceAddressString.Trim()));

                string regexString = table[new(address.columnIndex + 2, address.rowIndex)];
                Regex regex = new(regexString);

                switch (table[address])
                {
                    case "Key":
                        if (sourceAddresses.Count() != 1)
                        {
                            throw new ArgumentException($"Headers can't have more than one address! at {name} {new Address(address.columnIndex + 1, address.rowIndex)}");
                        }
                        mapping.headers.Add(new(sourceAddresses.First(), regexString, regex.IsMatch));
                        break;

                    case "Value":

                        Address outputColumnNameAddress = new(address.columnIndex + 3, address.rowIndex);
                        string outputColumnName = table[outputColumnNameAddress];

                        if (Enum.TryParse(outputColumnName, out OutputColumn outputColumn))
                        {
                            mapping.sources.Add(
                                outputColumn,
                                new(regex, [.. sourceAddresses])
                            );
                        }
                        else
                        {
                            throw new ArgumentException($"\"{outputColumnName}\" is not a valid output column name! at {outputColumnNameAddress}");
                        }

                        break;
                }
            }

            return mapping;
        }

        public bool Matches(Table vendorfile)
        {
            foreach (Header header in headers)
            {
                if (!header.match(vendorfile[header.address]))
                {
                    return false;
                }
            }
            return true;
        }

        public override string ToString()
        {
            return $"{Name}, headerRowCount: {headerRowCount}, rowsPerLineItem: {rowsPerLineItem}, "
                + $"headers, [{string.Join(", ", headers)}], "
                + $"mappings: {{{string.Join(", ", sources.Select(s => $"{s.Key}: {s.Value}"))}}}";
        }

        public static Dictionary<Location, MappedTable> Map(DateTime dateTime, IEnumerable<Mapper> mappers, Dictionary<string, decimal> prePricedItems)
        {
            int destinationColumnCount = headerRow.Count;

            Dictionary<Location, MappedTable> outputTables = [];

            MappedTable AddOrGetTable(Location location)
            {
                if (!outputTables.TryGetValue(location, out MappedTable? table))
                {
                    table = new(destinationColumnCount, [headerRow]);
                    outputTables.Add(location, table);
                }
                return table;
            }

            foreach (Mapper mapper in mappers)
            {
                foreach (
                    LineItem lineItem
                    in mapper.Map(dateTime, prePricedItems)
                )
                {
                    MappedTable table = AddOrGetTable(lineItem.location);
                    foreach ((OutputColumn column, string warning) in lineItem.warnings)
                    {
                        table.warnings.Add(new((int)column, table.RowCount), warning);
                    }
                    table.AddRow(lineItem.row);
                }
            }

            return outputTables;
        }
    }
}
