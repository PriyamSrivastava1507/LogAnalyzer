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
    [InlineData("Mail to ana.k+test@example.com failed", "Mail to <email> failed")]
    [InlineData("Failed for user 'ana' on \"node-7\"", "Failed for user <str> on <str>")]
    [InlineData("Handle 0x1F3A failed", "Handle <hex> failed")]
    [InlineData("Trace 4bf92f3577b34da6a3ce929d0e0e4736 started", "Trace <hex> started")]
    [InlineData("User's order isn't ready", "User's order isn't ready")]
    [InlineData("Processed 12345678901234567 rows", "Processed <n> rows")]
    [InlineData("Commit 3f2a9c1 deployed", "Commit <hex> deployed")]
    [InlineData("Revert a94a8fe5ccb19ba61c4c0873d391e987982fbbd3 now", "Revert <hex> now")]
    [InlineData("Item abcdef1 shipped", "Item <hex> shipped")]
    [InlineData("The effaced record was removed", "The effaced record was removed")]
    [InlineData("Took 1234567ms", "Took <n>ms")]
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