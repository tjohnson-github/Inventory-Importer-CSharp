using FuzzySharp;
using FuzzySharp.PreProcess;

namespace LibInventoryImport
{
    public static class FilenameUtil
    {
        public static void GuessMappingParameters(this Importer importer, string filename, out Department department, out Vendor vendor, out string vendorName)
        {
            string name = Path.GetFileNameWithoutExtension(filename);

            string[] bigParts = name.Split("_");
            vendorName = bigParts[0].Split("-")[0];
            string deptNumberString = bigParts[^1].Split("-")[^1];

            if (int.TryParse(deptNumberString, out int deptNumber))
            {
                department = (Department)deptNumber;
            }
            else
            {
                department = Department.CUT_FLOWERS;
            }

            int bestRatio = int.MinValue;
            vendor = default;

            for (int vendorIndex = 0; vendorIndex < importer.vendors.Count; vendorIndex++)
            {
                int ratio = Fuzz.WeightedRatio(
                    vendorName,
                    importer.vendors[vendorIndex].NAM,
                    PreprocessMode.Full
                );

                if (ratio > bestRatio)
                {
                    bestRatio = ratio;
                    vendor = importer.vendors[vendorIndex];
                }
            }
        }

        public static Dictionary<string, MappedTable> AssignNames(DateTime dateTime, IEnumerable<string> vendorFilenames, Dictionary<Location, MappedTable> outputTables)
        {
            IEnumerable<string> filenamesWithoutExtensions = vendorFilenames.Select(
                filename => Path.GetFileNameWithoutExtension(filename)
            );

            string outputFilenameStart
               = $"Inv-{dateTime:yyyy}-{string.Join("-", filenamesWithoutExtensions)}";

            return outputTables.Select((pair) =>
            {
                Location location = pair.Key;

                return new KeyValuePair<string, MappedTable>(
                    $"{outputFilenameStart}--{location.DESCR}_{location.LOC_ID}-SQL Partial.csv",
                    pair.Value
                );

            }).ToDictionary();
        }
    }
}
