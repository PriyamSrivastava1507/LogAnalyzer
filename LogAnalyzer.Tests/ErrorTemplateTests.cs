using LogAnalyzer.Core;
using Xunit;

namespace LogAnalyzer.Tests;

public class ErrorTemplatesTests
{
    private static LogEntry Entry(string source, string message, DateTimeOffset? time) =>
        new(time, LogLevel.Error, source, message);

    private static DateTimeOffset At(int hour, int minute) =>
        new(2026, 11, 21, hour, minute, 0, TimeSpan.Zero);

    [Fact]
    public void Add_GroupsMessagesThatShareATemplate()
    {
        var templates = new ErrorTemplates();
        templates.Add(Entry("Db", "Timeout after 31ms", At(10, 0)));
        templates.Add(Entry("Db", "Timeout after 52ms", At(10, 5)));

        var top = Assert.Single(templates.Top(5));
        Assert.Equal(2, top.Count);
        Assert.Equal("Timeout after <n>ms", top.Template);
        Assert.Equal("Timeout after 31ms", top.Example);
        Assert.Equal(At(10, 0), top.FirstSeen);
        Assert.Equal(At(10, 5), top.LastSeen);
    }

    [Fact]
    public void Add_KeepsDifferentSourcesApart()
    {
        var templates = new ErrorTemplates();
        templates.Add(Entry("Db", "Timeout after 31ms", At(10, 0)));
        templates.Add(Entry("Api", "Timeout after 52ms", At(10, 5)));

        Assert.Equal(2, templates.DistinctCount);
    }

    [Fact]
    public void Add_StopsTrackingNewTemplatesAtTheCapButKeepsCountingKnownOnes()
    {
        var templates = new ErrorTemplates(maxTemplates: 2);
        templates.Add(Entry("A", "first", null));
        templates.Add(Entry("A", "second", null));
        templates.Add(Entry("A", "third", null));
        templates.Add(Entry("A", "first", null));

        Assert.Equal(2, templates.DistinctCount);
        Assert.Equal(1, templates.Overflow);
        Assert.Equal(2, templates.Top(5).First(t => t.Template == "first").Count);
    }

    [Fact]
    public void Add_IgnoresUnknownTimesWhenTrackingFirstAndLastSeen()
    {
        var templates = new ErrorTemplates();
        templates.Add(Entry("A", "boom", null));
        templates.Add(Entry("A", "boom", At(10, 0)));
        templates.Add(Entry("A", "boom", null));

        var top = Assert.Single(templates.Top(5));
        Assert.Equal(3, top.Count);
        Assert.Equal(At(10, 0), top.FirstSeen);
        Assert.Equal(At(10, 0), top.LastSeen);
    }

    [Fact]
    public void Add_TreatsSourceNamesCaseInsensitively()
    {
        var templates = new ErrorTemplates();
        templates.Add(Entry("Db", "Timeout after 31ms", At(10, 0)));
        templates.Add(Entry("db", "Timeout after 52ms", At(10, 5)));

        var top = Assert.Single(templates.Top(5));
        Assert.Equal(2, top.Count);
        Assert.Equal("Db", top.Source);
    }
}