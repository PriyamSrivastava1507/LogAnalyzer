using System.Diagnostics.CodeAnalysis;
using System.Text.Json;

namespace LogAnalyzer.Core;

internal static class JsonLines
{
    public static bool TryGetOptionalString(JsonElement root, string name, out string? value)
    {
        value = null;

        if (!root.TryGetProperty(name, out var element))
            return true;

        switch (element.ValueKind)
        {
            case JsonValueKind.String:
                value = element.GetString();
                return true;
            case JsonValueKind.Null:
                return true;
            default:
                return false;
        }
    }

    public static bool TryGetRequiredString(JsonElement root, string name, out string value)
    {
        value = "";

        if (!root.TryGetProperty(name, out var element))
            return false;

        switch (element.ValueKind)
        {
            case JsonValueKind.String:
                value = element.GetString() ?? "";
                return true;
            case JsonValueKind.Null:
                return true;
            default:
                return false;
        }
    }

    public static bool TryParseObject(string line, [NotNullWhen(true)] out JsonDocument? document, [NotNullWhen(false)] out string? error)
    {
        document = null;

        var trimmed = line.AsSpan().TrimStart();
        if (trimmed.IsEmpty || trimmed[0] != '{')
        {
            error = "Not a JSON object.";
            return false;
        }

        try
        {
            document = JsonDocument.Parse(line);
            error = null;
            return true;
        }
        catch (JsonException ex)
        {
            error = $"Invalid JSON: {ex.Message}";
            return false;
        }
    }
}