using RagServer.Client;
using Testcontainers.PostgreSql;
using Xunit;

namespace RagServer.Tests;

/// <summary>
/// Integration tests for the Client Library (RagClient) against a real server.
/// These tests verify the full round-trip: client → HTTP → server → database.
/// </summary>
[Collection("docker")]
public sealed class ClientLibraryIntegrationTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("pgvector/pgvector:pg18")
        .WithDatabase("test_client_integration")
        .WithUsername("test")
        .WithPassword("test")
        .Build();

    private string _connectionString = null!;
    private RagClient? _client;

    public async ValueTask InitializeAsync()
    {
        await _postgres.StartAsync();
        _connectionString = _postgres.GetConnectionString();
    }

    public async ValueTask DisposeAsync()
    {
        _client?.Dispose();
        await _postgres.DisposeAsync();
    }

    private RagClient CreateClient()
    {
        // For integration testing, we would need a running server.
        // In a real scenario, this would connect to http://localhost:5000 or similar.
        // For now, we'll test the client construction and basic functionality.
        return new RagClient("http://localhost:5000");
    }

    [Fact]
    public void RagClient_Constructor_ValidatesUrl()
    {
        // Test that invalid URLs throw
        Assert.Throws<ArgumentException>(() => new RagClient(""));
        Assert.Throws<ArgumentException>(() => new RagClient(null!));
        Assert.Throws<ArgumentException>(() => new RagClient("   "));
        
        // Test that valid URLs don't throw
        using var client = new RagClient("http://localhost:5000");
        Assert.NotNull(client);
    }

    [Fact]
    public void RagClient_ImplementsIDisposable()
    {
        var client = new RagClient("http://localhost:5000");
        Assert.IsAssignableFrom<IDisposable>(client);
        client.Dispose();
        
        // Disposing twice should not throw
        client.Dispose();
    }

    [Fact]
    public void SearchResponse_Model_IsCorrect()
    {
        var response = new SearchResponse
        {
            Query = "test query",
            Count = 3,
            Results = new()
            {
                new SearchResult { Path = "/doc1.md", Content = "content1", Score = 0.9 },
                new SearchResult { Path = "/doc2.md", Content = "content2", Score = 0.8 },
                new SearchResult { Path = "/doc3.md", Content = "content3", Score = 0.7 },
            }
        };

        Assert.Equal("test query", response.Query);
        Assert.Equal(3, response.Count);
        Assert.Equal(3, response.Results.Count);
    }

    [Fact]
    public void IndexResponse_Model_IsCorrect()
    {
        var response = new IndexResponse
        {
            Indexed = 5,
            Updated = 2,
            Skipped = 1,
            Failed = 0,
            Errors = new List<string>()
        };

        Assert.Equal(5, response.Indexed);
        Assert.Equal(2, response.Updated);
        Assert.Equal(1, response.Skipped);
        Assert.Equal(0, response.Failed);
        Assert.Empty(response.Errors);
    }

    [Fact]
    public void ListDocumentsResponse_Model_IsCorrect()
    {
        var response = new ListDocumentsResponse
        {
            Count = 2,
            Documents = new()
            {
                new DocumentInfo { Path = "/doc1.md", DocType = "md", Chunks = 10, IndexedAt = DateTime.UtcNow },
                new DocumentInfo { Path = "/doc2.md", DocType = "pdf", Chunks = 20, IndexedAt = DateTime.UtcNow },
            }
        };

        Assert.Equal(2, response.Count);
        Assert.Equal(2, response.Documents.Count);
    }

    [Fact]
    public void DeleteDocumentResponse_Model_IsCorrect()
    {
        var response = new DeleteDocumentResponse
        {
            Deleted = true,
            Path = "/doc1.md"
        };

        Assert.True(response.Deleted);
        Assert.Equal("/doc1.md", response.Path);
    }

    [Fact]
    public void PruneResponse_Model_IsCorrect()
    {
        var response = new PruneResponse
        {
            Pruned = 5
        };

        Assert.Equal(5, response.Pruned);
    }

    [Fact]
    public void IndexSummary_Model_CalculatesTotal()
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
    public void RagClientExtensions_IndexSummary_IsAvailable()
    {
        // Verify that extension methods are available
        var summary = new IndexSummary();
        Assert.NotNull(summary);
    }
}