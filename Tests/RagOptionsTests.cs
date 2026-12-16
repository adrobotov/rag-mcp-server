using RagServer.Configuration;
using Xunit;

namespace RagServer.Tests;

[Collection("environment")]
public class RagOptionsTests
{
    private static readonly string[] Variables =
    [
        "RAG_PG_CONNECTION", "RAG_PG_DATABASE", "RAG_OLLAMA_URL", "RAG_EMBEDDING_MODEL",
        "RAG_CHUNK_SIZE", "RAG_CHUNK_OVERLAP", "PGHOST", "PGPORT", "PGUSER", "PGPASSWORD", "RAG_CONFIG",
    ];

    private static void SetEnvironment(Dictionary<string, string?> values)
    {
        foreach (var name in Variables)
            Environment.SetEnvironmentVariable(name, null);

        foreach (var (name, value) in values)
            Environment.SetEnvironmentVariable(name, value);
    }

    [Fact]
    public void DefaultsMatchDocumentedValues()
    {
        SetEnvironment([]);

        var options = RagOptions.FromEnvironment();

        Assert.Equal("http://127.0.0.1:11434", options.OllamaUrl);
        Assert.Equal("nomic-embed-text", options.EmbeddingModel);
        Assert.Equal(1000, options.ChunkSize);
        Assert.Equal(150, options.ChunkOverlap);
    }

    [Fact]
    public void ConnectionStringIsBuiltFromStandardPgVariables()
    {
        SetEnvironment(new()
        {
            ["PGHOST"] = "db.local",
            ["PGPORT"] = "6543",
            ["PGUSER"] = "reader",
            ["PGPASSWORD"] = "secret",
        });

        var builder = new Npgsql.NpgsqlConnectionStringBuilder(RagOptions.FromEnvironment().ConnectionString);

        Assert.Equal("db.local", builder.Host);
        Assert.Equal(6543, builder.Port);
        Assert.Equal("reader", builder.Username);
        Assert.Equal("secret", builder.Password);
        Assert.Equal("vectors", builder.Database);
    }

    [Fact]
    public void ExplicitConnectionStringWinsOverPgVariables()
    {
        SetEnvironment(new()
        {
            ["PGHOST"] = "ignored-host",
            ["RAG_PG_CONNECTION"] = "Host=explicit-host;Database=other;Username=u",
        });

        var builder = new Npgsql.NpgsqlConnectionStringBuilder(RagOptions.FromEnvironment().ConnectionString);

        Assert.Equal("explicit-host", builder.Host);
        Assert.Equal("other", builder.Database);
    }

    [Fact]
    public void ChunkSettingsAreReadAndInvalidValuesFallBackToDefaults()
    {
        SetEnvironment(new()
        {
            ["RAG_CHUNK_SIZE"] = "800",
            ["RAG_CHUNK_OVERLAP"] = "not-a-number",
        });

        var options = RagOptions.FromEnvironment();

        Assert.Equal(800, options.ChunkSize);
        Assert.Equal(150, options.ChunkOverlap);
    }
}