# Contributing to RAG MCP Server

## Getting Started

### Prerequisites
- .NET 10 SDK
- Docker (for integration tests)
- PostgreSQL with pgvector extension (or use Docker Compose)
- Ollama with an embedding model (e.g. `nomic-embed-text`)

### Setup

```bash
git clone https://github.com/adrobotov/rag-mcp-server.git
cd rag-mcp-server
dotnet restore
dotnet build
```

### Running Tests

```bash
# All tests (requires Docker for integration tests)
dotnet test RagServer.slnx

# Unit tests only (no Docker required)
dotnet test RagServer.slnx --filter "FullyQualifiedName!~Integration&FullyQualifiedName!~Docker"
```

### Development Environment

```bash
# Start PostgreSQL + pgvector + Ollama
docker compose up -d

# Run the server
dotnet run

# Check health
dotnet run -- --health
```

## Code Style

- Nullable reference types are enabled — avoid `!` suppression where possible
- Use `sealed` classes by default unless inheritance is needed
- Prefer `record` types for data transfer objects
- Async all the way — no `.Result` or `.Wait()` calls
- Environment variable names: `RAG_*` prefix for app settings, standard `PG*` for PostgreSQL

## Project Structure

```
Core/               # Core library (classlib)
  Configuration/     # AppConfig, RagOptions
  Data/             # RagDatabase (NpgsqlDataSource)
  Services/          # Business logic
  Tools/             # MCP tool definitions
Tests/              # xUnit v3 test project
  Fixtures/          # Test data files
MCPserver.csproj    # Executable entry point
Program.cs           # CLI commands + host setup
```

## Pull Request Process

1. Fork the repo and create a feature branch
2. Make your changes with tests
3. Ensure all tests pass locally
4. Submit a pull request with a clear description

## License

By contributing, you agree that your contributions will be licensed under the MIT License.
