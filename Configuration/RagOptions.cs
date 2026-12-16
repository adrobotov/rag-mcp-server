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

    public static RagOptions FromEnvironment()
    {
        return new RagOptions
        {
            ConnectionString = BuildConnectionString(),
            OllamaUrl = Get("RAG_OLLAMA_URL", "http://127.0.0.1:11434"),
            EmbeddingModel = Get("RAG_EMBEDDING_MODEL", "nomic-embed-text"),
            ChunkSize = GetInt("RAG_CHUNK_SIZE", 1000),
            ChunkOverlap = GetInt("RAG_CHUNK_OVERLAP", 150),
        };
    }

    private static string BuildConnectionString()
    {
        var explicitConnection = Environment.GetEnvironmentVariable("RAG_PG_CONNECTION");
        if (!string.IsNullOrWhiteSpace(explicitConnection))
            return explicitConnection;

        var builder = new StringBuilder();
        builder.Append("Host=").Append(Get("PGHOST", "localhost")).Append(';');
        builder.Append("Port=").Append(Get("PGPORT", "5432")).Append(';');
        builder.Append("Database=").Append(Get("RAG_PG_DATABASE", "vectors")).Append(';');
        builder.Append("Username=").Append(Get("PGUSER", "postgres")).Append(';');

        var password = Environment.GetEnvironmentVariable("PGPASSWORD");
        if (!string.IsNullOrWhiteSpace(password))
            builder.Append("Password=").Append(password).Append(';');

        return builder.ToString();
    }

    private static string Get(string name, string fallback)
    {
        var value = Environment.GetEnvironmentVariable(name);
        return string.IsNullOrWhiteSpace(value) ? fallback : value;
    }

    private static int GetInt(string name, int fallback)
    {
        var value = Environment.GetEnvironmentVariable(name);
        return int.TryParse(value, out var parsed) && parsed > 0 ? parsed : fallback;
    }
}