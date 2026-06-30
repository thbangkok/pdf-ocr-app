using ManyConsole;

namespace PdfOcrApp.Cli.Commands;

public class InspectCommand : ConsoleCommand
{
    private string? _file;

    public InspectCommand()
    {
        IsCommand("inspect", "Show which template matches a PDF and with what confidence");
        HasRequiredOption("file=", "Path to PDF file", v => _file = v);
    }

    public override int Run(string[] remainingArguments)
    {
        var result = AppContext.Ocr
            .ProcessFileAsync(_file!, ct: CancellationToken.None)
            .GetAwaiter().GetResult();

        if (result.HasError)
        {
            Console.Error.WriteLine($"Error: {result.ErrorMessage}");
            return 1;
        }

        foreach (var page in result.Pages)
        {
            Console.WriteLine($"Page {page.PageNumber}:");
            Console.WriteLine($"  Template : {page.MatchedTemplateName ?? "(none)"}");
            Console.WriteLine($"  Detection: {page.DetectionConfidence:P0}");
            Console.WriteLine($"  Fields   : {page.Fields.Count}");
            foreach (var f in page.Fields)
                Console.WriteLine($"    {f.FieldName,-25} = {f.Value ?? "(empty)",-30} conf={f.Confidence:F2} valid={f.PassedValidation}");
        }

        return 0;
    }
}
