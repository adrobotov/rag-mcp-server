using Microsoft.Extensions.Logging;
using Npgsql;
using Pgvector;
using RagServer.Configuration;
using RagServer.Data;
using RagServer.Services;
using Testcontainers.PostgreSql;
using Xunit;

namespace RagServer.Tests;

/// <summary>
/// Integration tests using a real PostgreSQL + pgvector container.
/// These tests verify that schema creation, vector search, and full-text search work correctly.
/// </summary>
[Collection("docker")]
public sealed class DatabaseIntegrationTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("pgvector/pgvector:pg18")
        .WithDatabase("test_vectors")
        .WithUsername("test")
        .WithPassword("test")
        .Build();

    private RagDatabase _database = null!;
    private RagOptions _options = null!;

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
    }

    public async ValueTask DisposeAsync()
    {
        await _database.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    [Fact]
    public async Task EnsureSchemaAsync_CreatesTablesAndIndexes()
    {
        // Act
        await _database.EnsureSchemaAsync("test-model", 768, CancellationToken.None);

        // Assert - verify tables exist (use separate connection for each query to avoid pooling issues)
        await using (var connection = await _database.DataSource.OpenConnectionAsync(CancellationToken.None))
        {
            await using var command = new NpgsqlCommand("""
                SELECT table_name FROM information_schema.tables
                WHERE table_schema = 'public' AND table_name IN ('documents', 'chunks', 'rag_meta')
                ORDER BY table_name;
                """, connection);

            await using var reader = await command.ExecuteReaderAsync(CancellationToken.None);
            var tables = new List<string>();
            while (await reader.ReadAsync(CancellationToken.None))
                tables.Add(reader.GetString(0));

            Assert.Contains("documents", tables);
            Assert.Contains("chunks", tables);
            Assert.Contains("rag_meta", tables);
        }

        // Verify indexes exist (separate connection)
        await using (var connection = await _database.DataSource.OpenConnectionAsync(CancellationToken.None))
        {
            await using var indexCommand = new NpgsqlCommand("""
                SELECT indexname FROM pg_indexes
                WHERE schemaname = 'public' AND tablename = 'chunks';
                """, connection);

            await using var indexReader = await indexCommand.ExecuteReaderAsync(CancellationToken.None);
            var indexes = new List<string>();
            while (await indexReader.ReadAsync(CancellationToken.None))
                indexes.Add(indexReader.GetString(0));

            Assert.Contains("chunks_hnsw", indexes);
            Assert.Contains("chunks_fts", indexes);
            Assert.Contains("chunks_doc_id", indexes);
        }
    }

    [Fact]
    public async Task EnsureSchemaAsync_StoresModelMetadata()
    {
        // Act
        await _database.EnsureSchemaAsync("my-embed-model", 1024, CancellationToken.None);

        // Assert
        await using var connection = await _database.DataSource.OpenConnectionAsync(CancellationToken.None);
        await using var command = new NpgsqlCommand("""
            SELECT key, value FROM rag_meta ORDER BY key;
            """, connection);

        await using var reader = await command.ExecuteReaderAsync(CancellationToken.None);
        var metadata = new Dictionary<string, string>();
        while (await reader.ReadAsync(CancellationToken.None))
            metadata[reader.GetString(0)] = reader.GetString(1);

        Assert.Equal("my-embed-model", metadata["embedding_model"]);
        Assert.Equal("1024", metadata["embedding_dim"]);
    }

    [Fact]
    public async Task EnsureSchemaAsync_DetectsDimensionMismatch()
    {
        // Arrange - create schema with 768 dimensions
        await _database.EnsureSchemaAsync("model-a", 768, CancellationToken.None);

        // Act & Assert - trying to use 1024 dimensions should throw
        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await _database.EnsureSchemaAsync("model-b", 1024, CancellationToken.None));
    }
}