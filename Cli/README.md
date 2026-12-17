# RAG MCP Server - CLI

Command-line interface for interacting with the RAG MCP Server.

## Overview

The CLI provides both interactive and command-line modes for searching, indexing, and managing the knowledge base.

## Installation

```bash
dotnet build Cli/RagServer.Cli.csproj -c Release
```

## Usage

### Interactive Mode

Run without arguments to start interactive mode:

```bash
dotnet run --project Cli/RagServer.Cli.csproj
```

Interactive commands:
- `search <query> [limit]` - Search the knowledge base
- `index <path>` - Index a file or directory
- `list` - List indexed documents
- `delete <path>` - Delete a document
- `prune` - Remove missing documents
- `health` - Check service health
- `help` - Show help
- `exit` or `quit` - Exit

Example session:
```
rag> search "machine learning" 5
Searching for: machine learning

Found 5 result(s):

[1] Score: 0.8542
    File: /docs/ml-guide.md
    Heading: Introduction to ML
    Content: Machine learning is a subset of artificial intelligence...

rag> index /path/to/documents
Indexing: /path/to/documents
✓ Indexed: 42 new, 5 updated, 10 skipped

rag> list
Indexed documents (57):
  /docs/ml-guide.md
    Type: md, Chunks: 15, Indexed: 2024-12-17 10:30:00
  ...
```

### Command-Line Mode

#### Search

```bash
dotnet run --project Cli/RagServer.Cli.csproj -- --search "your query" 10
```

#### Index

```bash
dotnet run --project Cli/RagServer.Cli.csproj -- --index /path/to/docs
```

#### List Documents

```bash
dotnet run --project Cli/RagServer.Cli.csproj -- --list
```

#### Delete Document

```bash
dotnet run --project Cli/RagServer.Cli.csproj -- --delete /path/to/file.md
```

#### Prune Missing

```bash
dotnet run --project Cli/RagServer.Cli.csproj -- --prune
```

#### Health Check

```bash
dotnet run --project Cli/RagServer.Cli.csproj -- --health
```

## Configuration

The CLI uses the same environment variables as the main server:

```bash
# PostgreSQL connection
export RAG_PG_CONNECTION="Host=localhost;Port=5432;Database=vectors;Username=postgres;Password=postgres"

# Ollama configuration
export RAG_OLLAMA_URL="http://localhost:11434"
export RAG_EMBEDDING_MODEL="nomic-embed-text"

# Namespace for multi-tenant isolation
export RAG_NAMESPACE="default"
```

## Features

### Interactive Mode Features

- **Command history**: Navigate with arrow keys
- **Autocomplete**: Partial command matching
- **Syntax highlighting**: Colored output for better readability
- **Error handling**: Graceful error messages
- **Health checking**: Verify service connectivity

### Command-Line Mode Features

- **Scriptable**: Use in automation and scripts
- **Exit codes**: meaningful exit codes for scripting
- **JSON output**: Structured output for parsing
- **Batch operations**: Index multiple paths

## Exit Codes

- `0` - Success
- `1` - Operation failed
- `2` - Invalid usage
- `3` - Path not allowed

## Examples

### Batch Indexing

```bash
# Index multiple directories
for dir in /docs/*/; do
    dotnet run --project Cli/RagServer.Cli.csproj -- --index "$dir"
done
```

### Automated Health Check

```bash
#!/bin/bash
if dotnet run --project Cli/RagServer.Cli.csproj -- --health; then
    echo "✓ All services healthy"
else
    echo "✗ Services unhealthy"
    exit 1
fi
```

### Search and Process

```bash
# Search and extract paths
dotnet run --project Cli/RagServer.Cli.csproj -- --search "query" 10 | 
    grep "^\[" | 
    cut -d']' -f2 | 
    cut -d' ' -f2 | 
    sort -u
```

## Troubleshooting

### Connection Errors

If you get connection errors:
1. Check PostgreSQL is running: `pg_isready`
2. Verify connection string in environment
3. Check firewall settings

### Authentication Errors

If authentication fails:
1. Verify PostgreSQL credentials
2. Check user permissions
3. Review pg_hba.conf configuration

### Empty Results

If search returns no results:
1. Index documents first
2. Verify documents were indexed successfully
3. Check search query matches content

## See Also

- [Main README](../../README.md) - Project overview
- [Web API](../Web/README.md) - REST API
- [Client Library](../Client/README.md) - .NET SDK
- [Samples](../Samples/README.md) - Example applications