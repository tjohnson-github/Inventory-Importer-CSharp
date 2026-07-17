using System;
using System.Collections.Generic;
using System.Text;

namespace LibInventoryImport
{
    public static class Splitter
    {
        public static IEnumerable<int> Split(int total, int count)
        {
            for (; count > 0; count--)
            {
                int amount = total / count;
                yield return amount;
                total -= amount;
            }
        }
    }
}
