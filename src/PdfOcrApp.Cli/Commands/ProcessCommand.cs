using ManyConsole;
using NLog;
using PdfOcrApp.Core.Models;

namespace PdfOcrApp.Cli.Commands;

public class ProcessCommand : ConsoleCommand
{
    private static readonly Logger Log = LogManager.GetCurrentClassLogger();

    private string? _file;
    private string? _folder;
    private string _output = "output.csv";
    private bool _recursive;
    private string? _templateId;

    public ProcessCommand()
    {
        IsCommand("process", "OCR one file or a folder of PDF files");
        HasOption("file=", "Path to a single PDF file", v => _file = v);
        HasOption("folder=", "Path to a folder of PDF files", v => _folder = v);
        HasOption("output=", "Output CSV path (default: output.csv)", v => _output = v);
        HasOption("recursive", "Search folder recursively", _ => _recursive = true);
        HasOption("template=", "Force a specific template ID", v => _templateId = v);
    }

    public override int Run(string[] remainingArguments)
    {
        if (_file == null && _folder == null)
        {
            Console.Error.WriteLine("Specify --file or --folder");
            return 1;
        }

        OcrTemplate? forced = _templateId != null
            ? AppContext.Templates.GetById(_templateId)
            : null;

        if (_templateId != null && forced == null)
        {
            Console.Error.WriteLine($"Template '{_templateId}' not found");
            return 1;
        }

        var paths = _file != null
            ? [_file]
            : Directory.GetFiles(_folder!, "*.pdf",
                _recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly)
                .ToList();

        if (paths.Count == 0)
        {
            Console.WriteLine("No PDF files found.");
            return 0;
        }

        Console.WriteLine($"Processing {paths.Count} file(s)...");

        var progress = new Progress<(int done, int total)>(p =>
            Console.Write($"\r  {p.done}/{p.total}"));

        var results = AppContext.Ocr
            .ProcessBatchAsync(paths, progress, CancellationToken.None)
            .GetAwaiter().GetResult()
            .ToList();

        Console.WriteLine();
        AppContext.Csv.Export(results, _output);

        var errors = results.Count(r => r.HasError);
        var unmatched = results.SelectMany(r => r.Pages).Count(p => p.Unmatched);
        Console.WriteLine($"Done. {results.Count} files | {errors} errors | {unmatched} unmatched pages");
        Console.WriteLine($"Output: {Path.GetFullPath(_output)}");
        return 0;
    }
}
