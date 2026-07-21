using LibInventoryImport;
using System.Configuration;
using System.Diagnostics;
using System.Windows;

namespace InventoryImporterCSharp
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
        }

        private void StageFiles(object sender, RoutedEventArgs e)
        {
            StagingWindow stagingWindow = new();
            stagingWindow.Show();
        }

        private void FindAvailableItemNumbers(object sender, RoutedEventArgs e)
        {
            AvailableItemNumbersWindow availableItemNumbersWindow = new();
            availableItemNumbersWindow.Show();
        }
    }
}
