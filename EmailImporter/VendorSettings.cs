

using LibInventoryImport;
using System.ComponentModel.DataAnnotations;

namespace EmailImporter
{
    public class VendorSettings
    {
        [Required(AllowEmptyStrings = false)]
        public string VendorNumber { get; set; } = string.Empty;

        [Required]
        public Department Department { get; set; }

        [Required]
        public TaxCode TaxCode { get; set; }

        public List<string>? ForceHeader { get; set; }
    }
}
