using System.Globalization;
using CsvHelper;
using NLog;
using PdfOcrApp.Core.Models;

namespace PdfOcrApp.Core.Services;

public class CsvExporter
{
    private static readonly Logger Log = LogManager.GetCurrentClassLogger();

    public void Export(IEnumerable<OcrFileResult> results, string outputPath)
    {
        var rows = BuildRows(results.ToList());

        using var writer = new StreamWriter(outputPath, append: false, System.Text.Encoding.UTF8);
        using var csv = new CsvWriter(writer, CultureInfo.InvariantCulture);

        if (!rows.Any())
        {
            Log.Warn("No results to export");
            return;
        }

        // write dynamic headers
        var headers = rows[0].Keys.ToList();
        foreach (var h in headers) csv.WriteField(h);
        csv.NextRecord();

        foreach (var row in rows)
        {
            foreach (var h in headers) csv.WriteField(row.GetValueOrDefault(h, ""));
            csv.NextRecord();
        }

        Log.Info("Exported {Count} rows to {Path}", rows.Count, outputPath);
    }

    private static List<Dictionary<string, string>> BuildRows(List<OcrFileResult> results)
    {
        var rows = new List<Dictionary<string, string>>();

        foreach (var file in results)
        {
            if (file.HasError)
            {
                rows.Add(new Dictionary<string, string>
                {
                    ["file"] = file.FileName,
                    ["page"] = "",
                    ["template"] = "",
                    ["detection_confidence"] = "",
                    ["unmatched"] = "true",
                    ["error"] = file.ErrorMessage ?? ""
                });
                continue;
            }

            foreach (var page in file.Pages)
            {
                var row = new Dictionary<string, string>
                {
                    ["file"] = file.FileName,
                    ["page"] = page.PageNumber.ToString(),
                    ["template"] = page.MatchedTemplateName ?? "",
                    ["detection_confidence"] = page.DetectionConfidence.ToString("F2"),
                    ["unmatched"] = page.Unmatched.ToString().ToLower()
                };

                foreach (var field in page.Fields)
                {
                    row[field.FieldName] = field.Value ?? "";
                    row[$"{field.FieldName}_conf"] = field.Confidence.ToString("F2");
                    row[$"{field.FieldName}_valid"] = field.PassedValidation.ToString().ToLower();
                }

                rows.Add(row);
            }
        }

        return rows;
    }
}
