using ClosedXML.Excel;
using System.Diagnostics;
using System.Text.RegularExpressions;

namespace LibInventoryImport
{
    public struct Address
    {
        /// <summary>
        /// Zero-based.
        /// </summary>
        public int columnIndex;

        /// <summary>
        /// Zero-based.
        /// </summary>
        public int rowIndex;

        public Address(int columnIndex, int rowIndex) : this()
        {
            this.columnIndex = columnIndex;
            this.rowIndex = rowIndex;
        }

        public Address(string address) : this()
        {
            int rowPos = 0;
            while (rowPos < address.Length && address[rowPos] > '9')
                rowPos++;

            if (rowPos == 0)
            {
                throw new FormatException($"Column not specified in address {address}.");
            }

            if (int.TryParse(address.AsSpan(rowPos), out rowIndex))
            {
                rowIndex--;
            }
            else
            {
                throw new FormatException($"Row from address {address} was in an invalid format.");
            }

            columnIndex = XLHelper.GetColumnNumberFromLetter(address[..rowPos]) - 1;
        }

        public override readonly string ToString() =>
            $"{XLHelper.GetColumnLetterFromNumber(columnIndex + 1)}{rowIndex + 1}";
    }
}
