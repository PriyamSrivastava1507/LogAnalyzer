using LogAnalyzer.Core;
using Xunit;

namespace LogAnalyzer.Tests;

public class MelConsoleParserTests
{
    private readonly MelConsoleParser _parser = new();

    [Fact]
    public void Parse_ValidRecord_MapsEverything()
    {
        var entry = _parser.Parse("fail: MyApp.Api[7]\n      Unhandled exception\n      System.InvalidOperationException: Boom");

        Assert.Null(entry.TimeStamp);
        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.Equal("MyApp.Api", entry.Source);
        Assert.Equal("Unhandled exception\nSystem.InvalidOperationException: Boom", entry.Message);
        Assert.Equal("7", entry.Fields!["eventId"]);
    }

    [Fact]
    public void Parse_WithTimestampPrefix_ReadsTimestamp()
    {
        var entry = _parser.Parse("2026-11-21 16:30:00 info: MyApp.Startup[0]\n      Application started");

        Assert.Equal(new DateTimeOffset(2026, 11, 21, 16, 30, 0, TimeSpan.Zero), entry.TimeStamp);
        Assert.Equal("Application started", entry.Message);
    }

    [Theory]
    [InlineData("trce", LogLevel.Debug)]
    [InlineData("fail", LogLevel.Error)]
    [InlineData("crit", LogLevel.Fatal)]
    public void Parse_MapsAbbreviatedLevels(string abbreviation, LogLevel expected)
    {
        var entry = _parser.Parse($"{abbreviation}: MyApp.Svc[0]\n      msg");

        Assert.Equal(expected, entry.Level);
    }

    [Theory]
    [InlineData("this is not a header")]
    [InlineData("info: MyApp.Svc without event id")]
    [InlineData("2026-13-99 25:00:00 info: MyApp.Svc[0]")]
    public void Parse_BadRecord_Throws(string record)
    {
        Assert.Throws<LogParseException>(() => _parser.Parse(record));
    }

    [Theory]
    [InlineData("warn: MyApp.Svc[0]", true)]
    [InlineData("      Order 42 is delayed", false)]
    public void IsRecordStart_OnlyHeadersStartARecord(string line, bool expected)
    {
        Assert.Equal(expected, _parser.IsRecordStart(line));
    }

    [Fact]
    public void Detector_PicksMelParser()
    {
        var parser = LogFormatDetector.Detect(["info: MyApp.Startup[0]", "      Application started"]);

        Assert.IsType<MelConsoleParser>(parser);
    }
}