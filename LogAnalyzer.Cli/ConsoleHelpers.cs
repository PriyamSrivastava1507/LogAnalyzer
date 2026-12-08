using LogAnalyzer.Core;

namespace LogAnalyzer.Cli;

public static class ConsoleHelpers
{
    public static ConsoleColor ColorFor(LogLevel level) => level switch
    {
        LogLevel.Error => ConsoleColor.Red,
        LogLevel.Warn => ConsoleColor.Yellow,
        LogLevel.Info => ConsoleColor.Green,
        LogLevel.Fatal => ConsoleColor.Magenta,
        _ => ConsoleColor.Gray
    };

    public static string Clock(DateTimeOffset? time) =>
        time?.ToString("HH:mm:ss") ?? "--:--:--";

    public static void PrintEntry(LogEntry entry, IReadOnlySet<string> criticalSources)
    {
        var lines = entry.Message.Split('\n');
        var time = entry.TimeStamp?.ToString("HH:mm:ss") ?? "--:--:--";

        var shown = lines.Length > 1 ? $"{lines[0]} (+{lines.Length - 1} more lines)" : lines[0];

        Console.ForegroundColor = ColorFor(entry.Level);
        var marker = entry.Level >= LogLevel.Error && criticalSources.Contains(entry.Source)
            ? $" [{entry.Source.ToUpperInvariant()} ALERT]"
            : "";
        Console.WriteLine($"  {time} {entry.Level} {entry.Source}: {shown}{marker}");
        Console.ResetColor();
    }
}
