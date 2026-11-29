using LogAnalyzer.Core;
using Xunit;

namespace LogAnalyzer.Tests;

public class AnsiTextTests
{
    [Theory]
    [InlineData("\u001b[40m\u001b[32minfo\u001b[39m\u001b[22m\u001b[49m: MyApp.Svc[0]", "info: MyApp.Svc[0]")]
    [InlineData("\u001b[1mbold\u001b[0m text", "bold text")]
    public void Strip_RemovesEscapeSequences(string input, string expected)
    {
        Assert.Equal(expected, AnsiText.Strip(input));
    }

    [Fact]
    public void Strip_LeavesPlainTextUntouched()
    {
        var line = "2026-11-21 10:42:13 ERROR Api Login failed";

        Assert.Same(line, AnsiText.Strip(line));
    }
}