using System.Diagnostics;

namespace LibInventoryImport
{
    public static class PrePricedItem
    {
        public static Dictionary<string, decimal> GetPrePricedItems(IEnumerable<Table> prePricedItemsTables)
        {
            Dictionary<string, decimal> prePricedItems = [];

            foreach (Table prePricedItemsTable in prePricedItemsTables)
            {
                Trace.WriteLine(prePricedItemsTable);

                if (!prePricedItemsTable[new(2, 0)].Equals("Customer Item"))
                {
                    throw new FormatException($"Expected 'Customer Item' at C1 in pre-priced items file, got '{prePricedItemsTable[new(2, 0)]}'");
                }

                if (!prePricedItemsTable[new(4, 0)].Equals("Retail"))
                {
                    throw new FormatException($"Expected 'Retail' at E1 in pre-priced items file, got '{prePricedItemsTable[new(4, 0)]}'");
                }

                for (int rowIndex = 1; rowIndex < prePricedItemsTable.RowCount; rowIndex++)
                {
                    string upc = prePricedItemsTable[new(2, rowIndex)];
                    string retail = prePricedItemsTable[new(4, rowIndex)];

                    if (
                        UPC.TryParseUpc(upc, out string ITEM_NO)
                        && Money.TryParseMoney(retail, out decimal PRC_1)
                    )
                    {
                        prePricedItems.Add(ITEM_NO, PRC_1);
                    }
                }
            }

            return prePricedItems;
        }
    }
}
