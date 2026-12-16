using Testcontainers.PostgreSql;
using Xunit;

namespace RagServer.Tests;

/// <summary>
/// Simple Docker connectivity test to verify Testcontainers works.
/// </summary>
public sealed class DockerConnectivityTests
{
    [Fact]
    public async Task CanStartPostgreSqlContainer()
    {
        await using var postgres = new PostgreSqlBuilder("pgvector/pgvector:pg18")
            .WithDatabase("test")
            .WithUsername("test")
            .WithPassword("test")
            .Build();

        await postgres.StartAsync(TestContext.Current.CancellationToken);

        // Verify we can get connection string
        var connectionString = postgres.GetConnectionString();
        Assert.NotNull(connectionString);
        Assert.Contains("Host=", connectionString);

        await postgres.DisposeAsync();
    }
}
