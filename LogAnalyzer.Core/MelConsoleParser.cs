using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace LogAnalyzer.Core;

public partial class MelConsoleParser : LogParserBase
{
    private const string Indent = "      ";

    [GeneratedRegex(@"^(?:(?<time>\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}) )?(?<level>trce|dbug|info|warn|fail|crit): (?<category>.+)\[(?<event>\d+)\]$")]
    private static partial Regex Header();

    private static LogLevel LevelFromAbbreviation(string abbreviation) => abbreviation switch
    {
        "trce" or "dbug" => LogLevel.Debug,
        "info" => LogLevel.Info,
        "warn" => LogLevel.Warn,
        "fail" => LogLevel.Error,
        "crit" => LogLevel.Fatal,
        _ => throw new ArgumentOutOfRangeException(nameof(abbreviation), abbreviation, "The header pattern allows only six abbreviations.")
    };

    private static string RemoveIndent(string line) =>
        line.StartsWith(Indent, StringComparison.Ordinal) ? line[Indent.Length..] : line;

    public override bool IsRecordStart(string line) => Header().IsMatch(line);

    public override bool TryParse(string line, [NotNullWhen(true)] out LogEntry? entry, [NotNullWhen(false)] out string? error)
    {
        entry = null;

        var lines = line.Split('\n');
        var header = Header().Match(lines[0]);
        if (!header.Success)
        {
            error = "Not a Microsoft.Extensions.Logging console header.";
            return false;
        }

        DateTimeOffset? timestamp = null;
        if (header.Groups["time"].Success)
        {
            if (!TryParseTimestamp(header.Groups["time"].Value, out var parsed))
            {
                error = $"Invalid timestamp: '{header.Groups["time"].Value}'.";
                return false;
            }

            timestamp = parsed;
        }

        var message = string.Join("\n", lines.Skip(1).Select(RemoveIndent));
        var fields = new Dictionary<string, string> { ["eventId"] = header.Groups["event"].Value };

        entry = new LogEntry(
            timestamp,
            LevelFromAbbreviation(header.Groups["level"].Value),
            header.Groups["category"].Value,
            message,
            fields);
        error = null;
        return true;
    }
}