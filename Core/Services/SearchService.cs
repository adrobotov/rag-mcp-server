using Microsoft.Extensions.Logging;
using Npgsql;
using Pgvector;
using RagServer.Data;
using System.Text.Json;

namespace RagServer.Services;

public sealed record SearchHit(string Path, string? Heading, string Content, double Score);

public sealed record DocumentInfo(string Path, string DocType, int Chunks, DateTimeOffset IndexedAt);

/// <summary>
/// Filter options for search queries.
/// </summary>
public sealed record SearchFilter
{
    /// <summary>Filter by tag (looks for tag in metadata.frontmatter or metadata.tags).</summary>
    public string? Tag { get; init; }
    
    /// <summary>Filter by date range (documents indexed in this range).</summary>
    public DateTimeOffset? DateFrom { get; init; }
    public DateTimeOffset? DateTo { get; init; }
    
    /// <summary>Filter by path prefix (documents under this path).</summary>
    public string? PathPrefix { get; init; }
}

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
    private readonly MetricsService? _metrics;
    private readonly SearchAnalytics? _analytics;
    private readonly string _schemaPrefix;

    public SearchService(
        RagDatabase database,
        EmbeddingService embeddings,
        RagSchemaInitializer schema,
        ILogger<SearchService> logger,
        MetricsService? metrics = null,
        SearchAnalytics? analytics = null)
    {
        _database = database;
        _embeddings = embeddings;
        _schema = schema;
        _logger = logger;
        _metrics = metrics;
        _analytics = analytics;
        _schemaPrefix = database.SchemaPrefix();
    }

    public async Task<IReadOnlyList<SearchHit>> SearchAsync(string query, int limit, CancellationToken ct, SearchFilter? filter = null)
    {
        await _schema.EnsureAsync(ct);

        var sw = System.Diagnostics.Stopwatch.StartNew();
        var embedding = await _embeddings.EmbedQueryAsync(query, ct);
        var candidates = Math.Max(limit * 4, 20);

        // Build filter conditions
        var filterConditions = new List<string>();
        var filterParams = new List<object>();
        var paramIndex = 6; // Start after the main query parameters (1-5)

        if (filter?.Tag is { } tag)
        {
            filterConditions.Add($"(d.metadata->'frontmatter'->>'tag' = ${paramIndex} OR d.metadata->'tags' @> '[\"{tag}\"]'::jsonb)");
            filterParams.Add(tag);
            paramIndex++;
        }

        if (filter?.DateFrom is { } dateFrom)
        {
            filterConditions.Add($"d.indexed_at >= ${paramIndex}");
            filterParams.Add(dateFrom);
            paramIndex++;
        }

        if (filter?.DateTo is { } dateTo)
        {
            filterConditions.Add($"d.indexed_at <= ${paramIndex}");
            filterParams.Add(dateTo);
            paramIndex++;
        }

        if (filter?.PathPrefix is { } pathPrefix)
        {
            filterConditions.Add($"d.path LIKE ${paramIndex}");
            filterParams.Add(pathPrefix + "%");
            paramIndex++;
        }

        var filterClause = filterConditions.Count > 0 
            ? " AND " + string.Join(" AND ", filterConditions) 
            : "";

        var sql = $"""
            WITH vec AS (
                SELECT c.id, ROW_NUMBER() OVER (ORDER BY c.embedding <=> $1) AS rank
                FROM {_schemaPrefix}chunks c
                JOIN {_schemaPrefix}documents d ON d.id = c.doc_id
                WHERE 1=1 {filterClause}
                ORDER BY c.embedding <=> $1
                LIMIT $2
            ),
            fts AS (
                SELECT c.id, ROW_NUMBER() OVER (ORDER BY ts_rank_cd(c.tsv, q) DESC) AS rank
                FROM {_schemaPrefix}chunks c
                JOIN {_schemaPrefix}documents d ON d.id = c.doc_id,
                     (SELECT websearch_to_tsquery('russian', $3) || websearch_to_tsquery('english', $3) AS q) query
                WHERE c.tsv @@ query.q {filterClause}
                ORDER BY ts_rank_cd(c.tsv, query.q) DESC
                LIMIT $2
            ),
            fused AS (
                SELECT id, SUM(1.0 / ($4 + rank)) AS score
                FROM (SELECT id, rank FROM vec UNION ALL SELECT id, rank FROM fts) ranked
                GROUP BY id
            )
            SELECT c.content, c.heading, d.path, f.score
            FROM fused f
            JOIN {_schemaPrefix}chunks c ON c.id = f.id
            JOIN {_schemaPrefix}documents d ON d.id = c.doc_id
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

        // Add filter parameters
        foreach (var param in filterParams)
            command.Parameters.AddWithValue(param);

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
        
        // Record metrics
        _metrics?.RecordSearch(query, hits.Count, sw.Elapsed.TotalSeconds);
        
        // Record analytics
        _analytics?.RecordQuery(query, hits.Count);
        
        return hits;
    }

    /// <summary>
    /// Streams search results as they become available.
    /// Useful for large result sets to reduce memory usage and improve responsiveness.
    /// </summary>
    public async IAsyncEnumerable<SearchHit> StreamSearchAsync(
        string query, 
        int limit, 
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct,
        SearchFilter? filter = null)
    {
        await _schema.EnsureAsync(ct);

        var sw = System.Diagnostics.Stopwatch.StartNew();
        var embedding = await _embeddings.EmbedQueryAsync(query, ct);
        var candidates = Math.Max(limit * 4, 20);

        // Build filter conditions
        var filterConditions = new List<string>();
        var filterParams = new List<object>();
        var paramIndex = 6;

        if (filter?.Tag is { } tag)
        {
            filterConditions.Add($"(d.metadata->'frontmatter'->>'tag' = ${paramIndex} OR d.metadata->'tags' @> '[\"{tag}\"]'::jsonb)");
            filterParams.Add(tag);
            paramIndex++;
        }

        if (filter?.DateFrom is { } dateFrom)
        {
            filterConditions.Add($"d.indexed_at >= ${paramIndex}");
            filterParams.Add(dateFrom);
            paramIndex++;
        }

        if (filter?.DateTo is { } dateTo)
        {
            filterConditions.Add($"d.indexed_at <= ${paramIndex}");
            filterParams.Add(dateTo);
            paramIndex++;
        }

        if (filter?.PathPrefix is { } pathPrefix)
        {
            filterConditions.Add($"d.path LIKE ${paramIndex}");
            filterParams.Add(pathPrefix + "%");
            paramIndex++;
        }

        var filterClause = filterConditions.Count > 0 
            ? " AND " + string.Join(" AND ", filterConditions) 
            : "";

        var sql = $"""
            WITH vec AS (
                SELECT c.id, ROW_NUMBER() OVER (ORDER BY c.embedding <=> $1) AS rank
                FROM {_schemaPrefix}chunks c
                JOIN {_schemaPrefix}documents d ON d.id = c.doc_id
                WHERE 1=1 {filterClause}
                ORDER BY c.embedding <=> $1
                LIMIT $2
            ),
            fts AS (
                SELECT c.id, ROW_NUMBER() OVER (ORDER BY ts_rank_cd(c.tsv, q) DESC) AS rank
                FROM {_schemaPrefix}chunks c
                JOIN {_schemaPrefix}documents d ON d.id = c.doc_id,
                     (SELECT websearch_to_tsquery('russian', $3) || websearch_to_tsquery('english', $3) AS q) query
                WHERE c.tsv @@ query.q {filterClause}
                ORDER BY ts_rank_cd(c.tsv, query.q) DESC
                LIMIT $2
            ),
            fused AS (
                SELECT id, SUM(1.0 / ($4 + rank)) AS score
                FROM (SELECT id, rank FROM vec UNION ALL SELECT id, rank FROM fts) ranked
                GROUP BY id
            )
            SELECT c.content, c.heading, d.path, f.score
            FROM fused f
            JOIN {_schemaPrefix}chunks c ON c.id = f.id
            JOIN {_schemaPrefix}documents d ON d.id = c.doc_id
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

        foreach (var param in filterParams)
            command.Parameters.AddWithValue(param);

        var count = 0;
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            ct.ThrowIfCancellationRequested();
            
            yield return new SearchHit(
                reader.GetString(2),
                reader.IsDBNull(1) ? null : reader.GetString(1),
                reader.GetString(0),
                reader.GetDouble(3));
            
            count++;
        }

        _logger.LogInformation("Streamed query '{Query}' returned {Count} hit(s)", query, count);
        
        // Record metrics
        _metrics?.RecordSearch(query, count, sw.Elapsed.TotalSeconds);
        
        // Record analytics
        _analytics?.RecordQuery(query, count);
    }

    public async Task<IReadOnlyList<DocumentInfo>> ListDocumentsAsync(CancellationToken ct)
    {
        var sql = $"""
            SELECT d.path, d.doc_type, count(c.id)::int, d.indexed_at
            FROM {_schemaPrefix}documents d
            LEFT JOIN {_schemaPrefix}chunks c ON c.doc_id = d.id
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
        await using var command = new NpgsqlCommand($"DELETE FROM {_schemaPrefix}documents WHERE path = $1", connection);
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
            await using var select = new NpgsqlCommand($"SELECT path FROM {_schemaPrefix}documents", connection);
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

        await using var delete = new NpgsqlCommand($"DELETE FROM {_schemaPrefix}documents WHERE path = ANY($1)", connection);
        delete.Parameters.AddWithValue(missing);
        var removed = await delete.ExecuteNonQueryAsync(ct);

        _logger.LogInformation("Pruned {Count} document(s) whose files are missing", removed);
        return removed;
    }
}
