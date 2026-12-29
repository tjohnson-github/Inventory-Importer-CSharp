using LibInventoryImport;
using System.Globalization;
using System.Windows.Data;

namespace InventoryImporterCSharp
{
    public class VendorConverter : IValueConverter
    {
        private static readonly Dictionary<string, Vendor> vendors;
        private static readonly Dictionary<Vendor, string> vendorNames;

        static VendorConverter()
        {
            vendors = [];
            vendorNames = [];

            foreach (Vendor vendor in Staging.importer.vendors)
            {
                vendors.Add(vendor.ToString(), vendor);
                vendorNames.Add(vendor, vendor.ToString());
            }
        }

        public IEnumerable<Vendor> GetVendors() => vendors.Values;

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value == null)
            {
                return null;
            }

            if (vendorNames.TryGetValue((Vendor)value, out string displayName))
            {
                return displayName;
            }
            else
            {
                return string.Empty;
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value == null)
            {
                return null;
            }

            if (vendors.TryGetValue((string)value, out Vendor vendor))
            {
                return vendor;
            }
            else
            {
                throw new KeyNotFoundException($"No vendor named {value} found!");
            }
        }
    }
}
