namespace LibInventoryImport
{
    public readonly struct LineItem(
        Dictionary<OutputColumn, string> warnings,
        Location location,
        List<string> row
    )
    {
        public readonly Dictionary<OutputColumn, string> warnings = warnings;
        public readonly Location location = location;
        public readonly List<string> row = row;

        public static IEnumerable<LineItem> Build(
            Mapper parameters,
            Dictionary<OutputColumn, string> row,
            DateTime dateTime,
            Dictionary<string, decimal> prePricedItems
        )
        {
            Dictionary<OutputColumn, string> warnings = [];

            string ITEM_NO = GetUpc(OutputColumn.ITEM_NO, row, warnings);

            string PROF_ALPHA_2 = GetString(OutputColumn.PROF_ALPHA_2, row);

            decimal LST_COST = GetMoney(OutputColumn.LST_COST, row, warnings);

            Department CATEG_COD = GetEnum(OutputColumn.CATEG_COD, row, warnings, parameters.department);
            Department ACCT_COD = GetEnum(OutputColumn.ACCT_COD, row, warnings, parameters.department);

            decimal PRC_1 = GetMoney(
                OutputColumn.PRC_1,
                row,
                warnings,
                prePricedItems.TryGetValue(ITEM_NO, out decimal prePriced)
                    ? prePriced
                    : (LST_COST == 0
                        ? 0
                        : Markup.CalculateMarkup(LST_COST, CATEG_COD))
            );

            string PROF_COD_4 = CATEG_COD switch
            {
                >= Department.BEDDING_PLANTS and <= Department.SEEDS_FLWR_AND_VEG => "B",
                >= Department.GARDEN_SUPPLIES and <= Department.CONCRETE_ALL => "C",
                _ => "A"
            };

            string PROF_ALPHA_3 = GetString(OutputColumn.PROF_ALPHA_3, row, PROF_ALPHA_2);
            string PROF_DAT_1 = GetString(OutputColumn.PROF_DAT_1, row, dateTime.ToString("MM/dd/yy"));

            int quantity = GetQuantity(OutputColumn.QTY, row, warnings);

            return parameters.locations
                .Zip(Splitter.Split(quantity, parameters.locations.Count()))
                .Where(pair => pair.Second != 0)
                .Select(
                    (pair) =>
                    {
                        (Location location, int QTY) = pair;
                        return new LineItem(
                            warnings,
                            location,
                            [
                                ITEM_NO,
                                PROF_ALPHA_2,
                                GetString(OutputColumn.DESCR, row),
                                LST_COST == 0m ? string.Empty : LST_COST.ToString("F2"),
                                PRC_1 == 0m ? string.Empty : PRC_1.ToString("F2"),
                                GetEnum(OutputColumn.TAX_CATEG_COD, row, warnings, parameters.taxCode).ToString(),
                                ((int)CATEG_COD).ToString("D3"),
                                ((int)ACCT_COD).ToString("D3"),
                                GetString(OutputColumn.ITEM_VEND_NO, row, parameters.vendor.VEND_NO),
                                PROF_COD_4,
                                PROF_ALPHA_3,
                                PROF_DAT_1,
                                QTY == 0 ? string.Empty : QTY.ToString()
                            ]
                        );
                    }
                );
        }

        private static T GetEnum<T>(
            OutputColumn outputColumn,
            Dictionary<OutputColumn, string> row,
            Dictionary<OutputColumn, string> warnings,
            T defaultValue
        ) where T : struct, Enum
        {
            if (!row.TryGetValue(outputColumn, out string? str))
            {
                return defaultValue;
            }
            else if (!Enum.TryParse(str, out T value))
            {
                warnings.Add(outputColumn, $"Invalid {nameof(T)}");
                return defaultValue;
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

        private static decimal GetMoney(
            OutputColumn outputColumn,
            Dictionary<OutputColumn, string> row,
            Dictionary<OutputColumn, string> warnings,
            decimal defaultValue = 0m
        )
        {
            if (row.TryGetValue(outputColumn, out string? moneyString))
            {
                if (Money.TryParseMoney(
                    moneyString ?? throw new NullReferenceException("moneyString"),
                    out decimal money
                ))
                {
                    if (money <= 0m)
                    {
                        warnings.Add(outputColumn, "Invalid value");
                    }

                    return money;
                }

                warnings.Add(outputColumn, "Invalid format");
                return defaultValue;
            }

            if (defaultValue == 0m)
            {
                warnings.Add(outputColumn, "Missing value");
            }

            return defaultValue;
        }

        private static int GetQuantity(
            OutputColumn outputColumn,
            Dictionary<OutputColumn, string> row,
            Dictionary<OutputColumn, string> warnings
        )
        {
            if (row.TryGetValue(outputColumn, out string? quantityString))
            {
                if (quantityString?.Contains("****") ?? throw new NullReferenceException("quantityString"))
                {
                    string[] parts = quantityString.Split("****");

                    if (
                        parts.Length == 2
                        && int.TryParse(parts[0].Trim(), out int part0)
                        && int.TryParse(parts[1].Trim(), out int part1)
                    )
                    {
                        int qty = part0 * part1;

                        if (qty <= 0)
                        {
                            warnings.Add(outputColumn, "Invalid quantity");
                        }

                        return qty;
                    }
                    else
                    {
                        warnings.Add(outputColumn, "Invalid format for quantity");
                        return 0;
                    }
                }
                else
                {
                    if (int.TryParse(quantityString, out int qty))
                    {
                        if (qty <= 0)
                        {
                            warnings.Add(outputColumn, "Invalid quantity");
                        }

                        return qty;
                    }
                    else
                    {
                        warnings.Add(outputColumn, "Invalid format");
                        return 0;
                    }
                }
            }

            warnings.Add(outputColumn, "Missing quantity");
            return 0;
        }

        private static string GetUpc(
            OutputColumn outputColumn,
            Dictionary<OutputColumn, string> row,
            Dictionary<OutputColumn, string> warnings
        )
        {
            if (row.TryGetValue(outputColumn, out string? upcString))
            {
                if (UPC.TryParseUpc(upcString, out string normalizedUpcString))
                {
                    return normalizedUpcString;
                }

                warnings.Add(outputColumn, "Invalid UPC");
                return upcString;
            }

            warnings.Add(outputColumn, "Missing UPC");
            return string.Empty;
        }
    }
}