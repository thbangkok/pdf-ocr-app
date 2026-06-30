using System.Data;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using CsvHelper;
using Microsoft.Win32;

namespace PdfOcrApp.Gui.Views;

public partial class ResultsViewerPage : Page
{
    public ResultsViewerPage()
    {
        InitializeComponent();
    }

    private void OpenCsv_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = "CSV Files|*.csv" };
        if (dlg.ShowDialog() != true) return;
        LoadCsv(dlg.FileName);
    }

    public void LoadCsv(string path)
    {
        try
        {
            CsvPathBox.Text = path;
            using var reader = new StreamReader(path);
            using var csv = new CsvReader(reader, CultureInfo.InvariantCulture);
            using var dr = new CsvDataReader(csv);

            var dt = new DataTable();
            dt.Load(dr);

            ResultsGrid.ItemsSource = dt.DefaultView;
            SummaryText.Text = $"{dt.Rows.Count} rows | {dt.Columns.Count} columns";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Failed to load CSV: {ex.Message}");
        }
    }
}
