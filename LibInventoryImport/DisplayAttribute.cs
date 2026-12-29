namespace LibInventoryImport
{
    public class DisplayAttribute(string displayString) : Attribute
    {
        public string displayString = displayString;
    }
}
