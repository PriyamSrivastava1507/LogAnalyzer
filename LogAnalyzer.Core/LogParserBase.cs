using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace LogAnalyzer.Core;

public abstract class LogParserBase : ILogParser
{
    protected static bool TryParseLevel(string text, out LogLevel level) =>
        Enum.TryParse<LogLevel>(text, ignoreCase: true, out level) && Enum.IsDefined(level);

    protected static bool TryParseTimestamp(string text, out DateTimeOffset timestamp) =>
        DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out timestamp);

    protected static LogLevel ParseLevel(string text, string line) =>
        TryParseLevel(text, out var level)
            ? level
            : throw new LogParseException($"Unknown log level: '{text}'.", line);

    protected static DateTimeOffset ParseTimestamp(string text, string line) =>
        TryParseTimestamp(text, out var timestamp)
            ? timestamp
            : throw new LogParseException($"Invalid timestamp: '{text}'.", line);

    protected static LogLevel LevelFromStatus(int status) => status switch
    {
        >= 500 => LogLevel.Error,
        >= 400 => LogLevel.Warn,
        _ => LogLevel.Info
    };

    protected LogEntry ParseOrThrow(string line) =>
        TryParse(line, out var entry, out var error)
            ? entry
            : throw new LogParseException(error, line);

    public abstract LogEntry Parse(string line);

    public virtual bool TryParse(string line, [NotNullWhen(true)] out LogEntry? entry, [NotNullWhen(false)] out string? error)
    {
        try
        {
            entry = Parse(line);
            error = null;
            return true;
        }
        catch (LogParseException ex)
        {
            entry = null;
            error = ex.Message;
            return false;
        }
    }

    public virtual bool IsRecordStart(string line) => true;

    public virtual bool TryHandleDirective(string line) => false;
}