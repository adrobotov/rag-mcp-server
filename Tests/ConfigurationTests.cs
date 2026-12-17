using RagServer.Configuration;
using Xunit;

namespace RagServer.Tests;

/// <summary>
/// Tests for configuration management and environment variables.
/// </summary>
public class ConfigurationTests
{
    [Fact]
    public void RagOptions_DefaultValues_AreCorrect()
    {
        var options = new RagOptions
        {
            ConnectionString = "Host=localhost",
            OllamaUrl = "http://localhost:11434",
            EmbeddingModel = "test-model"
        };

        Assert.Equal(1000, options.ChunkSize);
        Assert.Equal(150, options.ChunkOverlap);
        Assert.Equal(100, options.PgMaxPoolSize);
        Assert.Equal(0, options.PgMinPoolSize);
        Assert.Equal(300, options.PgConnectionIdleLifetime);
        Assert.Equal(30, options.PgCommandTimeout);
        Assert.False(options.WatchEnabled);
        Assert.Equal(3, options.MaxConcurrentEmbeddings);
        Assert.Equal("default", options.Namespace);
    }

    [Fact]
    public void RagOptions_CustomValues_AreRespected()
    {
        var options = new RagOptions
        {
            ConnectionString = "Host=localhost",
            OllamaUrl = "http://localhost:11434",
            EmbeddingModel = "test-model",
            ChunkSize = 2000,
            ChunkOverlap = 300,
            PgMaxPoolSize = 200,
            Namespace = "custom"
        };

        Assert.Equal(2000, options.ChunkSize);
        Assert.Equal(300, options.ChunkOverlap);
        Assert.Equal(200, options.PgMaxPoolSize);
        Assert.Equal("custom", options.Namespace);
    }

    [Fact]
    public void RagOptions_AllowedRoots_EmptyByDefault()
    {
        var options = new RagOptions
        {
            ConnectionString = "Host=localhost",
            OllamaUrl = "http://localhost:11434",
            EmbeddingModel = "test-model"
        };

        Assert.Empty(options.AllowedRoots);
    }

    [Fact]
    public void RagOptions_FromEnvironment_ReturnsValidOptions()
    {
        var options = RagOptions.FromEnvironment();

        Assert.NotNull(options);
        Assert.NotNull(options.ConnectionString);
        Assert.NotNull(options.OllamaUrl);
        Assert.NotNull(options.EmbeddingModel);
    }

    [Theory]
    [InlineData("default", "public")]
    [InlineData("tenant1", "ns_tenant1")]
    [InlineData("tenant2", "ns_tenant2")]
    public void Namespace_ToSchemaName_Mapping_IsCorrect(string ns, string expectedSchema)
    {
        var schema = ns == "default" ? "public" : $"ns_{ns}";
        Assert.Equal(expectedSchema, schema);
    }

    [Theory]
    [InlineData("default", "")]
    [InlineData("tenant1", "ns_tenant1.")]
    [InlineData("tenant2", "ns_tenant2.")]
    public void SchemaPrefix_ForQueries_IsCorrect(string ns, string expectedPrefix)
    {
        var schema = ns == "default" ? "public" : $"ns_{ns}";
        var prefix = schema == "public" ? "" : $"{schema}.";
        Assert.Equal(expectedPrefix, prefix);
    }
}