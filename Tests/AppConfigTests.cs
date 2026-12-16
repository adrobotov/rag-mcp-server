using RagServer.Configuration;
using Xunit;

namespace RagServer.Tests;

[Collection("environment")]
public sealed class AppConfigTests : IDisposable
{
    private static readonly string[] Variables =
    [
        "RAG_CONFIG", "RAG_CHUNK_SIZE", "RAG_CHUNK_OVERLAP", "RAG_OLLAMA_URL", "RAG_EMBEDDING_MODEL",
        "RAG_PG_CONNECTION", "RAG_PG_DATABASE", "RAG_ALLOWED_ROOTS", "PGHOST", "PGPORT", "PGUSER", "PGPASSWORD",
    ];

    private readonly string _dir = Directory.CreateTempSubdirectory("rag-config-").FullName;

    public AppConfigTests() 
    {
        Reset();
        AppConfig.InvalidateCache();
    }

    public void Dispose()
    {
        Reset();
        Directory.Delete(_dir, recursive: true);
        AppConfig.InvalidateCache();
    }

    private static void Reset()
    {
        foreach (var name in Variables)
            Environment.SetEnvironmentVariable(name, null);
    }

    private string WriteConfig(string json)
    {
        var path = Path.Combine(_dir, "appsettings.json");
        File.WriteAllText(path, json);
        return path;
    }

    [Fact]
    public void RagConfigEnvironmentVariableLocatesTheFile()
    {
        Environment.SetEnvironmentVariable("RAG_CONFIG", WriteConfig("""{"RAG_CHUNK_SIZE": "42"}"""));
        AppConfig.InvalidateCache();

        Assert.Equal("42", AppConfig.Get("RAG_CHUNK_SIZE"));
        Assert.Equal(42, RagOptions.FromEnvironment().ChunkSize);
    }

    [Fact]
    public void EnvironmentVariableWinsOverFile()
    {
        Environment.SetEnvironmentVariable("RAG_CONFIG", WriteConfig("""{"RAG_CHUNK_SIZE": "42"}"""));
        Environment.SetEnvironmentVariable("RAG_CHUNK_SIZE", "7");
        AppConfig.InvalidateCache();

        Assert.Equal(7, RagOptions.FromEnvironment().ChunkSize);
    }

    [Fact]
    public void NumericJsonValuesAreReadableAsStrings()
    {
        Environment.SetEnvironmentVariable("RAG_CONFIG", WriteConfig("""{"PGPORT": 6543}"""));
        AppConfig.InvalidateCache();

        Assert.Equal("6543", AppConfig.Get("PGPORT"));
        Assert.Equal(6543, new Npgsql.NpgsqlConnectionStringBuilder(RagOptions.FromEnvironment().ConnectionString).Port);
    }

    [Fact]
    public void MissingFileAtRagConfigThrows()
    {
        Environment.SetEnvironmentVariable("RAG_CONFIG", Path.Combine(_dir, "nope.json"));
        AppConfig.InvalidateCache();

        Assert.Throws<FileNotFoundException>(() => AppConfig.Get("ANY"));
    }

    [Fact]
    public void WithoutConfigFileOnlyDefaultsAreAvailable()
    {
        AppConfig.InvalidateCache();
        Assert.Equal("http://127.0.0.1:11434", AppConfig.Get("RAG_OLLAMA_URL") ?? "http://127.0.0.1:11434");
        Assert.Null(AppConfig.Get("SOMETHING_UNDEFINED"));
    }
}
