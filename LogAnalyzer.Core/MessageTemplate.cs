using System.Text.RegularExpressions;

namespace LogAnalyzer.Core;

public static partial class MessageTemplate
{
    [GeneratedRegex(@"\x22[^\x22\r\n]*\x22|(?<!\w)'[^'\r\n]*'(?!\w)")]
    private static partial Regex QuotedPattern();

    [GeneratedRegex(@"\b[\w.+-]+@[\w-]+(?:\.[\w-]+)+\b")]
    private static partial Regex EmailPattern();

    [GeneratedRegex(@"\b[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}\b")]
    private static partial Regex GuidPattern();

    [GeneratedRegex(@"\b\d{1,3}(?:\.\d{1,3}){3}\b")]
    private static partial Regex Ipv4Pattern();

    [GeneratedRegex(@"\b(?:0[xX][0-9a-fA-F]+|(?=[0-9a-fA-F]*\d)(?=[0-9a-fA-F]*[a-fA-F])[0-9a-fA-F]{7,})\b")]
    private static partial Regex HexPattern();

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
        text = QuotedPattern().Replace(text, "<str>");
        text = EmailPattern().Replace(text, "<email>");
        text = GuidPattern().Replace(text, "<guid>");
        text = Ipv4Pattern().Replace(text, "<ip>");
        text = HexPattern().Replace(text, "<hex>");
        return NumberPattern().Replace(text, "<n>");
    }
}