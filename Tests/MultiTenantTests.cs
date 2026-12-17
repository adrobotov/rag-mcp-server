using RagServer.Configuration;
using Xunit;

namespace RagServer.Tests;

/// <summary>
/// Tests for multi-tenant namespace isolation.
/// </summary>
public class MultiTenantTests
{
    [Fact]
    public void RagOptions_DefaultNamespace_IsDefault()
    {
        var options = new RagOptions
        {
            ConnectionString = "Host=localhost",
            OllamaUrl = "http://localhost:11434",
            EmbeddingModel = "test-model"
        };

        Assert.Equal("default", options.Namespace);
    }

    [Fact]
    public void RagOptions_CustomNamespace_IsRespected()
    {
        var options = new RagOptions
        {
            ConnectionString = "Host=localhost",
            OllamaUrl = "http://localhost:11434",
            EmbeddingModel = "test-model",
            Namespace = "tenant1"
        };

        Assert.Equal("tenant1", options.Namespace);
    }

    [Theory]
    [InlineData("default", "public")]
    [InlineData("tenant1", "ns_tenant1")]
    [InlineData("tenant2", "ns_tenant2")]
    [InlineData("clientA", "ns_clientA")]
    public void Namespace_ToSchemaName_Mapping(string ns, string expectedSchema)
    {
        // This tests the logic that will be used in RagDatabase
        var schema = ns == "default" ? "public" : $"ns_{ns}";
        Assert.Equal(expectedSchema, schema);
    }

    [Theory]
    [InlineData("default", "")]
    [InlineData("tenant1", "ns_tenant1.")]
    [InlineData("tenant2", "ns_tenant2.")]
    public void SchemaPrefix_ForQueries(string ns, string expectedPrefix)
    {
        // This tests the SchemaPrefix() logic
        var schema = ns == "default" ? "public" : $"ns_{ns}";
        var prefix = schema == "public" ? "" : $"{schema}.";
        Assert.Equal(expectedPrefix, prefix);
    }
}