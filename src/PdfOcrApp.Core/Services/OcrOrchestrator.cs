using System.Diagnostics;
using System.Text.Json;
using NLog;
using PdfOcrApp.Core.Models;

namespace PdfOcrApp.Core.Services;

public class OcrOrchestrator
{
    private static readonly Logger Log = LogManager.GetCurrentClassLogger();
    private static readonly Logger OcrLog = LogManager.GetLogger("ocr");
    private static readonly JsonSerializerOptions JsonOpts = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };

    private readonly string _enginePath;
    private readonly TemplateEngine _templateEngine;

    public OcrOrchestrator(string enginePath, TemplateEngine templateEngine)
    {
        _enginePath = enginePath;
        _templateEngine = templateEngine;
    }

    public async Task<OcrFileResult> ProcessFileAsync(string pdfPath, OcrTemplate? forceTemplate = null, CancellationToken ct = default)
    {
        Log.Info("Processing file: {Path}", pdfPath);

        var templates = _templateEngine.LoadAll();
        var request = new OcrRequest
        {
            PdfPath = pdfPath,
            Template = forceTemplate,
            DetectTemplate = forceTemplate == null,
            AvailableTemplates = forceTemplate == null ? templates : []
        };

        try
        {
            var response = await CallEngineAsync("process", request, ct);
            var result = JsonSerializer.Deserialize<OcrFileResult>(response, JsonOpts)
                ?? throw new InvalidOperationException("Empty response from OCR engine");

            OcrLog.Info("File={File} Pages={Pages} Matched={Matched}",
                result.FileName, result.Pages.Count,
                result.Pages.Count(p => !p.Unmatched));

            return result;
        }
        catch (Exception ex)
        {
            Log.Error(ex, "OCR failed for {Path}", pdfPath);
            return new OcrFileResult { FilePath = pdfPath, ErrorMessage = ex.Message };
        }
    }

    public async Task<IEnumerable<OcrFileResult>> ProcessBatchAsync(
        IEnumerable<string> pdfPaths,
        IProgress<(int done, int total)>? progress = null,
        CancellationToken ct = default)
    {
        var paths = pdfPaths.ToList();
        var results = new List<OcrFileResult>();

        for (int i = 0; i < paths.Count; i++)
        {
            ct.ThrowIfCancellationRequested();
            results.Add(await ProcessFileAsync(paths[i], ct: ct));
            progress?.Report((i + 1, paths.Count));
        }

        return results;
    }

    public async Task<FingerprintBuildResult> BuildFingerprintAsync(FingerprintBuildRequest request, CancellationToken ct = default)
    {
        Log.Info("Building fingerprint from {Count} samples", request.SamplePdfPaths.Count);
        var response = await CallEngineAsync("build_fingerprint", request, ct);
        return JsonSerializer.Deserialize<FingerprintBuildResult>(response, JsonOpts)
            ?? throw new InvalidOperationException("Empty response from OCR engine");
    }

    private async Task<string> CallEngineAsync(string command, object payload, CancellationToken ct)
    {
        var input = JsonSerializer.Serialize(new { command, payload }, JsonOpts);

        var psi = new ProcessStartInfo(_enginePath)
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        using var proc = Process.Start(psi)
            ?? throw new InvalidOperationException("Failed to start OCR engine");

        await proc.StandardInput.WriteAsync(input);
        proc.StandardInput.Close();

        var output = await proc.StandardOutput.ReadToEndAsync(ct);
        var errors = await proc.StandardError.ReadToEndAsync(ct);

        await proc.WaitForExitAsync(ct);

        if (!string.IsNullOrWhiteSpace(errors))
            Log.Debug("OCR engine stderr: {Errors}", errors);

        if (proc.ExitCode != 0)
            throw new InvalidOperationException($"OCR engine exited with code {proc.ExitCode}: {errors}");

        return output;
    }
}
