using LogAnalyzer.Core;
using Xunit;

namespace LogAnalyzer.Tests;

public class IisLogParserTests
{
    private const string FieldsLine = "#Fields: date time s-ip cs-method cs-uri-stem cs-uri-query s-port cs-username c-ip cs(User-Agent) sc-status sc-substatus sc-win32-status time-taken";

    private static IisLogParser ParserWithHeader()
    {
        var parser = new IisLogParser();
        parser.TryHandleDirective(FieldsLine);
        return parser;
    }

    [Fact]
    public void Parse_ValidLine_MapsColumns()
    {
        var entry = ParserWithHeader().Parse("2026-11-21 16:00:05 10.0.0.4 GET /api/orders/42 id=42 443 - 198.51.100.2 Mozilla/5.0+(Windows) 500 0 0 210");

        Assert.Equal(new DateTimeOffset(2026, 11, 21, 16, 0, 5, TimeSpan.Zero), entry.TimeStamp);
        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.Equal("iis", entry.Source);
        Assert.Equal("GET /api/orders/42 500", entry.Message);
        Assert.Equal("198.51.100.2", entry.Fields!["ip"]);
        Assert.Equal("Mozilla/5.0 (Windows)", entry.Fields["userAgent"]);
        Assert.Equal("210", entry.Fields["timeTakenMs"]);
        Assert.False(entry.Fields.ContainsKey("cs-username"));
    }

    [Fact]
    public void Parse_WithoutFieldsDirective_Throws()
    {
        var parser = new IisLogParser();

        Assert.Throws<LogParseException>(() => parser.Parse("2026-11-21 16:00:05 10.0.0.4 GET / - 443 - 1.1.1.1 ua 200 0 0 5"));
    }

    [Fact]
    public void Parse_WrongColumnCount_Throws()
    {
        Assert.Throws<LogParseException>(() => ParserWithHeader().Parse("2026-11-21 16:00:09 broken line"));
    }

    [Fact]
    public void TryHandleDirective_SwallowsCommentLinesOnly()
    {
        var parser = new IisLogParser();

        Assert.True(parser.TryHandleDirective("#Software: IIS"));
        Assert.False(parser.TryHandleDirective("2026-11-21 16:00:05 10.0.0.4 GET / - 443 - 1.1.1.1 ua 200 0 0 5"));
    }

    [Fact]
    public void Detector_PicksIisParser()
    {
        var parser = LogFormatDetector.Detect(
        [
            FieldsLine,
            "2026-11-21 16:00:05 10.0.0.4 GET / - 443 - 1.1.1.1 ua 200 0 0 5"
        ]);

        Assert.IsType<IisLogParser>(parser);
    }

    [Fact]
    public void TryParse_WithoutDirective_ReturnsFalse()
    {
        var ok = new IisLogParser().TryParse("2026-11-21 16:00:05 10.0.0.4 GET / - 443 - 1.1.1.1 ua 200 0 0 5", out _, out var error);

        Assert.False(ok);
        Assert.Contains("#Fields", error);
    }
}