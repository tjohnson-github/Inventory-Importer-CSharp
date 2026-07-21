using Microsoft.Data.SqlClient;
using System.Collections.ObjectModel;
using System.Configuration;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;

namespace InventoryImporterCSharp
{
    /// <summary>
    /// Interaction logic for AvailableItemNumbersWindow.xaml
    /// </summary>
    public partial class AvailableItemNumbersWindow : Window
    {
        public ObservableCollection<string> AvailableItemNumbers { get; set; }

        public int TotalAvailableItemNumbers { get; set; }

        private static readonly string sqlConnectionString = ConfigurationManager.AppSettings.Get("sqlConnectionString")
            ?? throw new ConfigurationErrorsException("sqlConnectionString");

        public AvailableItemNumbersWindow()
        {
            InitializeComponent();

            using SqlConnection connection = new(sqlConnectionString);
            connection.Open();

            using SqlCommand command = new(
                "SELECT DISTINCT ITEM_NO FROM JFGC.dbo.IM_ITEM WHERE LEN(ITEM_NO) = 6 ORDER BY ITEM_NO ASC;",
                connection
            );

            using SqlDataReader reader = command.ExecuteReader();

            HashSet<string> usedItemNumbers = [];

            while (reader.Read())
            {
                string str = reader.GetString(0);
                if (str.All(c => c >= '0' && c <= '9'))
                {
                    usedItemNumbers.Add(str);
                }
            }

            AvailableItemNumbers = [];

            for (int i = 0; i <= 999999 && AvailableItemNumbers.Count < 50; i++)
            {
                string itemNumber = i.ToString("D6");
                if (!usedItemNumbers.Contains(itemNumber))
                {
                    AvailableItemNumbers.Add(itemNumber);
                }
            }

            TotalAvailableItemNumbers = 1000000 - usedItemNumbers.Count;
            DataContext = this;
        }

        private void Copy(object sender, RoutedEventArgs e)
        {
            Clipboard.SetText((string)((Button)sender).Tag);
        }
    }
}
