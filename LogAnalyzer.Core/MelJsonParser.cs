using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace LogAnalyzer.Core;

public partial class MelJsonParser : LogParserBase
{
    [GeneratedRegex(@"^\d{4}-\d{2}-\d{2}")]
    private static partial Regex StartsWithDate();

    private static bool TryMapLevel(string text, out LogLevel level)
    {
        LogLevel? mapped = text switch
        {
            "Trace" or "Debug" => LogLevel.Debug,
            "Information" => LogLevel.Info,
            "Warning" => LogLevel.Warn,
            "Error" => LogLevel.Error,
            "Critical" => LogLevel.Fatal,
            _ => null
        };

        level = mapped ?? default;
        return mapped is not null;
    }

    private static Dictionary<string, string>? CollectFields(JsonElement root, string? unplacedTime)
    {
        var fields = new Dictionary<string, string>();

        if (root.TryGetProperty("EventId", out var eventId))
            fields["eventId"] = eventId.ToString();

        if (unplacedTime is not null)
            fields["time"] = unplacedTime;

        if (root.TryGetProperty("Exception", out var exception) && exception.ValueKind == JsonValueKind.String)
            fields["exception"] = exception.GetString() ?? "";

        if (root.TryGetProperty("State", out var state) && state.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in state.EnumerateObject())
            {
                if (property.Name is "Message" or "{OriginalFormat}")
                    continue;

                fields.TryAdd(property.Name, property.Value.ToString());
            }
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

            if (!JsonLines.TryGetRequiredString(root, "LogLevel", out var levelText)
                || !JsonLines.TryGetRequiredString(root, "Category", out var category)
                || !JsonLines.TryGetRequiredString(root, "Message", out var message))
            {
                error = "Missing or non-text required field (LogLevel, Category, Message).";
                return false;
            }

            if (!TryMapLevel(levelText, out var level))
            {
                error = $"Unknown log level: '{levelText}'.";
                return false;
            }

            if (!JsonLines.TryGetOptionalString(root, "Timestamp", out var timestampText))
            {
                error = "'Timestamp' must be text when present.";
                return false;
            }

            DateTimeOffset? timestamp = null;
            string? unplacedTime = null;

            if (!string.IsNullOrWhiteSpace(timestampText))
            {
                var trimmed = timestampText.Trim();

                if (StartsWithDate().IsMatch(trimmed))
                {
                    if (!TryParseTimestamp(trimmed, out var parsed))
                    {
                        error = $"Invalid timestamp: '{trimmed}'.";
                        return false;
                    }

                    timestamp = parsed;
                }
                else
                {
                    unplacedTime = trimmed;
                }
            }

            entry = new LogEntry(timestamp, level, category, message, CollectFields(root, unplacedTime));
            error = null;
            return true;
        }
    }
}