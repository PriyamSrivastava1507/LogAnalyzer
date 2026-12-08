using LogAnalyzer.Core;
using Xunit;

namespace LogAnalyzer.Tests;

public class LogStatsTests
{
    private static readonly LogEntry[] Entries =
    [
        new(null, LogLevel.Info, "Api", "a"),
        new(null, LogLevel.Info, "api", "b"),
        new(null, LogLevel.Info, "Db", "c")
    ];

    [Fact]
    public void CountsBy_WithComparer_MergesKeysIgnoringCase()
    {
        var result = Entries.CountBySelector(e => e.Source, StringComparer.OrdinalIgnoreCase).ToList();

        Assert.Equal(2, result.Count);
        Assert.Equal(("Api", 2), result[0]);
        Assert.Equal(("Db", 1), result[1]);
    }

    [Fact]
    public void CountsBy_WithoutComparer_StaysCaseSensitive()
    {
        var result = Entries.CountBySelector(e => e.Source).ToList();

        Assert.Equal(3, result.Count);
    }
}