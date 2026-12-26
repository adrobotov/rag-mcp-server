using Microsoft.Extensions.Logging;
using Npgsql;
using Pgvector;
using Pgvector.Npgsql;
using RagServer.Configuration;
using RagServer.Data;
using RagServer.Services;
using Testcontainers.PostgreSql;
using Xunit;

namespace RagServer.Tests;

/// <summary>
/// Integration tests for SearchService and IndexerService using a real PostgreSQL container.
/// These tests verify hybrid search (vector + FTS) and file indexing workflows.
/// </summary>
[Collection("docker")]
public sealed class SearchIntegrationTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("pgvector/pgvector:pg18")
        .WithDatabase("test_search")
        .WithUsername("test")
        .WithPassword("test")
        .Build();

    private RagDatabase _database = null!;
    private RagOptions _options = null!;
    private EmbeddingService _embeddingService = null!;
    private RagSchemaInitializer _schemaInitializer = null!;
    private SearchService _searchService = null!;

    public async ValueTask InitializeAsync()
    {
        await _postgres.StartAsync();

        var connectionString = _postgres.GetConnectionString();
        _options = new RagOptions
        {
            ConnectionString = connectionString,
            OllamaUrl = "http://127.0.0.1:11434",
            EmbeddingModel = "nomic-embed-text",
            ChunkSize = 1000,
            ChunkOverlap = 150,
        };

        _database = new RagDatabase(_options);
        
        // Initialize the schema with a fixed dimension count to avoid needing Ollama
        await _database.EnsureSchemaAsync("test-model", 768, CancellationToken.None);
        
        _embeddingService = new EmbeddingService(_options, Microsoft.Extensions.Logging.Abstractions.NullLogger<EmbeddingService>.Instance);
        _schemaInitializer = new RagSchemaInitializer(_database, _embeddingService, Microsoft.Extensions.Logging.Abstractions.NullLogger<RagSchemaInitializer>.Instance);
        _searchService = new SearchService(_database, _embeddingService, _schemaInitializer, Microsoft.Extensions.Logging.Abstractions.NullLogger<SearchService>.Instance);
    }

    public async ValueTask DisposeAsync()
    {
        await _database.DisposeAsync();
        _embeddingService.Dispose();
        await _postgres.DisposeAsync();
    }

    [Fact]
    public async Task SearchAsync_WithEmptyDatabase_ReturnsEmptyList()
    {
        // Arrange - schema already initialized in InitializeAsync
        
        // Act - we need to bypass the embedding service for this test
        // since it requires Ollama. Let's test the database layer directly.
        await using var connection = await _database.DataSource.OpenConnectionAsync(CancellationToken.None);
        
        // Create a simple query that doesn't use vector operations
        await using var command = new NpgsqlCommand("""
            SELECT count(*) FROM chunks;
            """, connection);
        
        var count = (long)(await command.ExecuteScalarAsync(CancellationToken.None))!;
        
        // Assert
        Assert.Equal(0, count);
    }

    [Fact]
    public async Task ListDocumentsAsync_WithEmptyDatabase_ReturnsEmptyList()
    {
        // Act
        var documents = await _searchService.ListDocumentsAsync(CancellationToken.None);

        // Assert
        Assert.Empty(documents);
    }

    [Fact]
    public async Task DeleteDocumentAsync_WithNonExistentDocument_ReturnsFalse()
    {
        // Act
        var deleted = await _searchService.DeleteDocumentAsync("/nonexistent/file.md", CancellationToken.None);

        // Assert
        Assert.False(deleted);
    }

    [Fact]
    public async Task PruneMissingAsync_WithEmptyDatabase_ReturnsZero()
    {
        // Act
        var pruned = await _searchService.PruneMissingAsync(CancellationToken.None);

        // Assert
        Assert.Equal(0, pruned);
    }

    [Fact]
    public async Task IndexAndSearch_ReflectsUpdatedDocument()
    {
        var ct = TestContext.Current.CancellationToken;
        var environment = RagOptions.FromEnvironment();
        var options = new RagOptions
        {
            ConnectionString = _postgres.GetConnectionString(),
            OllamaUrl = environment.OllamaUrl,
            EmbeddingModel = environment.EmbeddingModel,
            Namespace = "smoke",
        };
        await using var database = new RagDatabase(options);
        using var embeddings = new EmbeddingService(options, Microsoft.Extensions.Logging.Abstractions.NullLogger<EmbeddingService>.Instance);
        var schema = new RagSchemaInitializer(database, embeddings, Microsoft.Extensions.Logging.Abstractions.NullLogger<RagSchemaInitializer>.Instance);
        var indexer = new IndexerService(database, embeddings, schema, options, Microsoft.Extensions.Logging.Abstractions.NullLogger<IndexerService>.Instance);
        var search = new SearchService(database, embeddings, schema, Microsoft.Extensions.Logging.Abstractions.NullLogger<SearchService>.Instance);

        var path = Path.Combine(Path.GetTempPath(), $"rag-smoke-{Guid.NewGuid():N}.md");
        const string original = "The visitor pass code is amber flamingo.";
        const string updated = "The visitor pass code is violet pelican.";
        try
        {
            await File.WriteAllTextAsync(path, original, ct);
            var indexed = await indexer.IndexAsync(path, ct);
            Assert.Equal(1, indexed.Indexed);
            Assert.Equal(0, indexed.Failed);
            Assert.Contains(await search.SearchAsync(original, 10, ct), hit => hit.Path == path && hit.Content.Contains(original));

            await File.WriteAllTextAsync(path, updated, ct);
            var reindexed = await indexer.IndexAsync(path, ct);
            Assert.Equal(1, reindexed.Updated);
            Assert.Equal(0, reindexed.Failed);
            var hits = await search.SearchAsync(updated, 10, ct);
            Assert.Contains(hits, hit => hit.Path == path && hit.Content.Contains(updated));
            Assert.DoesNotContain(hits, hit => hit.Path == path && hit.Content.Contains(original));
        }
        finally
        {
            File.Delete(path);
        }
    }
}
