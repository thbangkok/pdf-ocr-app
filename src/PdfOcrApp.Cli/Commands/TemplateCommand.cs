using ManyConsole;

namespace PdfOcrApp.Cli.Commands;

public class TemplateCommand : ConsoleCommand
{
    private bool _list;
    private string? _deleteId;
    private string? _exportId;
    private string _exportOut = "template_export.json";

    public TemplateCommand()
    {
        IsCommand("template", "Manage OCR templates");
        HasOption("list", "List all templates", _ => _list = true);
        HasOption("delete=", "Delete a template by ID", v => _deleteId = v);
        HasOption("export=", "Export a template by ID", v => _exportId = v);
        HasOption("out=", "Export output path (default: template_export.json)", v => _exportOut = v);
    }

    public override int Run(string[] remainingArguments)
    {
        if (_list)
        {
            var templates = AppContext.Templates.LoadAll();
            if (!templates.Any())
            {
                Console.WriteLine("No templates found.");
                return 0;
            }
            Console.WriteLine($"{"ID",-36}  {"Name",-30}  {"Method",-12}  {"Fields"}");
            Console.WriteLine(new string('-', 90));
            foreach (var t in templates)
                Console.WriteLine($"{t.Id,-36}  {t.Name,-30}  {t.Detection.Method,-12}  {t.Fields.Count}");
            return 0;
        }

        if (_deleteId != null)
        {
            if (AppContext.Templates.Delete(_deleteId))
                Console.WriteLine($"Deleted template {_deleteId}");
            else
                Console.Error.WriteLine($"Template {_deleteId} not found");
            return 0;
        }

        if (_exportId != null)
        {
            var t = AppContext.Templates.GetById(_exportId);
            if (t == null)
            {
                Console.Error.WriteLine($"Template {_exportId} not found");
                return 1;
            }
            var json = System.Text.Json.JsonSerializer.Serialize(t, new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_exportOut, json);
            Console.WriteLine($"Exported to {_exportOut}");
            return 0;
        }

        Console.Error.WriteLine("Specify --list, --delete, or --export");
        return 1;
    }
}
