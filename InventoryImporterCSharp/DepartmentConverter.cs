using LibInventoryImport;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Windows.Data;

namespace InventoryImporterCSharp
{
    public class DepartmentConverter : IValueConverter
    {
        private static readonly Dictionary<string, Department> departments;
        private static readonly Dictionary<Department, string> departmentNames;

        static DepartmentConverter()
        {
            departments = [];
            departmentNames = [];

            foreach (Department department in Enum.GetValues(typeof(Department)))
            {
                if (typeof(Department).GetField(department.ToString()) is FieldInfo fieldInfo)
                {
                    if (fieldInfo.GetCustomAttribute<DisplayAttribute>() is DisplayAttribute displayAttribute)
                    {
                        string displayName = $"{(int)department:D2} {displayAttribute.displayString}";
                        departments.Add(displayName, department);
                        departmentNames.Add(department, displayName);
                    }
                    else
                    {
                        throw new Exception($"No DisplayAttribute found for Department {department}!");
                    }
                }
                else
                {
                    throw new Exception($"No FieldInfo found for Department {department}!");
                }
            }
        }

        public IEnumerable<string> GetDepartmentNames() => departments.Keys;

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (departmentNames.TryGetValue((Department)value, out string displayName))
            {
                return displayName;
            }
            else
            {
                return string.Empty;
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (departments.TryGetValue((string)value, out Department department))
            {
                return department;
            }
            else
            {
                return 0;
            }
        }
    }
}
