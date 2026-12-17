# RAG MCP Server - Tests

Comprehensive test suite for the RAG MCP Server project.

## Overview

The test project contains unit tests, integration tests, and end-to-end tests for all components of the RAG MCP Server.

## Test Categories

### Unit Tests

Fast, isolated tests that don't require external dependencies:

- **DocumentParserTests** - Document parsing for all formats
- **TextChunkerTests** - Text chunking strategies
- **RagOptionsTests** - Configuration parsing
- **AppConfigTests** - Configuration management
- **AllowedRootsTests** - Path validation
- **EmbeddingRetryTests** - Retry logic
- **MultiTenantTests** - Namespace isolation
- **McpStdioE2ETests** - MCP protocol (requires built executable)

### Integration Tests

Tests that require external services (PostgreSQL, Ollama):

- **DatabaseIntegrationTests** - Database operations
- **SearchIntegrationTests** - Search functionality
- **DockerConnectivityTests** - Docker/Testcontainers

## Running Tests

### All Tests

```bash
dotnet test Tests/RagServer.Tests.csproj
```

### Unit Tests Only (No Docker Required)

```bash
dotnet test Tests/RagServer.Tests.csproj --filter "FullyQualifiedName!~Integration&FullyQualifiedName!~Docker"
```

### Integration Tests Only

```bash
dotnet test Tests/RagServer.Tests.csproj --filter "FullyQualifiedName~Integration"
```

### Specific Test Class

```bash
dotnet test Tests/RagServer.Tests.csproj --filter "FullyQualifiedName~DocumentParserTests"
```

### With Detailed Output

```bash
dotnet test Tests/RagServer.Tests.csproj --logger "console;verbosity=detailed"
```

## Test Framework

The project uses:

- **xUnit v3** - Test framework
- **Testcontainers** - Docker container management for integration tests
- **Microsoft Testing Platform** - Modern .NET testing

## Writing Tests

### Unit Test Example

```csharp
using Xunit;

namespace RagServer.Tests;

public class MyTests
{
    [Fact]
    public void MyTest_ShouldDoSomething()
    {
        // Arrange
        var input = "test";
        
        // Act
        var result = MyFunction(input);
        
        // Assert
        Assert.Equal("expected", result);
    }
    
    [Theory]
    [InlineData("input1", "expected1")]
    [InlineData("input2", "expected2")]
    public void MyTest_WithMultipleInputs(string input, string expected)
    {
        var result = MyFunction(input);
        Assert.Equal(expected, result);
    }
}
```

### Integration Test Example

```csharp
using Testcontainers.PostgreSql;
using Xunit;

namespace RagServer.Tests;

public sealed class MyIntegrationTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("pgvector/pgvector:pg18")
        .Build();
    
    public async ValueTask InitializeAsync()
    {
        await _postgres.StartAsync();
    }
    
    public async ValueTask DisposeAsync()
    {
        await _postgres.DisposeAsync();
    }
    
    [Fact]
    public async Task MyTest_WithDatabase()
    {
        var connectionString = _postgres.GetConnectionString();
        // Test with real database
    }
}
```

## Test Data

Test fixtures are located in `Tests/Fixtures/`:

- `architecture.pdf` - Sample PDF for testing
- `sample.docx` - Sample Word document
- Various markdown and text files

## Continuous Integration

Tests run automatically on GitHub Actions for:

- Windows Latest
- Ubuntu Latest

See `.github/workflows/ci.yml` for configuration.

## Coverage

To measure code coverage:

```bash
dotnet test Tests/RagServer.Tests.csproj /p:CollectCoverage=true /p:CoverletOutputFormat=opencover
```

## Best Practices

1. **Isolation**: Each test should be independent
2. **Speed**: Keep unit tests fast (< 1s each)
3. **Clarity**: Test names should describe what is tested
4. **Assertions**: One logical assertion per test when possible
5. **Cleanup**: Clean up resources in DisposeAsync

## Troubleshooting

### Tests Fail Locally but Pass in CI

- Check .NET version matches (10.0)
- Verify environment variables
- Check file paths (use relative paths)

### Docker Tests Fail

- Ensure Docker is running
- Check available memory (tests use containers)
- Verify network connectivity

### Slow Tests

- Use `--filter` to run specific tests
- Run unit tests separately from integration tests
- Consider parallel test execution

## See Also

- [Main README](../../README.md) - Project overview
- [Core Library](../Core/README.md) - Core components
- [Web API](../Web/README.md) - REST API
- [Client Library](../Client/README.md) - .NET SDK