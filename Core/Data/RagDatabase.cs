using Microsoft.Extensions.Logging;
using Npgsql;
using Pgvector;
using Pgvector.Npgsql;
using RagServer.Configuration;

namespace RagServer.Data;

/// <summary>
/// Owns the PostgreSQL connection pool and creates the pgvector schema on demand.
/// Implements <see cref="IAsyncDisposable"/> so the DI container disposes the pool
/// gracefully on application shutdown.
/// </summary>
public sealed class RagDatabase : IAsyncDisposable
{
    private readonly NpgsqlDataSource _dataSource;
    private readonly ILogger<RagDatabase>? _logger;
    private readonly string _namespace;

    public RagDatabase(RagOptions options)
    {
        var connectionString = BuildConnectionStringWithOptions(options);
        var builder = new NpgsqlDataSourceBuilder(connectionString);
        builder.UseVector();
        _dataSource = builder.Build();
        _namespace = options.Namespace;
    }

    public RagDatabase(RagOptions options, ILogger<RagDatabase> logger)
    {
        var connectionString = BuildConnectionStringWithOptions(options);
        var builder = new NpgsqlDataSourceBuilder(connectionString);
        builder.UseVector();
        _dataSource = builder.Build();
        _logger = logger;
        _namespace = options.Namespace;
    }

    private static string BuildConnectionStringWithOptions(RagOptions options)
    {
        var builder = new Npgsql.NpgsqlConnectionStringBuilder(options.ConnectionString)
        {
            MaxPoolSize = options.PgMaxPoolSize,
            MinPoolSize = options.PgMinPoolSize,
            ConnectionIdleLifetime = options.PgConnectionIdleLifetime,
            Timeout = options.PgCommandTimeout,
        };
        return builder.ToString();
    }

    public NpgsqlDataSource DataSource => _dataSource;

    /// <summary>
    /// Returns the schema name for the current namespace.
    /// Used by services to qualify table names in queries.
    /// </summary>
    public string GetSchemaName() => _namespace == "default" ? "public" : $"ns_{_namespace}";

    /// <summary>
    /// Creates the extension, tables and indexes if they are missing and verifies
    /// that the stored vector width matches the current embedding model.
    /// </summary>
    public async Task EnsureSchemaAsync(string model, int dimensions, CancellationToken ct)
    {
        await using var connection = await _dataSource.OpenConnectionAsync(ct);

        await ExecuteAsync(connection, "CREATE EXTENSION IF NOT EXISTS vector;", ct);
        // The first connection may have loaded types before pgvector was installed.
        await connection.ReloadTypesAsync(ct);

        var schema = GetSchemaName();
        
        // Create namespace schema if needed
        if (schema != "public")
        {
            await ExecuteAsync(connection, $"CREATE SCHEMA IF NOT EXISTS {schema};", ct);
        }

        await ExecuteAsync(connection, $"""
            CREATE TABLE IF NOT EXISTS {schema}.rag_meta (
                key   text PRIMARY KEY,
                value text NOT NULL
            );
            """, ct);

        var storedModel = await ReadMetaAsync(connection, schema, "embedding_model", ct);
        var storedDimensions = await ReadMetaAsync(connection, schema, "embedding_dim", ct);

        // Detect model change (even if dimensions match)
        if (storedModel is not null && !string.Equals(storedModel, model, StringComparison.OrdinalIgnoreCase) && _logger is not null)
        {
            _logger.LogWarning(
                "Embedding model changed from '{StoredModel}' to '{NewModel}'. " +
                "Re-indexing is recommended for best search quality.",
                storedModel, model);
        }

        if (storedDimensions is not null && int.TryParse(storedDimensions, out var stored) && stored != dimensions)
        {
            throw new InvalidOperationException(
                $"The database stores {stored}-dimensional vectors (model '{storedModel}'), " +
                $"but '{model}' produces {dimensions}. Drop the chunks table and re-index, " +
                "or point RAG_EMBEDDING_MODEL at the model that was used before.");
        }

        await ExecuteAsync(connection, $"""
            CREATE TABLE IF NOT EXISTS {schema}.documents (
                id         bigserial PRIMARY KEY,
                path       text NOT NULL UNIQUE,
                file_hash  text NOT NULL,
                doc_type   text NOT NULL,
                indexed_at timestamptz NOT NULL DEFAULT now(),
                metadata   jsonb
            );

            CREATE TABLE IF NOT EXISTS {schema}.chunks (
                id        bigserial PRIMARY KEY,
                doc_id    bigint NOT NULL REFERENCES {schema}.documents(id) ON DELETE CASCADE,
                ordinal   int NOT NULL,
                heading   text,
                content   text NOT NULL,
                tsv       tsvector NOT NULL,
                embedding vector({dimensions}) NOT NULL
            );

            CREATE INDEX IF NOT EXISTS chunks_hnsw ON {schema}.chunks USING hnsw (embedding vector_cosine_ops);
            CREATE INDEX IF NOT EXISTS chunks_fts ON {schema}.chunks USING gin (tsv);
            CREATE INDEX IF NOT EXISTS chunks_doc_id ON {schema}.chunks (doc_id);
            """, ct);

        await ExecuteAsync(connection, $"""
            INSERT INTO {schema}.rag_meta (key, value) VALUES ('embedding_model', $1)
            ON CONFLICT (key) DO UPDATE SET value = EXCLUDED.value;
            """, ct, model);

        await ExecuteAsync(connection, $"""
            INSERT INTO {schema}.rag_meta (key, value) VALUES ('embedding_dim', $1)
            ON CONFLICT (key) DO UPDATE SET value = EXCLUDED.value;
            """, ct, dimensions.ToString());
    }

    private static async Task<string?> ReadMetaAsync(NpgsqlConnection connection, string schema, string key, CancellationToken ct)
    {
        await using var command = new NpgsqlCommand($"SELECT value FROM {schema}.rag_meta WHERE key = $1", connection);
        command.Parameters.AddWithValue(key);
        return await command.ExecuteScalarAsync(ct) as string;
    }

    private static async Task ExecuteAsync(NpgsqlConnection connection, string sql, CancellationToken ct, params string[] parameters)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        foreach (var parameter in parameters)
            command.Parameters.AddWithValue(parameter);
        await command.ExecuteNonQueryAsync(ct);
    }

    public static Vector ToVector(float[] values) => new(values);

    public async ValueTask DisposeAsync()
    {
        _logger?.LogDebug("Disposing NpgsqlDataSource");
        await _dataSource.DisposeAsync();
    }

    /// <summary>
    /// Returns the schema prefix for table queries. For "default" namespace returns "public.",
    /// otherwise returns "ns_{namespace}.".
    /// </summary>
    public string SchemaPrefix() => GetSchemaName() == "public" ? "" : $"{GetSchemaName()}.";
}