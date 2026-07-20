namespace LibInventoryImport
{
    public class MappedTable : Table
    {
        public Dictionary<Address, string> warnings = [];

        public MappedTable(int columnCount, List<List<string>> data) : base(columnCount, data) { }
    }
}
