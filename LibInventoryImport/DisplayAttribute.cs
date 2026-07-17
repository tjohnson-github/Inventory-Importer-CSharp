using System;
using System.Collections.Generic;
using System.Text;

namespace LibInventoryImport
{
    public class DisplayAttribute(string displayString): Attribute
    {
        public string displayString = displayString;
    }
}
