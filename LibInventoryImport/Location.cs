using DocumentFormat.OpenXml.Wordprocessing;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Text;

namespace LibInventoryImport
{
    public class Location(string LOC_ID, string DESCR)
    {
        public readonly string LOC_ID = LOC_ID ?? throw new ArgumentNullException("LOC_ID");
        public readonly string DESCR = DESCR ?? throw new ArgumentNullException("DESCR");

        public string Name => $"{LOC_ID} {DESCR}";

        public static IEnumerable<Location> GetLocations(SqlConnection connection)
        {
            using SqlCommand command = new(
                "SELECT LOC_ID, DESCR FROM JFGC.dbo.IM_LOC WHERE LEN(LOC_ID) = 6",
                connection
            );

            using SqlDataReader reader = command.ExecuteReader();

            while (reader.Read())
            {
                yield return new(reader.GetString(0), reader.GetString(1));
            }
        }

        public override string ToString() => $"{LOC_ID} {DESCR}";
    }
}
