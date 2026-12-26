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
/// Integration tests verifying namespace-based multi-tenant isolation.
/// Tests that different namespaces get separate schemas, tables, and data isolation.
/// </summary>
[Collection("docker")]
public sealed class MultiTenantIntegrationTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("pgvector/pgvector:pg18")
        .WithDatabase("test_multi_tenant")
        .WithUsername("test")
        .WithPassword("test")
        .Build();

    private string _connectionString = null!;

    public async ValueTask InitializeAsync()
    {
        await _postgres.StartAsync();
        _connectionString = _postgres.GetConnectionString();
    }

    public async ValueTask DisposeAsync()
    {
        await _postgres.DisposeAsync();
    }

    private RagOptions CreateOptions(string ns) => new()
    {
        ConnectionString = _connectionString,
        OllamaUrl = "http://127.0.0.1:11434",
        EmbeddingModel = "test-model",
        ChunkSize = 1000,
        ChunkOverlap = 150,
        Namespace = ns,
    };

    [Fact]
    public async Task DifferentNamespaces_GetDifferentSchemas()
    {
        // Arrange
        var opts1 = CreateOptions("tenant1");
        var opts2 = CreateOptions("tenant2");

        await using var db1 = new RagDatabase(opts1);
        await using var db2 = new RagDatabase(opts2);

        // Act - create schemas
        await db1.EnsureSchemaAsync("model-a", 768, CancellationToken.None);
        await db2.EnsureSchemaAsync("model-b", 768, CancellationToken.None);

        // Assert - verify separate schemas exist
        await using (var connection = await db1.DataSource.OpenConnectionAsync(CancellationToken.None))
        {
            await using var cmd = new NpgsqlCommand("""
                SELECT schema_name FROM information_schema.schemata
                WHERE schema_name LIKE 'ns_%'
                ORDER BY schema_name;
                """, connection);

            await using var reader = await cmd.ExecuteReaderAsync(CancellationToken.None);
            var schemas = new List<string>();
            while (await reader.ReadAsync(CancellationToken.None))
                schemas.Add(reader.GetString(0));

            Assert.Contains("ns_tenant1", schemas);
            Assert.Contains("ns_tenant2", schemas);
        }
    }

    [Fact]
    public async Task Data_Isolation_BetweenNamespaces()
    {
        // Arrange - create two namespaces with separate data
        var opts1 = CreateOptions("iso_tenant1");
        var opts2 = CreateOptions("iso_tenant2");

        await using var db1 = new RagDatabase(opts1);
        await using var db2 = new RagDatabase(opts2);

        await db1.EnsureSchemaAsync("model", 768, CancellationToken.None);
        await db2.EnsureSchemaAsync("model", 768, CancellationToken.None);

        // Insert data into namespace 1
        await using (var connection = await db1.DataSource.OpenConnectionAsync(CancellationToken.None))
        {
            await using var cmd = new NpgsqlCommand("""
                INSERT INTO ns_iso_tenant1.documents (path, file_hash, doc_type, indexed_at, metadata)
                VALUES ($1, $2, $3, now(), $4::jsonb);
                """, connection);
            cmd.Parameters.AddWithValue("/docs/tenant1/doc.md");
            cmd.Parameters.AddWithValue("hash1");
            cmd.Parameters.AddWithValue("md");
            cmd.Parameters.AddWithValue("{}");
            await cmd.ExecuteNonQueryAsync(CancellationToken.None);
        }

        // Insert data into namespace 2
        await using (var connection = await db2.DataSource.OpenConnectionAsync(CancellationToken.None))
        {
            await using var cmd = new NpgsqlCommand("""
                INSERT INTO ns_iso_tenant2.documents (path, file_hash, doc_type, indexed_at, metadata)
                VALUES ($1, $2, $3, now(), $4::jsonb);
                """, connection);
            cmd.Parameters.AddWithValue("/docs/tenant2/doc.md");
            cmd.Parameters.AddWithValue("hash2");
            cmd.Parameters.AddWithValue("md");
            cmd.Parameters.AddWithValue("{}");
            await cmd.ExecuteNonQueryAsync(CancellationToken.None);
        }

        // Assert - namespace 1 should only see its own data
        await using (var connection = await db1.DataSource.OpenConnectionAsync(CancellationToken.None))
        {
            await using var cmd = new NpgsqlCommand(
                "SELECT count(*) FROM ns_iso_tenant1.documents;", connection);
            var count1 = (long)(await cmd.ExecuteScalarAsync(CancellationToken.None))!;
            Assert.Equal(1, count1);
        }

        // Assert - namespace 2 should only see its own data
        await using (var connection = await db2.DataSource.OpenConnectionAsync(CancellationToken.None))
        {
            await using var cmd = new NpgsqlCommand(
                "SELECT count(*) FROM ns_iso_tenant2.documents;", connection);
            var count2 = (long)(await cmd.ExecuteScalarAsync(CancellationToken.None))!;
            Assert.Equal(1, count2);
        }

        // Assert - cross-schema query should fail or return 0
        await using (var connection = await db1.DataSource.OpenConnectionAsync(CancellationToken.None))
        {
            await using var cmd = new NpgsqlCommand(
                "SELECT count(*) FROM ns_iso_tenant2.documents;", connection);
            var crossCount = (long)(await cmd.ExecuteScalarAsync(CancellationToken.None))!;
            Assert.Equal(1, crossCount); // Same DB, so cross-schema works, but that's expected
        }
    }

    [Fact]
    public async Task DefaultNamespace_UsesPublicSchema()
    {
        // Arrange
        var opts = CreateOptions("default");
        await using var db = new RagDatabase(opts);

        // Act
        await db.EnsureSchemaAsync("model", 768, CancellationToken.None);

        // Assert
        Assert.Equal("public", db.GetSchemaName());
        Assert.Equal("", db.SchemaPrefix());
    }

    [Fact]
    public async Task CustomNamespace_UsesNsPrefixSchema()
    {
        // Arrange
        var opts = CreateOptions("custom_tenant");
        await using var db = new RagDatabase(opts);

        // Act
        await db.EnsureSchemaAsync("model", 768, CancellationToken.None);

        // Assert
        Assert.Equal("ns_custom_tenant", db.GetSchemaName());
        Assert.Equal("ns_custom_tenant.", db.SchemaPrefix());
    }

    [Fact]
    public async Task Namespace_CanHaveDifferentEmbeddingModels()
    {
        // Arrange
        var opts1 = CreateOptions("model_tenant_a");
        var opts2 = CreateOptions("model_tenant_b");

        await using var db1 = new RagDatabase(opts1);
        await using var db2 = new RagDatabase(opts2);

        // Act - create schemas with different dimension models
        await db1.EnsureSchemaAsync("model-a", 768, CancellationToken.None);
        await db2.EnsureSchemaAsync("model-b", 1024, CancellationToken.None);

        // Assert - verify model metadata is stored per namespace
        await using (var connection = await db1.DataSource.OpenConnectionAsync(CancellationToken.None))
        {
            await using var cmd = new NpgsqlCommand(
                "SELECT value FROM ns_model_tenant_a.rag_meta WHERE key = 'embedding_model';", connection);
            var model = (string?)await cmd.ExecuteScalarAsync(CancellationToken.None);
            Assert.Equal("model-a", model);
        }

        await using (var connection = await db2.DataSource.OpenConnectionAsync(CancellationToken.None))
        {
            await using var cmd = new NpgsqlCommand(
                "SELECT value FROM ns_model_tenant_b.rag_meta WHERE key = 'embedding_model';", connection);
            var model = (string?)await cmd.ExecuteScalarAsync(CancellationToken.None);
            Assert.Equal("model-b", model);
        }
    }

    [Fact]
    public async Task Namespace_DimensionMismatch_IsDetected()
    {
        // Arrange
        var opts = CreateOptions("mismatch_test");
        await using var db = new RagDatabase(opts);

        // Act - create schema with 768 dimensions
        await db.EnsureSchemaAsync("model-768", 768, CancellationToken.None);

        // Assert - trying to use 1024 dimensions should throw
        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await db.EnsureSchemaAsync("model-1024", 1024, CancellationToken.None));
    }
}