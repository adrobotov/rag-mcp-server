using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;
using RagServer.Configuration;
using RagServer.Data;
using RagServer.Services;
using Testcontainers.PostgreSql;
using Xunit;

namespace RagServer.Tests;

/// <summary>
/// Integration tests for SearchService error handling.
/// Tests various error scenarios: invalid filters, timeouts, connection errors.
/// </summary>
[Collection("docker")]
public sealed class SearchServiceErrorHandlingTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("pgvector/pgvector:pg18")
        .WithDatabase("test_error_handling")
        .WithUsername("test")
        .WithPassword("test")
        .Build();

    private string _connectionString = null!;
    private RagOptions _options = null!;

    public async ValueTask InitializeAsync()
    {
        await _postgres.StartAsync();
        _connectionString = _postgres.GetConnectionString();
        _options = new RagOptions
        {
            ConnectionString = _connectionString,
            OllamaUrl = "http://127.0.0.1:11434",
            EmbeddingModel = "nomic-embed-text",
            ChunkSize = 1000,
            ChunkOverlap = 150,
        };
    }

    public async ValueTask DisposeAsync()
    {
        await _postgres.DisposeAsync();
    }

    private (SearchService search, RagDatabase db, EmbeddingService embeddings) CreateServices()
    {
        var db = new RagDatabase(_options);
        var embeddings = new EmbeddingService(_options, NullLogger<EmbeddingService>.Instance);
        var schema = new RagSchemaInitializer(db, embeddings, NullLogger<RagSchemaInitializer>.Instance);
        var search = new SearchService(db, embeddings, schema, NullLogger<SearchService>.Instance);
        return (search, db, embeddings);
    }

    [Fact]
    public async Task SearchAsync_WithEmptyDatabase_ReturnsEmptyList()
    {
        var (search, db, embeddings) = CreateServices();
        
        try
        {
            await db.EnsureSchemaAsync("test-model", 768, CancellationToken.None);
            
            var hits = await search.SearchAsync("test query", 10, CancellationToken.None);
            
            Assert.Empty(hits);
        }
        finally
        {
            await db.DisposeAsync();
            embeddings.Dispose();
        }
    }

    [Fact]
    public async Task SearchAsync_WithInvalidConnectionString_ThrowsException()
    {
        var invalidOptions = new RagOptions
        {
            ConnectionString = "Host=invalid-host;Port=5432;Database=test;Username=test;Password=test",
            OllamaUrl = "http://127.0.0.1:11434",
            EmbeddingModel = "test-model",
        };

        var db = new RagDatabase(invalidOptions);
        var embeddings = new EmbeddingService(invalidOptions, NullLogger<EmbeddingService>.Instance);
        var schema = new RagSchemaInitializer(db, embeddings, NullLogger<RagSchemaInitializer>.Instance);
        var search = new SearchService(db, embeddings, schema, NullLogger<SearchService>.Instance);

        try
        {
            // Should throw or handle gracefully
            await Assert.ThrowsAnyAsync<Exception>(async () =>
                await search.SearchAsync("test", 10, CancellationToken.None));
        }
        finally
        {
            await db.DisposeAsync();
            embeddings.Dispose();
        }
    }

    [Fact]
    public async Task SearchAsync_WithCancelledToken_ThrowsOperationCanceledException()
    {
        var (search, db, embeddings) = CreateServices();
        
        try
        {
            await db.EnsureSchemaAsync("test-model", 768, CancellationToken.None);
            
            using var cts = new CancellationTokenSource();
            cts.Cancel();
            
            await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
                await search.SearchAsync("test", 10, cts.Token));
        }
        finally
        {
            await db.DisposeAsync();
            embeddings.Dispose();
        }
    }

    [Fact]
    public async Task ListDocumentsAsync_WithEmptyDatabase_ReturnsEmptyList()
    {
        var (search, db, embeddings) = CreateServices();
        
        try
        {
            await db.EnsureSchemaAsync("test-model", 768, CancellationToken.None);
            
            var documents = await search.ListDocumentsAsync(CancellationToken.None);
            
            Assert.Empty(documents);
        }
        finally
        {
            await db.DisposeAsync();
            embeddings.Dispose();
        }
    }

    [Fact]
    public async Task DeleteDocumentAsync_WithNonExistentDocument_ReturnsFalse()
    {
        var (search, db, embeddings) = CreateServices();
        
        try
        {
            await db.EnsureSchemaAsync("test-model", 768, CancellationToken.None);
            
            var deleted = await search.DeleteDocumentAsync("/nonexistent/file.md", CancellationToken.None);
            
            Assert.False(deleted);
        }
        finally
        {
            await db.DisposeAsync();
            embeddings.Dispose();
        }
    }

    [Fact]
    public async Task PruneMissingAsync_WithEmptyDatabase_ReturnsZero()
    {
        var (search, db, embeddings) = CreateServices();
        
        try
        {
            await db.EnsureSchemaAsync("test-model", 768, CancellationToken.None);
            
            var pruned = await search.PruneMissingAsync(CancellationToken.None);
            
            Assert.Equal(0, pruned);
        }
        finally
        {
            await db.DisposeAsync();
            embeddings.Dispose();
        }
    }

    [Fact]
    public async Task SearchAsync_WithFilter_TagFilter_Works()
    {
        var (search, db, embeddings) = CreateServices();
        
        try
        {
            await db.EnsureSchemaAsync("test-model", 768, CancellationToken.None);
            
            // Should not throw even with filter on empty database
            var filter = new SearchFilter { Tag = "test-tag" };
            var hits = await search.SearchAsync("test", 10, CancellationToken.None, filter);
            
            Assert.Empty(hits);
        }
        finally
        {
            await db.DisposeAsync();
            embeddings.Dispose();
        }
    }

    [Fact]
    public async Task SearchAsync_WithFilter_DateRangeFilter_Works()
    {
        var (search, db, embeddings) = CreateServices();
        
        try
        {
            await db.EnsureSchemaAsync("test-model", 768, CancellationToken.None);
            
            var filter = new SearchFilter 
            { 
                DateFrom = DateTimeOffset.UtcNow.AddDays(-7),
                DateTo = DateTimeOffset.UtcNow 
            };
            var hits = await search.SearchAsync("test", 10, CancellationToken.None, filter);
            
            Assert.Empty(hits);
        }
        finally
        {
            await db.DisposeAsync();
            embeddings.Dispose();
        }
    }

    [Fact]
    public async Task SearchAsync_WithFilter_PathPrefixFilter_Works()
    {
        var (search, db, embeddings) = CreateServices();
        
        try
        {
            await db.EnsureSchemaAsync("test-model", 768, CancellationToken.None);
            
            var filter = new SearchFilter { PathPrefix = "/docs/" };
            var hits = await search.SearchAsync("test", 10, CancellationToken.None, filter);
            
            Assert.Empty(hits);
        }
        finally
        {
            await db.DisposeAsync();
            embeddings.Dispose();
        }
    }
}