using LibInventoryImport;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Windows.Data;

namespace InventoryImporterCSharp
{
    public class TaxCodeConverter : IValueConverter
    {
        private static readonly Dictionary<string, TaxCode> taxCodes;
        private static readonly Dictionary<TaxCode, string> taxCodeNames;

        static TaxCodeConverter()
        {
            taxCodes = [];
            taxCodeNames = [];

            foreach (TaxCode taxCode in Enum.GetValues(typeof(TaxCode)))
            {
                if (typeof(TaxCode).GetField(taxCode.ToString()) is FieldInfo fieldInfo)
                {
                    if (fieldInfo.GetCustomAttribute<DisplayAttribute>() is DisplayAttribute displayAttribute)
                    {
                        string displayName = $"{taxCode} {displayAttribute.displayString}";
                        taxCodes.Add(displayName, taxCode);
                        taxCodeNames.Add(taxCode, displayName);
                    }
                    else
                    {
                        throw new Exception($"No DisplayAttribute found for Department {taxCode}!");
                    }
                }
                else
                {
                    throw new Exception($"No FieldInfo found for Department {taxCode}!");
                }
            }
        }

        public IEnumerable<string> GetTaxCodeNames() => taxCodes.Keys;

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (taxCodeNames.TryGetValue((TaxCode)value, out string displayName))
            {
                return displayName;
            }
            else
            {
                Trace.TraceError($"No display name for {value}");
                return string.Empty;
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (taxCodes.TryGetValue((string)value, out TaxCode taxCode))
            {
                return taxCode;
            }
            else
            {
                Trace.TraceError($"No tax code for {value}");
                return 0;
            }
        }
    }
}
