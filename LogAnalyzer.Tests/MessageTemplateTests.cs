using LogAnalyzer.Core;
using Xunit;

namespace LogAnalyzer.Tests;

public class MessageTemplateTests
{
    [Theory]
    [InlineData("Connection timeout after 24155ms to replica db-3", "Connection timeout after <n>ms to replica db-<n>")]
    [InlineData("Request 3f2504e0-4f89-11d3-9a0c-0305e82c3301 failed with status 503", "Request <guid> failed with status <n>")]
    [InlineData("User 42 logged in from 203.0.113.5", "User <n> logged in from <ip>")]
    [InlineData("Eviction rate high: 69%", "Eviction rate high: <n>%")]
    [InlineData("GET /api/orders/12345 took 3.5s", "GET /api/orders/<n> took <n>s")]
    [InlineData("Plain message", "Plain message")]
    public void Normalize_ReplacesVariableParts(string message, string expected)
    {
        Assert.Equal(expected, MessageTemplate.Normalize(message));
    }

    [Fact]
    public void Normalize_UsesOnlyTheFirstLine()
    {
        Assert.Equal("Unhandled exception", MessageTemplate.Normalize("Unhandled exception\nSystem.Exception: id 42"));
    }
}