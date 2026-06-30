using System.Windows;
using PdfOcrApp.Core.Services;

namespace PdfOcrApp.Gui.Views;

public partial class MainWindow : Window
{
    public static readonly string TemplateDir =
        Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "templates");

    public static readonly string EnginePath =
        Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ocr_engine.exe");

    public static readonly TemplateEngine TemplateEngine = new(TemplateDir);
    public static readonly OcrOrchestrator Orchestrator = new(EnginePath, TemplateEngine);
    public static readonly CsvExporter CsvExporter = new();

    public MainWindow()
    {
        InitializeComponent();
        BatchFrame.Navigate(new BatchRunnerPage());
        TemplatesFrame.Navigate(new TemplateManagerPage());
        ResultsFrame.Navigate(new ResultsViewerPage());
    }
}
