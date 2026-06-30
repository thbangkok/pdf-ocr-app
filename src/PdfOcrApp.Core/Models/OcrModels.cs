namespace PdfOcrApp.Core.Models;

public class OcrRequest
{
    public string PdfPath { get; set; } = "";
    public OcrTemplate? Template { get; set; }
    public bool DetectTemplate { get; set; } = true;
    public List<OcrTemplate> AvailableTemplates { get; set; } = [];
}

public class OcrFieldResult
{
    public string FieldName { get; set; } = "";
    public string? Value { get; set; }
    public double Confidence { get; set; }
    public bool PassedValidation { get; set; }
}

public class OcrPageResult
{
    public int PageNumber { get; set; }
    public string? MatchedTemplateId { get; set; }
    public string? MatchedTemplateName { get; set; }
    public double DetectionConfidence { get; set; }
    public List<OcrFieldResult> Fields { get; set; } = [];
    public bool Unmatched => MatchedTemplateId == null;
}

public class OcrFileResult
{
    public string FilePath { get; set; } = "";
    public string FileName => Path.GetFileName(FilePath);
    public List<OcrPageResult> Pages { get; set; } = [];
    public string? ErrorMessage { get; set; }
    public bool HasError => ErrorMessage != null;
}

public class FingerprintBuildRequest
{
    public List<string> SamplePdfPaths { get; set; } = [];
    public List<string> ExistingHashes { get; set; } = [];
}

public class FingerprintBuildResult
{
    public double AvgSimilarity { get; set; }
    public bool SufficientForTemplate { get; set; }
    public LayoutFingerprint? Fingerprint { get; set; }
    public string? Message { get; set; }
}
