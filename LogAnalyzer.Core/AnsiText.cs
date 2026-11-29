using System.Text.RegularExpressions;

namespace LogAnalyzer.Core;

public static partial class AnsiText
{
    [GeneratedRegex(@"\x1B\[[0-9;?]*[ -/]*[@-~]")]
    private static partial Regex EscapeSequence();

    public static string Strip(string line) =>
        line.Contains('\u001b') ? EscapeSequence().Replace(line, "") : line;
}