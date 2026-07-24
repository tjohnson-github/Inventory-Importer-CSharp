using Microsoft.Data.SqlClient;
using System.Diagnostics.CodeAnalysis;

namespace LibInventoryImport
{
    public class Vendor(string VEND_NO, string NAM)
    {
        public readonly string VEND_NO = VEND_NO ?? throw new ArgumentNullException("VEND_NO");
        public readonly string NAM = NAM ?? throw new ArgumentNullException("NAM");

        public string Name => $"{VEND_NO} {NAM}";

        public static IEnumerable<Vendor> GetVendors(SqlConnection connection)
        {
            using SqlCommand command = new(
                "SELECT VEND_NO, NAM FROM JFGC.dbo.PO_VEND WHERE LEN(VEND_NO) = 6",
                connection
            );

            using SqlDataReader reader = command.ExecuteReader();

            while (reader.Read())
            {
                yield return new(reader.GetString(0), reader.GetString(1));
            }
        }

        public override string ToString() => $"{VEND_NO} {NAM}";

        public override bool Equals([NotNullWhen(true)] object? obj)
            => obj is Vendor other
                && other.NAM.Equals(NAM)
                && other.VEND_NO.Equals(VEND_NO);

        public override int GetHashCode()
            => VEND_NO.GetHashCode() * 17 + NAM.GetHashCode();
    }
}
