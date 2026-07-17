using System;
using System.Collections.Generic;
using System.Text;

namespace LibInventoryImport
{
    public enum TaxCode
    {
        [Display("Taxable")]
        TX = 0,

        [Display("Delivery")]
        DEL,

        [Display("Nontaxed")]
        NT,

        [Display("Edible")]
        DE
    }
}
