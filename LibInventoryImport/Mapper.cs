using Microsoft.VisualBasic;
using System.Diagnostics;
using System.Text.RegularExpressions;

namespace LibInventoryImport
{
    public readonly struct Mapper
    {
        public readonly Table vendorFile;
        public readonly Mapping mapping;
        public readonly Vendor vendor;
        public readonly Department department;
        public readonly TaxCode taxCode;
        public readonly IEnumerable<Location> locations;

        /// <param name="vendorFilename">Name without extension</param>
        public Mapper(Table vendorFile, Mapping mapping, Vendor vendor, Department department, TaxCode taxCode, IEnumerable<Location> locations) : this()
        {
            this.vendorFile = vendorFile;
            this.mapping = mapping;
            this.department = department;
            this.vendor = vendor;
            this.taxCode = taxCode;
            this.locations = locations;
        }

        public readonly IEnumerable<KeyValuePair<Location, List<string>>> Map(DateTime dateTime, Dictionary<string, decimal> prePricedItems)
        {
            Address lineItemAddress = new(0, 0);
            Dictionary<OutputColumn, string> row = [];

            for (
                lineItemAddress.rowIndex = mapping.headerRowCount;
                lineItemAddress.rowIndex < vendorFile.RowCount;
                lineItemAddress.rowIndex += mapping.rowsPerLineItem
            )
            {
                for (
                    OutputColumn destinationColumnIndex = 0;
                    (int)destinationColumnIndex < Mapping.destinationColumnCount;
                    destinationColumnIndex++
                )
                {
                    lineItemAddress.columnIndex = 0;

                    if (mapping.sources.TryGetValue(destinationColumnIndex, out Mapping.Source? source))
                    {
                        foreach (Address address in source?.addresses ?? throw new NullReferenceException("source"))
                        {
                            string str = vendorFile[
                                new(
                                    address.columnIndex,
                                    address.rowIndex + lineItemAddress.rowIndex
                                )
                            ];

                            if (!string.IsNullOrEmpty(str))
                            {
                                if (source.regex is Regex regex)
                                {
                                    Match match = regex.Match(str);
                                    if (match.Success)
                                    {
                                        row.Add(destinationColumnIndex, match.Value);
                                    }
                                    else
                                    {
                                        Trace.TraceWarning($"Regex {regex} couldn't find a match in \"{str}\".");
                                    }
                                    break;
                                }

                                row.Add(destinationColumnIndex, str);
                                break;
                            }
                        }
                    }
                }

                if (row.Count != 0)
                {
                    foreach (
                        KeyValuePair<Location, List<string>> locatedRow
                        in LineItemBuilder.Build(this, row, dateTime, prePricedItems)
                    )
                    {
                        yield return locatedRow;
                    }
                }

                row.Clear();
            }
        }
    }
}
