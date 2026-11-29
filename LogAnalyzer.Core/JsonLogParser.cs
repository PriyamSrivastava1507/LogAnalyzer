using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

namespace LogAnalyzer.Core;

public class JsonLogParser : LogParserBase
{
    private static Dictionary<string, string>? CollectExtraFields(JsonElement root)
    {
        var fields = new Dictionary<string, string>();
        foreach (var property in root.EnumerateObject())
        {
            if (property.Name is "timestamp" or "level" or "source" or "message")
                continue;

            fields[property.Name] = property.Value.ToString();
        }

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

            if (!JsonLines.TryGetRequiredString(root, "timestamp", out var timestampText)
                || !JsonLines.TryGetRequiredString(root, "level", out var levelText)
                || !JsonLines.TryGetRequiredString(root, "source", out var source)
                || !JsonLines.TryGetRequiredString(root, "message", out var message))
            {
                error = "Missing or non-text required field (timestamp, level, source, message).";
                return false;
            }

            if (!TryParseTimestamp(timestampText, out var timestamp))
            {
                error = $"Invalid timestamp: '{timestampText}'.";
                return false;
            }

            if (!TryParseLevel(levelText, out var level))
            {
                error = $"Unknown log level: '{levelText}'.";
                return false;
            }

            entry = new LogEntry(timestamp, level, source, message, CollectExtraFields(root));
            error = null;
            return true;
        }
    }
}