using System.Text.Json;
using NLog;
using PdfOcrApp.Core.Models;

namespace PdfOcrApp.Core.Services;

public class TemplateEngine
{
    private static readonly Logger Log = LogManager.GetCurrentClassLogger();
    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };

    private readonly string _templateDir;

    public TemplateEngine(string templateDir)
    {
        _templateDir = templateDir;
        Directory.CreateDirectory(_templateDir);
    }

    public List<OcrTemplate> LoadAll()
    {
        var templates = new List<OcrTemplate>();
        foreach (var file in Directory.GetFiles(_templateDir, "*.json"))
        {
            try
            {
                var json = File.ReadAllText(file);
                var t = JsonSerializer.Deserialize<OcrTemplate>(json, JsonOpts);
                if (t != null) templates.Add(t);
            }
            catch (Exception ex)
            {
                Log.Warn(ex, "Failed to load template file: {File}", file);
            }
        }
        Log.Debug("Loaded {Count} templates from {Dir}", templates.Count, _templateDir);
        return templates;
    }

    public OcrTemplate? GetById(string id)
        => LoadAll().FirstOrDefault(t => t.Id == id);

    public void Save(OcrTemplate template)
    {
        template.UpdatedAt = DateTime.UtcNow;
        var path = TemplatePath(template.Id);
        File.WriteAllText(path, JsonSerializer.Serialize(template, JsonOpts));
        Log.Info("Saved template '{Name}' ({Id})", template.Name, template.Id);
    }

    public bool Delete(string id)
    {
        var path = TemplatePath(id);
        if (!File.Exists(path)) return false;
        File.Delete(path);
        Log.Info("Deleted template {Id}", id);
        return true;
    }

    public void UpdateFingerprint(string templateId, LayoutFingerprint fingerprint)
    {
        var template = GetById(templateId)
            ?? throw new InvalidOperationException($"Template {templateId} not found");
        template.Detection.LayoutFingerprint = fingerprint;
        Save(template);
    }

    public void RemoveSampleFromFingerprint(string templateId, string sampleHash)
    {
        var template = GetById(templateId)
            ?? throw new InvalidOperationException($"Template {templateId} not found");

        var fp = template.Detection.LayoutFingerprint;
        if (fp == null) return;

        fp.SampleHashes.Remove(sampleHash);
        fp.SampleCount = fp.SampleHashes.Count;

        if (fp.SampleCount < 3)
            Log.Warn("Template '{Name}' now has fewer than 3 fingerprint samples — reliability may be reduced", template.Name);

        Save(template);
    }

    private string TemplatePath(string id) => Path.Combine(_templateDir, $"{id}.json");
}
