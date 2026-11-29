using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace LogAnalyzer.Core;

public partial class SerilogJsonParser : LogParserBase
{
    private static bool TryMapLevel(string? text, out LogLevel level)
    {
        LogLevel? mapped = text switch
        {
            null => LogLevel.Info,
            "Verbose" or "Debug" => LogLevel.Debug,
            "Information" => LogLevel.Info,
            "Warning" => LogLevel.Warn,
            "Error" => LogLevel.Error,
            "Fatal" => LogLevel.Fatal,
            _ => null
        };

        level = mapped ?? default;
        return mapped is not null;
    }

    [GeneratedRegex(@"\{(?<name>[@$]?\w+)(?:[,:][^}]*)?\}")]
    private static partial Regex TemplateToken();

    private static string RenderTemplate(string template, JsonElement root) =>
        TemplateToken().Replace(template, match =>
        {
            var name = match.Groups["name"].Value.TrimStart('@', '$');
            return root.TryGetProperty(name, out var value) ? value.ToString() : match.Value;
        });

    private static Dictionary<string, string>? CollectFields(JsonElement root)
    {
        var fields = new Dictionary<string, string>();
        foreach (var property in root.EnumerateObject())
        {
            if (property.Name.StartsWith('@') || property.Name == "SourceContext")
                continue;

            fields[property.Name] = property.Value.ToString();
        }

        if (root.TryGetProperty("@x", out var exception) && exception.ValueKind == JsonValueKind.String)
            fields["exception"] = exception.GetString() ?? "";

        return fields.Count > 0 ? fields : null;
    }

    public override bool TryParse(string line, [NotNullWhen(true)] out LogEntry? entry, [NotNullWhen(false)] out string? error)
    {
        entry = null;

        if (!JsonLines.TryParseObject(line, out var document, out error))
            return false;

        using (document)
        {
            var root = document.RootElement;

            if (!JsonLines.TryGetRequiredString(root, "@t", out var timestampText)
                || !TryParseTimestamp(timestampText, out var timestamp))
            {
                error = "Missing or invalid '@t' timestamp.";
                return false;
            }

            if (!JsonLines.TryGetOptionalString(root, "@l", out var levelText)
                || !TryMapLevel(levelText, out var level))
            {
                error = $"Unknown Serilog level: '{levelText}'.";
                return false;
            }

            if (!JsonLines.TryGetOptionalString(root, "@m", out var rendered)
                || !JsonLines.TryGetOptionalString(root, "@mt", out var template)
                || !JsonLines.TryGetOptionalString(root, "SourceContext", out var source))
            {
                error = "'@m', '@mt' and 'SourceContext' must be text when present.";
                return false;
            }

            var message = rendered ?? (template is null ? "" : RenderTemplate(template, root));

            entry = new LogEntry(timestamp, level, source ?? "serilog", message, CollectFields(root));
            error = null;
            return true;
        }
    }
}