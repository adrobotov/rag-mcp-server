# RAG MCP Server - Main Server

The main MCP (Model Context Protocol) server application.

## Overview

This is the primary executable that provides the MCP server with stdio transport for AI model integration.

## Building

```bash
dotnet build MCPserver.csproj -c Release
```

## Running

### MCP Server Mode (stdio)

```bash
dotnet run --project MCPserver.csproj
```

This starts the MCP server communicating over stdio, ready for integration with MCP clients.

### Command-Line Mode

The server also provides command-line interfaces for common operations:

```bash
# Index documents
dotnet run --project MCPserver.csproj -- --index /path/to/docs

# Search
dotnet run --project MCPserver.csproj -- --search "query" 10

# List documents
dotnet run --project MCPserver.csproj -- --list

# Delete document
dotnet run --project MCPserver.csproj -- --delete /path/to/file.md

# Prune missing
dotnet run --project MCPserver.csproj -- --prune

# Health check
dotnet run --project MCPserver.csproj -- --health
```

## Configuration

Configuration is done via environment variables. See [Core Configuration](../Core/README.md#configuration) for details.

Key variables:

- `RAG_PG_CONNECTION` - PostgreSQL connection string
- `RAG_OLLAMA_URL` - Ollama service URL
- `RAG_EMBEDDING_MODEL` - Embedding model name
- `RAG_NAMESPACE` - Namespace for multi-tenant isolation
- `RAG_ALLOWED_ROOTS` - Allowed directories for indexing

## MCP Integration

### Claude Desktop

Add to `claude_desktop_config.json`:

```json
{
  "mcpServers": {
    "rag": {
      "command": "dotnet",
      "args": ["run", "--project", "path/to/MCPserver.csproj"],
      "env": {
        "RAG_PG_CONNECTION": "Host=localhost;...",
        "RAG_OLLAMA_URL": "http://localhost:11434"
      }
    }
  }
}
```

### Other MCP Clients

The server implements the MCP protocol over stdio. Configure your MCP client to:

1. Execute: `dotnet run --project MCPserver.csproj`
2. Communicate via stdio
3. Set environment variables as needed

## Features

### MCP Tools

The server exposes these MCP tools:

- **search_knowledge_base** - Search with optional filtering
- **index_path** - Index files or directories
- **list_documents** - List indexed documents
- **delete_document** - Remove a document
- **prune_missing** - Clean up missing files
- **watch_directory** - Watch for file changes (optional)

### Supported Formats

- Markdown (.md, .markdown)
- PDF (.pdf)
- Word (.docx)
- Plain text (.txt)
- HTML (.html, .htm)

### Search Modes

- **Vector similarity** - Semantic search using embeddings
- **Full-text search** - Keyword search using PostgreSQL FTS
- **Hybrid** - Combined with Reciprocal Rank Fusion

## Performance

The server includes several performance optimizations:

- **Connection pooling** - Configurable PostgreSQL pool
- **Embedding cache** - LRU cache for repeated queries
- **Rate limiting** - Limits concurrent Ollama requests
- **Batch processing** - Efficient bulk indexing

See [Benchmarks](../Benchmarks/README.md) for performance measurements.

## Deployment

### Docker

```bash
docker build -t rag-mcp-server .
docker run -e RAG_PG_CONNECTION="..." rag-mcp-server
```

### Docker Compose

```bash
docker-compose up -d
```

### Kubernetes

See [Production Deployment Guide](../../docs/PRODUCTION_DEPLOYMENT.md) for Kubernetes deployment.

## Monitoring

The server exposes metrics via OpenTelemetry:

- `rag_search_requests_total`
- `rag_search_duration_seconds`
- `rag_index_requests_total`
- `rag_index_duration_seconds`
- `rag_cache_hits_total`
- `rag_cache_misses_total`

## Troubleshooting

### Connection Errors

- Verify PostgreSQL is running
- Check connection string
- Ensure pgvector extension is installed

### Embedding Errors

- Verify Ollama is running
- Check model is available: `ollama list`
- Review rate limiting settings

### Search Returns No Results

- Index documents first
- Verify documents were indexed successfully
- Check search query matches content

## See Also

- [Main README](../../README.md) - Project overview
- [Core Library](../Core/README.md) - Core components
- [Web API](../Web/README.md) - REST API
- [CLI](../Cli/README.md) - Command-line interface
- [Client Library](../Client/README.md) - .NET SDK