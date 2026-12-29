using LibInventoryImport;
using Microsoft.Win32;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;

namespace InventoryImporterCSharp
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class StagingWindow : Window
    {
        public StagingWindow()
        {

            InitializeComponent();

            Staging importer = new()
            {
                VendorFiles = []
            };

            DataContext = importer;
        }

        private void AddVendorFiles(object sender, RoutedEventArgs e)
        {
            Staging staging = (Staging)DataContext;

            OpenFileDialog openFileDialog = new()
            {
                Multiselect = true,
                Filter = "Excel (*.xlsx;*.xlsm';*.xltx;*.xltm)|*.xlsx;*.xlsm;*.xltx;*.xltm|Text CSV (*.csv)|*.csv|All files (*.*)|*.*"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                foreach (string filename in openFileDialog.FileNames)
                {
                    Console.WriteLine($"Creating a vendor file from {filename}...");

                    try
                    {
                        staging.VendorFiles.Add(new(filename));
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(
                            this,
                            $"Failed to load {filename}." + Environment.NewLine + Environment.NewLine + $"Details: {ex}",
                            $"Error loading vendor file.",
                            MessageBoxButton.OK,
                            MessageBoxImage.Error
                        );

                        Trace.TraceError($"Error loading vendor file {filename}: {ex}");
                    }
                }
            }
        }

        private void Stage(object sender, RoutedEventArgs e)
        {
            ObservableCollection<VendorFile> vendorFiles = ((Staging)DataContext).VendorFiles;

            if (vendorFiles.Count == 0)
            {
                MessageBox.Show(
                    this,
                    "Add vendor files using the button in the bottom left.",
                    "No vendor files added.",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
                return;
            }

            if (vendorFiles.Any(vendorFile => vendorFile.mapping == null))
            {
                MessageBox.Show(
                    this,
                    "Add mappings in the Google Sheet, then press \"Refresh mappings.\"",
                    "One or more of these vendor files doesn't have a mapping.",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
                return;
            }

            if (vendorFiles.Any(vendorFile => vendorFile.locations.Count == 0))
            {
                MessageBox.Show(
                    this,
                    "Set one or more locations for these files.",
                    "One or more of these vendor files doesn't have any locations set.",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );
                return;
            }

            IEnumerable<Mapper> mappers
                = vendorFiles.Select(vendorFile =>
                    new Mapper(
                        vendorFile.sourceTable,
                        vendorFile.mapping ?? throw new NullReferenceException("vendorFile.mapping"),
                        vendorFile.Vendor,
                        vendorFile.Department,
                        vendorFile.TaxCode,
                        vendorFile.locations
                    )
                );

            DateTime dateTime = DateTime.Now;

            Dictionary<Location, MappedTable> outputTables;

            try
            {
                outputTables = Mapping.Map(dateTime, mappers, Staging.importer.prePricedItems);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    this,
                    $"Details: {ex}",
                    "Error converting files.",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error
                );

                Trace.TraceError($"Conversion error: {ex}");

                return;
            }

            Dictionary<string, MappedTable> outputTablesByFilename = FilenameUtil.AssignNames(
                dateTime,
                vendorFiles.Select(vendorFile => vendorFile.Filename),
                outputTables
            );

            OpenFolderDialog openFolderDialog = new();
            if (openFolderDialog.ShowDialog() == true)
            {
                int filesSaved = 0;

                foreach (KeyValuePair<string, MappedTable> pair in outputTablesByFilename)
                {
                    try
                    {
                        CSV.WriteFile(
                            pair.Value,
                            Path.Combine(openFolderDialog.FolderName, pair.Key)
                        );

                        filesSaved++;
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(
                            this,
                            $"Failed to save {pair.Key}" + Environment.NewLine + Environment.NewLine + $"Details: {ex}",
                            "Error saving file.",
                            MessageBoxButton.OK,
                            MessageBoxImage.Error
                        );

                        Trace.TraceError($"Error saving file {pair.Key}: {ex}");
                    }
                }

                IEnumerable<KeyValuePair<string, MappedTable>> tablesWithWarnings
                    = outputTablesByFilename.Where(pair => pair.Value.warnings.Count != 0);

                if (tablesWithWarnings.Count() == 0)
                {
                    MessageBox.Show(
                        this,
                        $"{filesSaved} file(s) saved.",
                        "Staging completed without warnings.",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information
                    );
                }
                else
                {
                    StringBuilder stringBuilder = new();
                    foreach ((string filename, MappedTable table) in tablesWithWarnings)
                    {
                        stringBuilder.AppendLine(filename);
                        foreach ((Address address, string warning) in table.warnings)
                        {
                            stringBuilder.AppendLine($"\t{address}: {warning}");
                        }
                    }

                    MessageBox.Show(
                        this,
                        stringBuilder.ToString(),
                        "Staging completed with warnings.",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning
                    );
                }
            }
        }

        private void Remove(object sender, RoutedEventArgs e)
        {
            ((Staging)DataContext).VendorFiles.Remove((VendorFile)((Button)sender).Tag);
        }

        private void PickVendor(object sender, RoutedEventArgs e)
        {
            VendorFile vendorFile = (VendorFile)((Button)sender).Tag;

            Staging staging = (Staging)DataContext;

            PickerWindow pickerWindow = new(
                vendorFile.Vendor,
                Staging.importer.vendors,
                (item) =>
                {
                    int index = staging.VendorFiles.IndexOf(vendorFile);
                    staging.VendorFiles.RemoveAt(index);
                    vendorFile.Vendor = (Vendor)item;
                    staging.VendorFiles.Insert(index, vendorFile);
                },
                vendorFile.vendorName
            );

            pickerWindow.Show();
        }

        private void PickLocations(object sender, RoutedEventArgs e)
        {
            VendorFile vendorFile = (VendorFile)((Button)sender).Tag;

            Staging staging = (Staging)DataContext;

            MultiPickerWindow pickerWindow = new(
                Staging.importer.locations,
                vendorFile.locations,
                (items) =>
                {
                    int index = staging.VendorFiles.IndexOf(vendorFile);
                    staging.VendorFiles.RemoveAt(index);
                    vendorFile.locations.Clear();
                    vendorFile.locations.AddRange(items.Select(item => (Location)item));
                    staging.VendorFiles.Insert(index, vendorFile);
                }
            );

            pickerWindow.Show();
        }

        private void RequestNavigate(object sender, System.Windows.Navigation.RequestNavigateEventArgs e)
        {
            Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri));
            e.Handled = true;
        }

        private void RefreshMappings(object sender, RoutedEventArgs e)
        {
            ((Staging)DataContext).UpdateMappings();
        }
    }
}