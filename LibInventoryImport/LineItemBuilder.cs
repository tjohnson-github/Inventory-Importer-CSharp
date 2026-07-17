using DocumentFormat.OpenXml.Spreadsheet;
using System.Diagnostics;
using System.Text.RegularExpressions;

namespace LibInventoryImport
{
    public static class LineItemBuilder
    {
        public static IEnumerable<KeyValuePair<Location, List<string>>> Build(Mapper parameters, Dictionary<OutputColumn, string> row, DateTime dateTime)
        {
            string PROF_ALPHA_2 = GetString(OutputColumn.PROF_ALPHA_2, row);

            decimal LST_COST = GetRequiredMoney(OutputColumn.LST_COST, row);

            Department CATEG_COD = GetEnum(OutputColumn.CATEG_COD, row, parameters.department);
            Department ACCT_COD = GetEnum(OutputColumn.ACCT_COD, row, parameters.department);

            decimal PRC_1 = GetMoney(OutputColumn.PRC_1, row, Markup.CalculateMarkup(LST_COST, CATEG_COD));

            string PROF_COD_4 = CATEG_COD switch
            {
                >= Department.BEDDING_PLANTS and <= Department.SEEDS_FLWR_AND_VEG => "B",
                >= Department.GARDEN_SUPPLIES and <= Department.CONCRETE_ALL => "C",
                _ => "A"
            };

            string PROF_ALPHA_3 = GetString(OutputColumn.PROF_ALPHA_3, row, PROF_ALPHA_2);
            string PROF_DAT_1 = GetString(OutputColumn.PROF_DAT_1, row, dateTime.ToString("MM/dd/yy"));

            Trace.WriteLine("PROF_ALPHA_2: " + PROF_ALPHA_2 + "PROF_ALPHA_3: " + PROF_ALPHA_3);

            int quantity = GetQuantity(OutputColumn.QTY, row);

            if (quantity <= 0)
            {
                return [];
            }

            return parameters.locations
                .Zip(Splitter.Split(quantity, parameters.locations.Count()))
                .Where(pair => pair.Second != 0)
                .Select(
                    (pair) => {
                        (Location location, int QTY) = pair;
                        return new KeyValuePair<Location, List<string>>(
                            location,
                            [
                                GetUpc(OutputColumn.ITEM_NO, row),
                                PROF_ALPHA_2,
                                GetString(OutputColumn.DESCR, row),
                                LST_COST.ToString("F2"),
                                PRC_1.ToString("F2"),
                                GetEnum(OutputColumn.TAX_CATEG_COD, row, parameters.taxCode).ToString(),
                                ((int)CATEG_COD).ToString("D3"),
                                ((int)ACCT_COD).ToString("D3"),
                                GetString(OutputColumn.ITEM_VEND_NO, row, parameters.vendor.VEND_NO),
                                PROF_COD_4,
                                PROF_ALPHA_3,
                                PROF_DAT_1,
                                QTY.ToString(),
                                GetString(OutputColumn.ImageUrl, row),
                                GetString(OutputColumn.ImageUrl2, row),
                                GetString(OutputColumn.Description, row),
                                GetString(OutputColumn.ProductType, row),
                                GetString(OutputColumn.Collection, row),
                                GetString(OutputColumn.OptionName, row),
                                GetString(OutputColumn.OptionType, row),
                                GetString(OutputColumn.OptionDescription, row)
                            ]
                        );
                    }
                );
        }

        private static T GetEnum<T>(
            OutputColumn outputColumn,
            Dictionary<OutputColumn, string> row,
            T defaultValue
        ) where T: struct, Enum
        {
            if (!row.TryGetValue(outputColumn, out string? str))
            {
                return defaultValue;
            }
            else if (!Enum.TryParse(str, out T value))
            {
                throw new FormatException($"{outputColumn} wasn't in the correct format! Got {str}");
            }
            else
            {
                return value;
            }
        }

        private static string GetString(
            OutputColumn outputColumn,
            Dictionary<OutputColumn, string> row
        )
            => GetString(outputColumn, row, string.Empty);

        private static string GetString(
            OutputColumn outputColumn,
            Dictionary<OutputColumn, string> row,
            string defaultValue
        )
        {
            if (row.TryGetValue(outputColumn, out string? str))
            {
                return str ?? throw new NullReferenceException("str");
            }
            return defaultValue;
        }

        private static decimal GetRequiredMoney(
            OutputColumn outputColumn,
            Dictionary<OutputColumn, string> row
        )
        {
            if (row.TryGetValue(outputColumn, out string? moneyString))
            {
                if (TryParseMoney(
                    moneyString ?? throw new NullReferenceException("moneyString"),
                    out decimal money
                ))
                {
                    return money;
                }

                throw new FormatException($"{outputColumn} wasn't in the correct format! Got '{moneyString}'");
            }

            throw new FormatException($"{outputColumn} wasn't present!");
        }

        private static decimal GetMoney(
            OutputColumn outputColumn,
            Dictionary<OutputColumn, string> row,
            decimal defaultValue
        )
        {
            if (row.TryGetValue(outputColumn, out string? moneyString))
            {
                if (TryParseMoney(
                    moneyString ?? throw new NullReferenceException("moneyString"),
                    out decimal money
                ))
                {
                    return money;
                }

                throw new FormatException($"{outputColumn} wasn't in the correct format! Got '{moneyString}'");
            }

            return defaultValue;
        }

        private static int GetQuantity(
            OutputColumn outputColumn,
            Dictionary<OutputColumn, string> row
        )
        {
            if (row.TryGetValue(outputColumn, out string? quantityString))
            {
                if (quantityString?.Contains("****") ?? throw new NullReferenceException("quantityString"))
                {
                    string[] parts = quantityString.Split("****");

                    if (
                        int.TryParse(parts[0].Trim(), out int part0)
                        && int.TryParse(parts[1].Trim(), out int part1)
                    )
                    {
                        return part0 * part1;
                    }
                    else
                    {
                        throw new FormatException($"{outputColumn} wasn't in the correct format! Got '{quantityString}'");
                    }
                }
                else
                {
                    if (int.TryParse(quantityString, out int qty))
                    {
                        return qty;
                    }
                    else
                    {
                        throw new FormatException($"{outputColumn} wasn't in the correct format! Got '{quantityString}'");
                    }
                }
            }

            throw new FormatException($"{outputColumn} wasn't present!");
        }

        private static string GetUpc(
            OutputColumn outputColumn,
            Dictionary<OutputColumn, string> row
        )
        {
            if (row.TryGetValue(outputColumn, out string? upcString))
            {
                return Regex.Replace(upcString, "\\D", "");
            }

            throw new FormatException($"{outputColumn} wasn't present!");
        }

        private static bool TryParseMoney(string str, out decimal money)
        {
            if (str.StartsWith('$'))
            {
                return decimal.TryParse(str.AsSpan(1), out money);
            }

            return decimal.TryParse(str, out money);
        }
    }
}