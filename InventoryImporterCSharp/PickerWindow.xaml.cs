using DocumentFormat.OpenXml.Spreadsheet;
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
    /// Interaction logic for PickerWindow.xaml
    /// </summary>
    public partial class PickerWindow : Window
    {
        private string query;
        private readonly IEnumerable<object> items;
        private readonly Action<object> callback;

        public string Query
        {
            get => query;
            set
            {
                query = value;

                Items.Clear();
                foreach (
                    object item in items.OrderByDescending(item => Fuzz.PartialRatio(
                        query.ToUpper(),
                        item.ToString()?.ToUpper()
                            ?? throw new NullReferenceException("item.ToString()")
                    ))
                )
                {
                    Items.Add(item);
                    if (Items.Count >= 10)
                    {
                        break;
                    }
                }
            }
        }

        public ObservableCollection<object> Items { get; set; }
        public ObservableProperty<object?> SelectedItem { get; set; }

        public static readonly DependencyProperty IsSpinningProperty = DependencyProperty.Register(
            "IsSpinning", typeof(bool),
            typeof(MainWindow)
        );

        public bool IsSpinning
        {
            get => (bool)GetValue(IsSpinningProperty);
            set => SetValue(IsSpinningProperty, value);
        }

        public int TotalItems => items.Count();

#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.
        public PickerWindow(object? selectedItem, IEnumerable<object> items, Action<object> callback, string? query = null)
#pragma warning restore CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.
        {
            InitializeComponent();
            DataContext = this;
            SelectedItem = new(selectedItem);
            this.items = items;
            Items = new(items);
            Query = query ?? string.Empty;
            this.callback = callback;
        }

        private void Submit(object sender, RoutedEventArgs e)
        {
            if (SelectedItem.Value is object item)
            {
                callback(item);
                Close();
            }
        }
    }
}
