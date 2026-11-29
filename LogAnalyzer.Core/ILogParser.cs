using System.Diagnostics.CodeAnalysis;

namespace LogAnalyzer.Core;

public interface ILogParser
{
    LogEntry Parse(string line);

    bool TryParse(string line, [NotNullWhen(true)] out LogEntry? entry, [NotNullWhen(false)] out string? error);

    bool IsRecordStart(string line);

    bool TryHandleDirective(string line);
}