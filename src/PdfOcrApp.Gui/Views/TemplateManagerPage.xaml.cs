using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;
using PdfOcrApp.Core.Models;

namespace PdfOcrApp.Gui.Views;

public partial class TemplateManagerPage : Page
{
    private OcrTemplate? _current;
    private bool _loading;
    private readonly ObservableCollection<string> _samplePaths = [];

    public TemplateManagerPage()
    {
        InitializeComponent();
        SampleList.ItemsSource = _samplePaths;
        Loaded += (_, _) => RefreshList();
    }

    private void RefreshList()
    {
        TemplateList.ItemsSource = MainWindow.TemplateEngine.LoadAll();
    }

    private void TemplateList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _current = TemplateList.SelectedItem as OcrTemplate;
        LoadDetail(_current);
    }

    private void LoadDetail(OcrTemplate? t)
    {
        _loading = true;
        DetailPanel.IsEnabled = t != null;
        if (t == null) { _loading = false; return; }

        NameBox.Text = t.Name;
        MethodCombo.SelectedIndex = t.Detection.Method switch
        {
            DetectionMethod.Signature => 0,
            DetectionMethod.Layout => 1,
            DetectionMethod.Both => 2,
            _ => 0
        };

        var sig = t.Detection.Signature;
        SigTextBox.Text = sig?.Text ?? "";
        SigX.Text = sig?.Zone.X.ToString("F3") ?? "0";
        SigY.Text = sig?.Zone.Y.ToString("F3") ?? "0";
        SigW.Text = sig?.Zone.W.ToString("F3") ?? "0.3";
        SigH.Text = sig?.Zone.H.ToString("F3") ?? "0.1";
        SigMinConf.Text = sig?.MinConfidence.ToString("F2") ?? "0.8";

        var fp = t.Detection.LayoutFingerprint;
        FingerprintStatus.Text = fp != null
            ? $"Samples: {fp.SampleCount} | Avg similarity: {fp.AvgSimilarity:P0} | Anchors: {fp.Anchors.Count}"
            : "No fingerprint yet.";

        _samplePaths.Clear();
        if (fp != null)
            foreach (var h in fp.SampleHashes) _samplePaths.Add(h);

        FieldsGrid.ItemsSource = new ObservableCollection<TemplateField>(t.Fields);
        UpdateSectionVisibility();
        _loading = false;
    }

    private void UpdateSectionVisibility()
    {
        var method = (MethodCombo.SelectedItem as ComboBoxItem)?.Tag as string ?? "Signature";
        SignatureGroup.Visibility = method is "Signature" or "Both" ? Visibility.Visible : Visibility.Collapsed;
        LayoutGroup.Visibility = method is "Layout" or "Both" ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Method_Changed(object sender, SelectionChangedEventArgs e)
    {
        UpdateSectionVisibility();
    }

    private void Detail_Changed(object sender, TextChangedEventArgs e) { /* validation could go here */ }

    private void New_Click(object sender, RoutedEventArgs e)
    {
        var t = new OcrTemplate { Name = "New Template" };
        MainWindow.TemplateEngine.Save(t);
        RefreshList();
        TemplateList.SelectedItem = TemplateList.Items.Cast<OcrTemplate>().FirstOrDefault(x => x.Id == t.Id);
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (_current == null) return;
        if (MessageBox.Show($"Delete '{_current.Name}'?", "Confirm", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
        MainWindow.TemplateEngine.Delete(_current.Id);
        _current = null;
        RefreshList();
        DetailPanel.IsEnabled = false;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (_current == null) return;

        _current.Name = NameBox.Text.Trim();
        _current.Detection.Method = (MethodCombo.SelectedItem as ComboBoxItem)?.Tag as string switch
        {
            "Layout" => DetectionMethod.Layout,
            "Both" => DetectionMethod.Both,
            _ => DetectionMethod.Signature
        };

        if (_current.Detection.Method is DetectionMethod.Signature or DetectionMethod.Both)
        {
            _current.Detection.Signature = new SignatureDetection
            {
                Text = SigTextBox.Text.Trim(),
                Zone = ParseZone(),
                MinConfidence = double.TryParse(SigMinConf.Text, out var mc) ? mc : 0.8
            };
        }

        _current.Fields = ((ObservableCollection<TemplateField>)FieldsGrid.ItemsSource).ToList();
        MainWindow.TemplateEngine.Save(_current);
        RefreshList();
        MessageBox.Show("Template saved.");
    }

    private OcrZone ParseZone() => new()
    {
        X = double.TryParse(SigX.Text, out var x) ? x : 0,
        Y = double.TryParse(SigY.Text, out var y) ? y : 0,
        W = double.TryParse(SigW.Text, out var w) ? w : 0.3,
        H = double.TryParse(SigH.Text, out var h) ? h : 0.1,
    };

    private async void BuildFingerprint_Click(object sender, RoutedEventArgs e)
    {
        if (_current == null) return;

        var dlg = new OpenFileDialog
        {
            Filter = "PDF Files|*.pdf",
            Multiselect = true,
            Title = "Select 3–10 sample PDFs"
        };
        if (dlg.ShowDialog() != true) return;

        var existingHashes = _current.Detection.LayoutFingerprint?.SampleHashes ?? [];

        FingerprintStatus.Text = "Building fingerprint...";
        try
        {
            var result = await MainWindow.Orchestrator.BuildFingerprintAsync(new()
            {
                SamplePdfPaths = dlg.FileNames.ToList(),
                ExistingHashes = existingHashes
            });

            FingerprintStatus.Text = result.Message ?? "";

            if (!result.SufficientForTemplate)
            {
                MessageBox.Show(result.Message, "Insufficient Similarity", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (MessageBox.Show(
                $"{result.Message}\n\nConfirm and save fingerprint?",
                "Fingerprint Ready",
                MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                MainWindow.TemplateEngine.UpdateFingerprint(_current.Id, result.Fingerprint!);
                _current = MainWindow.TemplateEngine.GetById(_current.Id);
                LoadDetail(_current);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error: {ex.Message}", "Fingerprint Error", MessageBoxButton.OK, MessageBoxImage.Error);
            FingerprintStatus.Text = "Failed.";
        }
    }

    private void RemoveSamples_Click(object sender, RoutedEventArgs e)
    {
        if (_current == null) return;
        var selected = SampleList.SelectedItems.Cast<string>().ToList();
        if (!selected.Any()) return;

        foreach (var hash in selected)
            MainWindow.TemplateEngine.RemoveSampleFromFingerprint(_current.Id, hash);

        _current = MainWindow.TemplateEngine.GetById(_current.Id);
        LoadDetail(_current);
    }

    private void OpenDesigner_Click(object sender, RoutedEventArgs e)
    {
        if (_current == null) return;
        var designer = new TemplateDesignerWindow(_current);
        if (designer.ShowDialog() == true)
        {
            _current = designer.Template;
            MainWindow.TemplateEngine.Save(_current);
            LoadDetail(_current);
        }
    }
}
