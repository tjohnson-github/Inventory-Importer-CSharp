using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace EmailImporter
{
    public class AppSettings
    {
        [Required(AllowEmptyStrings = false)]
        public string GmailUsername { get; set; } = string.Empty;

        [Required(AllowEmptyStrings = false)]
        public string GmailPassword { get; set; } = string.Empty;

        [Required(AllowEmptyStrings = false)]
        public string StandardMappingsSpreadsheetId { get; set; } = string.Empty;

        [Required(AllowEmptyStrings = false)]
        public string AdvancedMappingsSpreadsheetId { get; set; } = string.Empty;

        [Required(AllowEmptyStrings = false)]
        public string PrePricedItemsSpreadsheetId { get; set; } = string.Empty;

        [Required(AllowEmptyStrings = false)]
        public string SqlConnectionString { get; set; } = string.Empty;

        [Required(AllowEmptyStrings = false)]
        public string Alias { get; set; } = string.Empty;

        [Required(AllowEmptyStrings = false)]
        public string SubscriberEmail { get; set; } = string.Empty;

        [Required]
        public Dictionary<string, VendorSettings> VendorSettings { get; set; } = [];
    }
}
