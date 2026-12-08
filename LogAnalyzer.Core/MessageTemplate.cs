using System.Text.RegularExpressions;

namespace LogAnalyzer.Core;

public static partial class MessageTemplate
{
    [GeneratedRegex(@"\b[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}\b")]
    private static partial Regex GuidPattern();

    [GeneratedRegex(@"\b\d{1,3}(?:\.\d{1,3}){3}\b")]
    private static partial Regex Ipv4Pattern();

    [GeneratedRegex(@"\d+(?:\.\d+)?")]
    private static partial Regex NumberPattern();

    public static string FirstLine(string message)
    {
        var end = message.IndexOf('\n');
        return end < 0 ? message : message[..end];
    }

    public static string Normalize(string message)
    {
        var text = FirstLine(message);
        text = GuidPattern().Replace(text, "<guid>");
        text = Ipv4Pattern().Replace(text, "<ip>");
        return NumberPattern().Replace(text, "<n>");
    }
}