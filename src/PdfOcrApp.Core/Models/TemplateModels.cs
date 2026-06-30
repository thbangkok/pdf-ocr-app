using System.Text.Json.Serialization;

namespace PdfOcrApp.Core.Models;

public class OcrZone
{
    public double X { get; set; }
    public double Y { get; set; }
    public double W { get; set; }
    public double H { get; set; }
}

public class TemplateField
{
    public string Name { get; set; } = "";
    public OcrZone Zone { get; set; } = new();
    public string? ValidationRegex { get; set; }
    public bool Required { get; set; }
}

public class SignatureDetection
{
    public string Text { get; set; } = "";
    public OcrZone Zone { get; set; } = new();
    public double MinConfidence { get; set; } = 0.8;
}

public class LayoutAnchor
{
    public OcrZone Zone { get; set; } = new();
    public string? Pattern { get; set; }
}

public class LayoutFingerprint
{
    public int SampleCount { get; set; }
    public double AvgSimilarity { get; set; }
    public List<LayoutAnchor> Anchors { get; set; } = [];
    public List<string> SampleHashes { get; set; } = [];
}

public class TemplateDetection
{
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public DetectionMethod Method { get; set; } = DetectionMethod.Signature;
    public SignatureDetection? Signature { get; set; }
    public LayoutFingerprint? LayoutFingerprint { get; set; }
}

public enum DetectionMethod
{
    Signature,
    Layout,
    Both
}

public class OcrTemplate
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string Name { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public TemplateDetection Detection { get; set; } = new();
    public List<TemplateField> Fields { get; set; } = [];
}
