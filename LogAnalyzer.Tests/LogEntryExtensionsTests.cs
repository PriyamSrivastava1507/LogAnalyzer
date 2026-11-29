using LogAnalyzer.Core;
using Xunit;

namespace LogAnalyzer.Tests;

public class LogEntryExtensionsTests
{
    [Fact]
    public void Between_ExcludesEntriesWithoutTimestamp()
    {
        var entries = new[]
        {
            new LogEntry(new DateTimeOffset(2026, 11, 21, 10, 0, 0, TimeSpan.Zero), LogLevel.Info, "Api", "in range"),
            new LogEntry(null, LogLevel.Info, "Api", "unknown time")
        };

        var result = entries.Between(
            new DateTimeOffset(2026, 11, 21, 9, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 11, 21, 11, 0, 0, TimeSpan.Zero)).ToList();

        Assert.Single(result);
        Assert.Equal("in range", result[0].Message);
    }
}