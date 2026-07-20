using System.Text.RegularExpressions;

namespace LibInventoryImport
{
    public static class UPC
    {
        public static bool TryParseUpc(string str, out string upc)
        {
            upc = Regex.Replace(str, "\\D", "");
            return Regex.IsMatch(upc, "^\\d{12}$");
        }
    }
}
