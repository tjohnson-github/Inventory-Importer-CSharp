using System;
using System.Collections.Generic;
using System.Text;

namespace LibInventoryImport
{
    public static class Money
    {
        public static bool TryParseMoney(string str, out decimal money)
        {
            if (str.StartsWith('$'))
            {
                return decimal.TryParse(str.AsSpan(1), out money);
            }

            return decimal.TryParse(str, out money);
        }
    }
}
