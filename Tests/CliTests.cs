using RagServer.Tools;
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
    [InlineData("list", new[] { "list" })]
    [InlineData("delete /path/to/file.md", new[] { "delete", "/path/to/file.md" })]
    [InlineData("prune", new[] { "prune" })]
    [InlineData("health", new[] { "health" })]
    [InlineData("help", new[] { "help" })]
    [InlineData("exit", new[] { "exit" })]
    [InlineData("quit", new[] { "quit" })]
    public void ParseCommandLine_HandlesQuotedStrings(string input, string[] expected)
    {
        var result = CommandLineParser.Parse(input);
        
        Assert.Equal(expected.Length, result.Length);
        for (int i = 0; i < expected.Length; i++)
        {
            Assert.Equal(expected[i], result[i]);
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void ParseCommandLine_EmptyInput_ReturnsEmptyArray(string? input)
    {
        var result = CommandLineParser.Parse(input ?? "");
        
        Assert.Empty(result);
    }

    [Theory]
    [InlineData("search", new[] { "search" })]
    [InlineData("index", new[] { "index" })]
    [InlineData("list", new[] { "list" })]
    [InlineData("delete", new[] { "delete" })]
    [InlineData("prune", new[] { "prune" })]
    [InlineData("health", new[] { "health" })]
    [InlineData("help", new[] { "help" })]
    [InlineData("exit", new[] { "exit" })]
    [InlineData("quit", new[] { "quit" })]
    public void ParseCommandLine_KnownCommands_AreRecognized(string command, string[] expected)
    {
        var result = CommandLineParser.Parse(command);
        
        Assert.Equal(expected.Length, result.Length);
        Assert.Equal(expected[0], result[0]);
    }

    [Theory]
    [InlineData("search \"multi word query\" 10", new[] { "search", "multi word query", "10" })]
    [InlineData("index \"/path/with spaces/file.md\"", new[] { "index", "/path/with spaces/file.md" })]
    [InlineData("delete \"/path/to/file.md\"", new[] { "delete", "/path/to/file.md" })]
    public void ParseCommandLine_MixedQuotedAndUnquoted(string input, string[] expected)
    {
        var result = CommandLineParser.Parse(input);
        
        Assert.Equal(expected.Length, result.Length);
        for (int i = 0; i < expected.Length; i++)
        {
            Assert.Equal(expected[i], result[i]);
        }
    }

    [Fact]
    public void CommandLineParser_CanBeUsed()
    {
        // Verify that CommandLineParser is accessible and functional
        var result = CommandLineParser.Parse("test command");
        Assert.NotNull(result);
        Assert.Equal(2, result.Length);
    }
}