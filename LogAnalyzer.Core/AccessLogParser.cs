using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.RegularExpressions;

namespace LogAnalyzer.Core;

public partial class AccessLogParser : LogParserBase
{
    [GeneratedRegex("""^(?<ip>\S+) \S+ (?<user>\S+) \[(?<time>[^\]]+)\] "(?<method>\S+) (?<path>\S+)[^"]*" (?<status>\d{3}) (?<bytes>\S+)(?: "(?<referer>[^"]*)" "(?<agent>[^"]*)")?$""")]
    private static partial Regex AccessLine();

    private static bool TryParseAccessTime(string text, out DateTimeOffset timestamp)
    {
        timestamp = default;
        var parts = text.Split(' ');

        return parts.Length == 2
            && parts[1].Length == 5
            && DateTimeOffset.TryParseExact(
                $"{parts[0]} {parts[1][..3]}:{parts[1][3..]}",
                "dd/MMM/yyyy:HH:mm:ss zzz",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out timestamp);
    }

    public override bool TryParse(string line, [NotNullWhen(true)] out LogEntry? entry, [NotNullWhen(false)] out string? error)
    {
        entry = null;

        var m = AccessLine().Match(line);
        if (!m.Success)
        {
            error = "Not a valid access log line.";
            return false;
        }

        if (!TryParseAccessTime(m.Groups["time"].Value, out var timestamp))
        {
            error = $"Invalid access-log timestamp: '{m.Groups["time"].Value}'.";
            return false;
        }

        var status = int.Parse(m.Groups["status"].Value);

        var fields = new Dictionary<string, string>
        {
            ["ip"] = m.Groups["ip"].Value,
            ["method"] = m.Groups["method"].Value,
            ["path"] = m.Groups["path"].Value,
            ["status"] = m.Groups["status"].Value,
            ["bytes"] = m.Groups["bytes"].Value
        };
        if (m.Groups["agent"].Success)
            fields["userAgent"] = m.Groups["agent"].Value;

        var message = $"{m.Groups["method"].Value} {m.Groups["path"].Value} {status}";
        entry = new LogEntry(timestamp, LevelFromStatus(status), "access", message, fields);
        error = null;
        return true;
    }

    public override LogEntry Parse(string line) => ParseOrThrow(line);
}