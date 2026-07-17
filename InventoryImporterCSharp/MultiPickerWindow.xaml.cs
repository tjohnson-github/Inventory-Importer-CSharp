using DocumentFormat.OpenXml.Spreadsheet;
using DocumentFormat.OpenXml.Wordprocessing;
using FuzzySharp;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace InventoryImporterCSharp
{
    /// <summary>
    /// Interaction logic for MultiPickerWindow.xaml
    /// </summary>
    public partial class MultiPickerWindow : Window
    {
        public class Item
        {
            public object Value { get; set; }
            public bool Checked { get; set; }

            public override string ToString() => $"{Value}: {Checked}";
        }

        private readonly Action<IEnumerable<object>> callback;

        public ObservableCollection<Item> Items { get; set; }

        public MultiPickerWindow(IEnumerable<object> items, IEnumerable<object> selectedItems, Action<IEnumerable<object>> callback)
        {
            InitializeComponent();
            DataContext = this;
            Items = new(items.Select(item => new Item(){
                Value = item,
                Checked = selectedItems.Contains(item)
            }));

            Trace.WriteLine(string.Join(", ", Items));

            this.callback = callback;
        }

        private void Submit(object sender, RoutedEventArgs e)
        {
            callback(Items.Where(item => item.Checked).Select(item => item.Value));
            Close();
        }
    }
}
