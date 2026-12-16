using Microsoft.Extensions.Logging;
using Npgsql;
using Pgvector;
using RagServer.Data;

namespace RagServer.Services;

public sealed record SearchHit(string Path, string? Heading, string Content, double Score);

public sealed record DocumentInfo(string Path, string DocType, int Chunks, DateTimeOffset IndexedAt);

/// <summary>
/// Hybrid retrieval: vector similarity and full-text search are merged with Reciprocal Rank Fusion.
/// </summary>
public sealed class SearchService
{
    private const int RrfK = 60;
    private const string UndefinedTable = "42P01";

    private readonly RagDatabase _database;
    private readonly EmbeddingService _embeddings;
    private readonly RagSchemaInitializer _schema;
    private readonly ILogger<SearchService> _logger;

    public SearchService(
        RagDatabase database,
        EmbeddingService embeddings,
        RagSchemaInitializer schema,
        ILogger<SearchService> logger)
    {
        _database = database;
        _embeddings = embeddings;
        _schema = schema;
        _logger = logger;
    }

    public async Task<IReadOnlyList<SearchHit>> SearchAsync(string query, int limit, CancellationToken ct)
    {
        await _schema.EnsureAsync(ct);

        var embedding = await _embeddings.EmbedQueryAsync(query, ct);
        var candidates = Math.Max(limit * 4, 20);

        const string sql = """
            WITH vec AS (
                SELECT id, ROW_NUMBER() OVER (ORDER BY embedding <=> $1) AS rank
                FROM chunks
                ORDER BY embedding <=> $1
                LIMIT $2
            ),
            fts AS (
                SELECT id, ROW_NUMBER() OVER (ORDER BY ts_rank_cd(tsv, q) DESC) AS rank
                FROM chunks,
                     (SELECT websearch_to_tsquery('russian', $3) || websearch_to_tsquery('english', $3) AS q) query
                WHERE tsv @@ query.q
                ORDER BY ts_rank_cd(tsv, query.q) DESC
                LIMIT $2
            ),
            fused AS (
                SELECT id, SUM(1.0 / ($4 + rank)) AS score
                FROM (SELECT id, rank FROM vec UNION ALL SELECT id, rank FROM fts) ranked
                GROUP BY id
            )
            SELECT c.content, c.heading, d.path, f.score
            FROM fused f
            JOIN chunks c ON c.id = f.id
            JOIN documents d ON d.id = c.doc_id
            ORDER BY f.score DESC
            LIMIT $5;
            """;

        await using var connection = await _database.DataSource.OpenConnectionAsync(ct);
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddWithValue(new Vector(embedding));
        command.Parameters.AddWithValue(candidates);
        command.Parameters.AddWithValue(query);
        command.Parameters.AddWithValue(RrfK);
        command.Parameters.AddWithValue(limit);

        var hits = new List<SearchHit>();
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            hits.Add(new SearchHit(
                reader.GetString(2),
                reader.IsDBNull(1) ? null : reader.GetString(1),
                reader.GetString(0),
                reader.GetDouble(3)));
        }

        _logger.LogInformation("Query '{Query}' returned {Count} hit(s)", query, hits.Count);
        return hits;
    }

    public async Task<IReadOnlyList<DocumentInfo>> ListDocumentsAsync(CancellationToken ct)
    {
        const string sql = """
            SELECT d.path, d.doc_type, count(c.id)::int, d.indexed_at
            FROM documents d
            LEFT JOIN chunks c ON c.doc_id = d.id
            GROUP BY d.id, d.path, d.doc_type, d.indexed_at
            ORDER BY d.path;
            """;

        await using var connection = await _database.DataSource.OpenConnectionAsync(ct);
        await using var command = new NpgsqlCommand(sql, connection);

        var documents = new List<DocumentInfo>();
        try
        {
            await using var reader = await command.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
            {
                documents.Add(new DocumentInfo(
                    reader.GetString(0),
                    reader.GetString(1),
                    reader.GetInt32(2),
                    reader.GetFieldValue<DateTimeOffset>(3)));
            }
        }
        catch (PostgresException ex) when (ex.SqlState == UndefinedTable)
        {
            // Schema was never created — the knowledge base is simply empty.
        }

        return documents;
    }

    public async Task<bool> DeleteDocumentAsync(string path, CancellationToken ct)
    {
        await using var connection = await _database.DataSource.OpenConnectionAsync(ct);
        await using var command = new NpgsqlCommand("DELETE FROM documents WHERE path = $1", connection);
        command.Parameters.AddWithValue(Path.GetFullPath(path));

        try
        {
            return await command.ExecuteNonQueryAsync(ct) > 0;
        }
        catch (PostgresException ex) when (ex.SqlState == UndefinedTable)
        {
            return false;
        }
    }

    /// <summary>
    /// Removes documents whose source file no longer exists on disk, e.g. after
    /// renames or deletions performed outside the server. Chunk rows follow via cascade.
    /// </summary>
    public async Task<int> PruneMissingAsync(CancellationToken ct)
    {
        await using var connection = await _database.DataSource.OpenConnectionAsync(ct);

        var paths = new List<string>();
        try
        {
            await using var select = new NpgsqlCommand("SELECT path FROM documents", connection);
            await using var reader = await select.ExecuteReaderAsync(ct);
            while (await reader.ReadAsync(ct))
                paths.Add(reader.GetString(0));
        }
        catch (PostgresException ex) when (ex.SqlState == UndefinedTable)
        {
            return 0;
        }

        var missing = paths.Where(path => !File.Exists(path)).ToArray();
        if (missing.Length == 0)
            return 0;

        await using var delete = new NpgsqlCommand("DELETE FROM documents WHERE path = ANY($1)", connection);
        delete.Parameters.AddWithValue(missing);
        var removed = await delete.ExecuteNonQueryAsync(ct);

        _logger.LogInformation("Pruned {Count} document(s) whose files are missing", removed);
        return removed;
    }
}
