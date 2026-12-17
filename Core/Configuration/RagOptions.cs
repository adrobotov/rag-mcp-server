using System.Text;

namespace RagServer.Configuration;

/// <summary>
/// Server settings. Every value can be overridden with an environment variable.
/// PostgreSQL credentials fall back to the standard PG* variables.
/// </summary>
public sealed class RagOptions
{
    public required string ConnectionString { get; init; }
    public required string OllamaUrl { get; init; }
    public required string EmbeddingModel { get; init; }
    public int ChunkSize { get; init; } = 1000;
    public int ChunkOverlap { get; init; } = 150;

    /// <summary>
    /// Directories that MCP clients are allowed to index or delete. Empty means no restriction.
    /// </summary>
    public IReadOnlyList<string> AllowedRoots { get; init; } = [];

    /// <summary>
    /// Maximum number of connections in the PostgreSQL connection pool.
    /// </summary>
    public int PgMaxPoolSize { get; init; } = 100;

    /// <summary>
    /// Minimum number of connections to keep open in the pool.
    /// </summary>
    public int PgMinPoolSize { get; init; } = 0;

    /// <summary>
    /// Time to live for idle connections in the pool (in seconds).
    /// </summary>
    public int PgConnectionIdleLifetime { get; init; } = 300;

    /// <summary>
    /// Timeout for database commands (in seconds).
    /// </summary>
    public int PgCommandTimeout { get; init; } = 30;

    /// <summary>
    /// Whether to enable filesystem watching for auto-reindexing.
    /// </summary>
    public bool WatchEnabled { get; init; } = false;

    /// <summary>
    /// Maximum concurrent requests to Ollama for embeddings.
    /// </summary>
    public int MaxConcurrentEmbeddings { get; init; } = 3;

    /// <summary>
    /// Namespace for multi-tenant isolation. Each namespace gets its own set of tables.
    /// Default is "default" for backward compatibility.
    /// </summary>
    public string Namespace { get; init; } = "default";

    public static RagOptions FromEnvironment()
    {
        return new RagOptions
        {
            ConnectionString = BuildConnectionString(),
            OllamaUrl = AppConfig.Get("RAG_OLLAMA_URL") ?? "http://127.0.0.1:11434",
            EmbeddingModel = AppConfig.Get("RAG_EMBEDDING_MODEL") ?? "nomic-embed-text",
            ChunkSize = AppConfig.GetInt("RAG_CHUNK_SIZE", 1000),
            ChunkOverlap = AppConfig.GetInt("RAG_CHUNK_OVERLAP", 150),
            AllowedRoots = ParseAllowedRoots(),
            PgMaxPoolSize = AppConfig.GetInt("RAG_PG_MAX_POOL_SIZE", 100),
            PgMinPoolSize = AppConfig.GetInt("RAG_PG_MIN_POOL_SIZE", 0),
            PgConnectionIdleLifetime = AppConfig.GetInt("RAG_PG_CONNECTION_IDLE_LIFETIME", 300),
            PgCommandTimeout = AppConfig.GetInt("RAG_PG_COMMAND_TIMEOUT", 30),
            WatchEnabled = string.Equals(AppConfig.Get("RAG_WATCH_ENABLED"), "true", StringComparison.OrdinalIgnoreCase),
            MaxConcurrentEmbeddings = AppConfig.GetInt("RAG_MAX_CONCURRENT_EMBEDDINGS", 3),
            Namespace = AppConfig.Get("RAG_NAMESPACE") ?? "default",
        };
    }

    private static string BuildConnectionString()
    {
        var explicitConnection = AppConfig.Get("RAG_PG_CONNECTION");
        if (!string.IsNullOrWhiteSpace(explicitConnection))
            return explicitConnection;

        var builder = new StringBuilder();
        builder.Append("Host=").Append(AppConfig.Get("PGHOST") ?? "localhost").Append(';');
        builder.Append("Port=").Append(AppConfig.Get("PGPORT") ?? "5432").Append(';');
        builder.Append("Database=").Append(AppConfig.Get("RAG_PG_DATABASE") ?? "vectors").Append(';');
        builder.Append("Username=").Append(AppConfig.Get("PGUSER") ?? "postgres").Append(';');

        var password = AppConfig.Get("PGPASSWORD");
        if (!string.IsNullOrWhiteSpace(password))
            builder.Append("Password=").Append(password).Append(';');

        return builder.ToString();
    }

    private static IReadOnlyList<string> ParseAllowedRoots()
    {
        var raw = AppConfig.Get("RAG_ALLOWED_ROOTS");
        if (string.IsNullOrWhiteSpace(raw))
            return [];

        var roots = raw
            .Split(';', ',', '\n', '\r')
            .Select(r => r.Trim())
            .Where(r => r.Length > 0)
            .Select(r => Path.TrimEndingDirectorySeparator(Path.GetFullPath(r)))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return roots;
    }

}
