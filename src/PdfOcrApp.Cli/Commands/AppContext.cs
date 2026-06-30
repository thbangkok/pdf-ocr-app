using PdfOcrApp.Core.Services;

namespace PdfOcrApp.Cli.Commands;

/// <summary>Shared service instances for CLI commands.</summary>
internal static class AppContext
{
    private static readonly string TemplateDir =
        Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "templates");

    private static readonly string EnginePath =
        Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ocr_engine.exe");

    public static readonly TemplateEngine Templates = new(TemplateDir);
    public static readonly OcrOrchestrator Ocr = new(EnginePath, Templates);
    public static readonly CsvExporter Csv = new();
}
