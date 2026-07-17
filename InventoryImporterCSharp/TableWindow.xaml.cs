using DocumentFormat.OpenXml.Spreadsheet;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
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
    /// Interaction logic for Window1.xaml
    /// </summary>
    public partial class TableWindow : Window
    {
        public TableWindow(string title, ObservableCollection<ObservableCollection<string>> rows)
        {
            InitializeComponent();

            Title = title;

            int columnCount = rows.Select(row => row.Count).Max();
            for(int i = columnCount - 1; i >= 0; i--)
            {
                grid.ColumnDefinitions.Add(new ColumnDefinition() { Width = GridLength.Auto });
            }

            for (int i = rows.Count - 1; i >= 0; i--)
            {
                grid.RowDefinitions.Add(new RowDefinition() { Height = GridLength.Auto });
            }

            for (int rowIndex = rows.Count - 1; rowIndex >= 0; rowIndex--)
            {
                ObservableCollection<string> row = rows[rowIndex];
                for (int columnIndex = columnCount - 1; columnIndex >= 0; columnIndex--)
                {
                    TextBlock cell = new TextBlock()
                    {
                        Text = columnIndex < row.Count ? row[columnIndex] : string.Empty
                    };
                    Grid.SetRow(cell, rowIndex);
                    Grid.SetColumn(cell, columnIndex);
                    grid.Children.Add(cell);

                    System.Windows.Controls.Border border = new()
                    {
                        BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromRgb(128, 128, 128)),
                        BorderThickness = new Thickness(1, 1, 1, 1)
                    };

                    Grid.SetRow(border, rowIndex);
                    Grid.SetColumn(border, columnIndex);
                    grid.Children.Add(border);
                }
            }
        }
    }
}
