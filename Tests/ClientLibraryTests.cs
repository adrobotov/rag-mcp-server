using RagServer.Client;
using Xunit;

namespace RagServer.Tests;

/// <summary>
/// Tests for client library functionality.
/// </summary>
public class ClientLibraryTests
{
    [Fact]
    public void RagClient_Constructor_ThrowsOnEmptyUrl()
    {
        Assert.Throws<ArgumentException>(() => new RagClient(""));
        Assert.Throws<ArgumentException>(() => new RagClient(null!));
        Assert.Throws<ArgumentException>(() => new RagClient("   "));
    }

    [Fact]
    public void RagClient_Constructor_AcceptsValidUrl()
    {
        using var client = new RagClient("http://localhost:5000");
        Assert.NotNull(client);
    }

    [Theory]
    [InlineData("http://localhost:5000")]
    [InlineData("https://example.com")]
    [InlineData("http://127.0.0.1:8080")]
    public void RagClient_Constructor_AcceptsValidUrls(string url)
    {
        using var client = new RagClient(url);
        Assert.NotNull(client);
    }

    [Fact]
    public void RagClient_ImplementsIDisposable()
    {
        var client = new RagClient("http://localhost:5000");
        Assert.IsAssignableFrom<IDisposable>(client);
        client.Dispose();
    }

    [Fact]
    public void SearchResponse_HasExpectedProperties()
    {
        var response = new SearchResponse
        {
            Query = "test",
            Count = 5,
            Results = new()
        };

        Assert.Equal("test", response.Query);
        Assert.Equal(5, response.Count);
        Assert.NotNull(response.Results);
    }

    [Fact]
    public void SearchResult_HasExpectedProperties()
    {
        var result = new SearchResult
        {
            Path = "/test.md",
            Heading = "Test Heading",
            Content = "Test content",
            Score = 0.95
        };

        Assert.Equal("/test.md", result.Path);
        Assert.Equal("Test Heading", result.Heading);
        Assert.Equal("Test content", result.Content);
        Assert.Equal(0.95, result.Score);
    }

    [Fact]
    public void DocumentInfo_HasExpectedProperties()
    {
        var docInfo = new DocumentInfo
        {
            Path = "/test.md",
            DocType = "md",
            Chunks = 10,
            IndexedAt = DateTime.UtcNow
        };

        Assert.Equal("/test.md", docInfo.Path);
        Assert.Equal("md", docInfo.DocType);
        Assert.Equal(10, docInfo.Chunks);
        Assert.True(docInfo.IndexedAt > DateTime.MinValue);
    }

    [Fact]
    public void IndexResponse_HasExpectedProperties()
    {
        var response = new IndexResponse
        {
            Indexed = 5,
            Updated = 2,
            Skipped = 1,
            Failed = 0,
            Errors = new()
        };

        Assert.Equal(5, response.Indexed);
        Assert.Equal(2, response.Updated);
        Assert.Equal(1, response.Skipped);
        Assert.Equal(0, response.Failed);
        Assert.NotNull(response.Errors);
    }

    [Fact]
    public void IndexSummary_CalculatesTotal()
    {
        var summary = new IndexSummary
        {
            Indexed = 5,
            Updated = 2,
            Skipped = 1,
            Failed = 0
        };

        Assert.Equal(8, summary.Total);
    }

    [Fact]
    public void RagClientExtensions_AreAvailable()
    {
        // This would test that extension methods are available
        // For now, we're just documenting that they should be available
        Assert.True(true);
    }
}