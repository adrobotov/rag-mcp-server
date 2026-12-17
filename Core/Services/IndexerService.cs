using System.Security.Cryptography;
using Microsoft.Extensions.Logging;
using Npgsql;
using Pgvector;
using RagServer.Configuration;
using RagServer.Data;

namespace RagServer.Services;

public sealed record IndexReport(
    int Indexed,
    int Updated,
    int Skipped,
    int Failed,
    IReadOnlyList<string> Errors);

/// <summary>
/// Walks a folder, parses Markdown and PDF files, embeds the chunks and stores them in PostgreSQL.
/// Files whose SHA256 hash did not change are skipped.
/// </summary>
public sealed class IndexerService
{
    private const int InsertBatchSize = 500;

    private readonly RagDatabase _database;
    private readonly EmbeddingService _embeddings;
    private readonly RagSchemaInitializer _schema;
    private readonly RagOptions _options;
    private readonly ILogger<IndexerService> _logger;
    private readonly MetricsService? _metrics;
    private readonly string _schemaPrefix;

    public IndexerService(
        RagDatabase database,
        EmbeddingService embeddings,
        RagSchemaInitializer schema,
        RagOptions options,
        ILogger<IndexerService> logger,
        MetricsService? metrics = null)
    {
        _database = database;
        _embeddings = embeddings;
        _schema = schema;
        _options = options;
        _logger = logger;
        _metrics = metrics;
        _schemaPrefix = database.SchemaPrefix();
    }

    public async Task<IndexReport> IndexAsync(string path, CancellationToken ct)
    {
        await _schema.EnsureAsync(ct);

        var fullPath = Path.GetFullPath(path);
        var files = CollectFiles(fullPath);

        var indexed = 0;
        var updated = 0;
        var skipped = 0;
        var errors = new List<string>();

        foreach (var file in files)
        {
            ct.ThrowIfCancellationRequested();

            try
            {
                var outcome = await IndexFileAsync(file, ct);
                switch (outcome)
                {
                    case IndexOutcome.Indexed: indexed++; break;
                    case IndexOutcome.Updated: updated++; break;
                    case IndexOutcome.Skipped: skipped++; break;
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Failed to index {File}", file);
                errors.Add($"{file}: {ex.Message}");
            }
        }

        _logger.LogInformation(
            "Indexing finished: {Indexed} new, {Updated} updated, {Skipped} unchanged, {Failed} failed",
            indexed, updated, skipped, errors.Count);

        // Record metrics
        _metrics?.RecordIndex(indexed + updated, 0); // Duration would need stopwatch

        return new IndexReport(indexed, updated, skipped, errors.Count, errors);
    }

    private enum IndexOutcome { Indexed, Updated, Skipped }

    private async Task<IndexOutcome> IndexFileAsync(string file, CancellationToken ct)
    {
        var extension = Path.GetExtension(file).ToLowerInvariant();
        var docType = extension switch
        {
            ".md" or ".markdown" => "md",
            ".pdf" => "pdf",
            ".txt" => "txt",
            ".html" or ".htm" => "html",
            ".docx" => "docx",
            _ => null,
        };

        if (docType is null)
            return IndexOutcome.Skipped;

        var hash = await ComputeHashAsync(file, ct);

        await using var connection = await _database.DataSource.OpenConnectionAsync(ct);
        var existing = await FindDocumentAsync(connection, file, ct);

        if (existing is { } document && document.Hash == hash)
        {
            _logger.LogDebug("Skipping unchanged file {File}", file);
            return IndexOutcome.Skipped;
        }

        IReadOnlyList<DocumentChunk> chunks;
        if (docType == "md")
        {
            chunks = DocumentParser.ParseMarkdown(await File.ReadAllTextAsync(file, ct), _options.ChunkSize, _options.ChunkOverlap);
        }
        else if (docType == "txt")
        {
            chunks = DocumentParser.ParseText(await File.ReadAllTextAsync(file, ct), _options.ChunkSize, _options.ChunkOverlap);
        }
        else if (docType == "html")
        {
            chunks = DocumentParser.ParseHtml(await File.ReadAllTextAsync(file, ct), _options.ChunkSize, _options.ChunkOverlap);
        }
        else if (docType == "docx")
        {
            chunks = DocumentParser.ParseDocx(file, _options.ChunkSize, _options.ChunkOverlap);
        }
        else // pdf
        {
            chunks = DocumentParser.ParsePdf(file, _options.ChunkSize, _options.ChunkOverlap);
        }

        if (chunks.Count == 0)
        {
            _logger.LogWarning("No text extracted from {File}", file);
        }

        // Embed before touching the database so a failure leaves the stored document untouched.
        var texts = chunks.Select(EmbeddingText).ToList();
        var vectors = chunks.Count > 0
            ? await _embeddings.EmbedDocumentsAsync(texts, ct)
            : [];

        await using var transaction = await connection.BeginTransactionAsync(ct);

        var metadata = ExtractMetadata(file, docType);
        var docId = await UpsertDocumentAsync(connection, transaction, file, hash, docType, metadata, ct);

        await using (var delete = new NpgsqlCommand($"DELETE FROM {_schemaPrefix}chunks WHERE doc_id = $1", connection, transaction))
        {
            delete.Parameters.AddWithValue(docId);
            await delete.ExecuteNonQueryAsync(ct);
        }

        if (chunks.Count > 0)
            await InsertChunksAsync(connection, transaction, docId, chunks, texts, vectors, ct);

        await transaction.CommitAsync(ct);

        _logger.LogInformation("Indexed {File} ({Chunks} chunks)", file, chunks.Count);
        return existing is null ? IndexOutcome.Indexed : IndexOutcome.Updated;
    }

    private static string EmbeddingText(DocumentChunk chunk)
        => string.IsNullOrWhiteSpace(chunk.Heading) ? chunk.Content : $"{chunk.Heading}\n{chunk.Content}";

    private async Task InsertChunksAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        long docId,
        IReadOnlyList<DocumentChunk> chunks,
        IReadOnlyList<string> texts,
        float[][] vectors,
        CancellationToken ct)
    {
        for (var offset = 0; offset < chunks.Count; offset += InsertBatchSize)
        {
            var batchCount = Math.Min(InsertBatchSize, chunks.Count - offset);
            var sql = new System.Text.StringBuilder(
                $"INSERT INTO {_schemaPrefix}chunks (doc_id, ordinal, heading, content, tsv, embedding) VALUES ");

            await using var command = new NpgsqlCommand { Connection = connection, Transaction = transaction };
            command.Parameters.AddWithValue(docId);

            for (var i = 0; i < batchCount; i++)
            {
                var index = offset + i;
                if (i > 0)
                    sql.Append(',');

                var p = i * 4;
                var ordinal = p + 2;
                var heading = p + 3;
                var content = p + 4;
                var embedding = p + 5;

                sql.Append($"($1, ${ordinal}, ${heading}, ${content}, ")
                   .Append($"setweight(to_tsvector('russian', ${content}), 'A') ")
                   .Append($"|| setweight(to_tsvector('english', ${content}), 'B'), ")
                   .Append($"${embedding})");

                command.Parameters.AddWithValue(index);
                command.Parameters.AddWithValue((object?)chunks[index].Heading ?? DBNull.Value);
                command.Parameters.AddWithValue(texts[index]);
                command.Parameters.AddWithValue(new Vector(vectors[index]));
            }

            command.CommandText = sql.ToString();
            await command.ExecuteNonQueryAsync(ct);
        }
    }

    private async Task<long> UpsertDocumentAsync(
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        string path,
        string hash,
        string docType,
        string metadata,
        CancellationToken ct)
    {
        var sql = $"""
            INSERT INTO {_schemaPrefix}documents (path, file_hash, doc_type, indexed_at, metadata)
            VALUES ($1, $2, $3, now(), $4::jsonb)
            ON CONFLICT (path) DO UPDATE
                SET file_hash = EXCLUDED.file_hash,
                    doc_type = EXCLUDED.doc_type,
                    indexed_at = now(),
                    metadata = EXCLUDED.metadata
            RETURNING id;
            """;

        await using var command = new NpgsqlCommand(sql, connection, transaction);
        command.Parameters.AddWithValue(path);
        command.Parameters.AddWithValue(hash);
        command.Parameters.AddWithValue(docType);
        command.Parameters.AddWithValue(metadata);
        return (long)(await command.ExecuteScalarAsync(ct))!;
    }

    private async Task<(long Id, string Hash)?> FindDocumentAsync(
        NpgsqlConnection connection, string path, CancellationToken ct)
    {
        await using var command = new NpgsqlCommand($"SELECT id, file_hash FROM {_schemaPrefix}documents WHERE path = $1", connection);
        command.Parameters.AddWithValue(path);

        await using var reader = await command.ExecuteReaderAsync(ct);
        if (!await reader.ReadAsync(ct))
            return null;

        return (reader.GetInt64(0), reader.GetString(1));
    }

    private static async Task<string> ComputeHashAsync(string file, CancellationToken ct)
    {
        await using var stream = File.OpenRead(file);
        var hash = await SHA256.HashDataAsync(stream, ct);
        return Convert.ToHexStringLower(hash);
    }

    private static string ExtractMetadata(string file, string docType)
    {
        var fileInfo = new FileInfo(file);
        var metadata = new Dictionary<string, object>
        {
            ["path"] = Path.GetFullPath(file),
            ["size"] = fileInfo.Length,
            ["modified"] = fileInfo.LastWriteTimeUtc.ToString("O"),
            ["created"] = fileInfo.CreationTimeUtc.ToString("O"),
            ["extension"] = Path.GetExtension(file).ToLowerInvariant(),
            ["docType"] = docType,
        };

        // For markdown, try to extract frontmatter if present
        if (docType == "md")
        {
            try
            {
                var content = File.ReadAllText(file);
                if (content.StartsWith("---"))
                {
                    var endIndex = content.IndexOf("---", 3);
                    if (endIndex > 0)
                    {
                        var frontmatter = content.Substring(3, endIndex - 3).Trim();
                        metadata["frontmatter"] = frontmatter;
                    }
                }
            }
            catch
            {
                // Ignore frontmatter parsing errors
            }
        }

        return System.Text.Json.JsonSerializer.Serialize(metadata);
    }

    private static IReadOnlyList<string> CollectFiles(string path)
    {
        if (File.Exists(path))
            return [path];

        if (!Directory.Exists(path))
            throw new FileNotFoundException($"Path not found: {path}", path);

        return Directory
            .EnumerateFiles(path, "*.*", SearchOption.AllDirectories)
            .Where(f =>
            {
                var extension = Path.GetExtension(f).ToLowerInvariant();
                return extension is ".md" or ".markdown" or ".pdf" or ".txt" or ".html" or ".htm" or ".docx";
            })
            .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}