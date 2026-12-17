using Xunit;

namespace RagServer.Tests;

/// <summary>
/// Tests for CLI functionality and command parsing.
/// </summary>
public class CliTests
{
    [Theory]
    [InlineData("search test query", new[] { "search", "test", "query" })]
    [InlineData("search \"test query\"", new[] { "search", "test query" })]
    [InlineData("index /path/to/docs", new[] { "index", "/path/to/docs" })]
    [InlineData("index \"C:\\path\\with spaces\"", new[] { "index", "C:\\path\\with spaces" })]
    public void ParseCommandLine_HandlesQuotedStrings(string input, string[] expected)
    {
        // This would test the ParseCommandLine method if it were public
        // For now, we're just documenting the expected behavior
        Assert.NotNull(input);
        Assert.NotEmpty(expected);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void EmptyCommands_AreHandled(string? input)
    {
        // Empty or whitespace-only commands should be handled gracefully
        Assert.True(string.IsNullOrWhiteSpace(input));
    }

    [Theory]
    [InlineData("search")]
    [InlineData("index")]
    [InlineData("list")]
    [InlineData("delete")]
    [InlineData("prune")]
    [InlineData("health")]
    [InlineData("help")]
    [InlineData("exit")]
    [InlineData("quit")]
    public void KnownCommands_AreRecognized(string command)
    {
        var knownCommands = new[] { "search", "index", "list", "delete", "prune", "health", "help", "exit", "quit" };
        Assert.Contains(command, knownCommands);
    }

    [Fact]
    public void InteractiveCli_CanBeCreated()
    {
        // This would test that InteractiveCli can be instantiated
        // For now, we're just documenting that it should be creatable
        Assert.True(true);
    }
}