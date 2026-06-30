using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using PdfOcrApp.Core.Models;

namespace PdfOcrApp.Gui.Views;

public partial class BatchRunnerPage : Page
{
    private CancellationTokenSource? _cts;
    private string? _lastOutput;

    public BatchRunnerPage()
    {
        InitializeComponent();
        Loaded += (_, _) => RefreshTemplates();
    }

    private void RefreshTemplates()
    {
        var templates = MainWindow.TemplateEngine.LoadAll();
        templates.Insert(0, new OcrTemplate { Id = "", Name = "(Auto-detect)" });
        TemplateCombo.ItemsSource = templates;
        TemplateCombo.SelectedIndex = 0;
    }

    private void BrowseFile_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog { Filter = "PDF Files|*.pdf", Multiselect = false };
        if (dlg.ShowDialog() == true) InputPathBox.Text = dlg.FileName;
    }

    private void BrowseFolder_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new System.Windows.Forms.FolderBrowserDialog();
        if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            InputPathBox.Text = dlg.SelectedPath;
    }

    private void BrowseOutput_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new SaveFileDialog { Filter = "CSV Files|*.csv", FileName = "output.csv" };
        if (dlg.ShowDialog() == true) OutputPathBox.Text = dlg.FileName;
    }

    private async void Run_Click(object sender, RoutedEventArgs e)
    {
        var input = InputPathBox.Text.Trim();
        if (string.IsNullOrEmpty(input)) { MessageBox.Show("Select a file or folder first."); return; }

        var paths = File.Exists(input)
            ? new List<string> { input }
            : Directory.GetFiles(input, "*.pdf",
                RecursiveCheck.IsChecked == true
                    ? SearchOption.AllDirectories
                    : SearchOption.TopDirectoryOnly).ToList();

        if (paths.Count == 0) { MessageBox.Show("No PDF files found."); return; }

        var selected = TemplateCombo.SelectedValue as string;
        OcrTemplate? forced = !string.IsNullOrEmpty(selected)
            ? MainWindow.TemplateEngine.GetById(selected)
            : null;

        LogList.Items.Clear();
        RunButton.IsEnabled = false;
        CancelButton.IsEnabled = true;
        OpenOutputButton.IsEnabled = false;
        ProgressBar.Value = 0;
        ProgressBar.Maximum = paths.Count;

        _cts = new CancellationTokenSource();

        try
        {
            var progress = new Progress<(int done, int total)>(p =>
            {
                ProgressBar.Value = p.done;
                StatusText.Text = $"Processing {p.done}/{p.total}...";
                LogList.Items.Add($"[{p.done}/{p.total}] {Path.GetFileName(paths[p.done - 1])}");
                LogList.ScrollIntoView(LogList.Items[^1]);
            });

            var results = (await MainWindow.Orchestrator.ProcessBatchAsync(paths, progress, _cts.Token)).ToList();

            _lastOutput = OutputPathBox.Text;
            MainWindow.CsvExporter.Export(results, _lastOutput);

            var errors = results.Count(r => r.HasError);
            StatusText.Text = $"Done. {results.Count} files | {errors} errors";
            LogList.Items.Add($"--- Exported to {_lastOutput} ---");
            OpenOutputButton.IsEnabled = true;
        }
        catch (OperationCanceledException)
        {
            StatusText.Text = "Cancelled.";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error: {ex.Message}", "OCR Error", MessageBoxButton.OK, MessageBoxImage.Error);
            StatusText.Text = "Failed.";
        }
        finally
        {
            RunButton.IsEnabled = true;
            CancelButton.IsEnabled = false;
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => _cts?.Cancel();

    private void OpenOutput_Click(object sender, RoutedEventArgs e)
    {
        if (_lastOutput != null && File.Exists(_lastOutput))
            Process.Start(new ProcessStartInfo(_lastOutput) { UseShellExecute = true });
    }
}
