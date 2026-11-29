using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace LogAnalyzer.Core;

public partial class PlainTextLogParser : LogParserBase
{
    [GeneratedRegex(@"^\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}")]
    private static partial Regex RecordStart();

    public override bool IsRecordStart(string line) => RecordStart().IsMatch(line);

    public override bool TryParse(string line, [NotNullWhen(true)] out LogEntry? entry, [NotNullWhen(false)] out string? error)
    {
        entry = null;

        var parts = line.Split(' ', 5);
        if (parts.Length < 5)
        {
            error = "Expected 5 parts: date, time, level, source, message.";
            return false;
        }

        if (!TryParseTimestamp($"{parts[0]} {parts[1]}", out var timestamp))
        {
            error = $"Invalid timestamp: '{parts[0]} {parts[1]}'.";
            return false;
        }

        if (!TryParseLevel(parts[2], out var level))
        {
            error = $"Unknown log level: '{parts[2]}'.";
            return false;
        }

        entry = new LogEntry(timestamp, level, parts[3], parts[4]);
        error = null;
        return true;
    }

    public override LogEntry Parse(string line) => ParseOrThrow(line);
}