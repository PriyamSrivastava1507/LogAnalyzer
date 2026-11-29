using LogAnalyzer.Core;
using Xunit;

namespace LogAnalyzer.Tests;

public class MelJsonParserTests
{
    private readonly MelJsonParser _parser = new();

    [Fact]
    public void Parse_FullRecord_MapsEverything()
    {
        var entry = _parser.Parse("""{"Timestamp":"2026-11-21T17:00:00.0000000+00:00","EventId":14,"LogLevel":"Error","Category":"MyApp.Api","Message":"Request failed","Exception":"System.InvalidOperationException: Boom","State":{"Message":"Request failed","orderId":42,"{OriginalFormat}":"Request failed"}}""");

        Assert.Equal(new DateTimeOffset(2026, 11, 21, 17, 0, 0, TimeSpan.Zero), entry.TimeStamp);
        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.Equal("MyApp.Api", entry.Source);
        Assert.Equal("Request failed", entry.Message);
        Assert.Equal("14", entry.Fields!["eventId"]);
        Assert.Equal("42", entry.Fields["orderId"]);
        Assert.Contains("Boom", entry.Fields["exception"]);
        Assert.False(entry.Fields.ContainsKey("{OriginalFormat}"));
    }

    [Fact]
    public void Parse_TimeOnlyTimestamp_BecomesUnknownAndKeepsRawText()
    {
        var entry = _parser.Parse("""{"Timestamp":"02:28:19 ","EventId":0,"LogLevel":"Information","Category":"A","Message":"m"}""");

        Assert.Null(entry.TimeStamp);
        Assert.Equal("02:28:19", entry.Fields!["time"]);
    }

    [Fact]
    public void Parse_NoTimestamp_IsUnknown()
    {
        var entry = _parser.Parse("""{"EventId":0,"LogLevel":"Critical","Category":"A","Message":"m"}""");

        Assert.Null(entry.TimeStamp);
        Assert.Equal(LogLevel.Fatal, entry.Level);
    }

    [Theory]
    [InlineData("Trace", LogLevel.Debug)]
    [InlineData("Information", LogLevel.Info)]
    [InlineData("Warning", LogLevel.Warn)]
    [InlineData("Critical", LogLevel.Fatal)]
    public void Parse_MapsLevelNames(string levelText, LogLevel expected)
    {
        var entry = _parser.Parse($$"""{"LogLevel":"{{levelText}}","Category":"A","Message":"m"}""");

        Assert.Equal(expected, entry.Level);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("""{"LogLevel":"Nope","Category":"A","Message":"m"}""")]
    [InlineData("""{"LogLevel":"Error","Message":"m"}""")]
    [InlineData("""{"Timestamp":"2026-13-99T00:00:00Z","LogLevel":"Error","Category":"A","Message":"m"}""")]
    public void Parse_BadLine_Throws(string line)
    {
        Assert.Throws<LogParseException>(() => _parser.Parse(line));
    }

    [Fact]
    public void Detector_PicksMelJsonParser()
    {
        var parser = LogFormatDetector.Detect(["""{"LogLevel":"Information","Category":"A","Message":"m"}"""]);

        Assert.IsType<MelJsonParser>(parser);
    }
}