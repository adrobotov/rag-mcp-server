# RAG MCP Server - Core Library

The core library provides the fundamental components for the RAG (Retrieval Augmented Generation) MCP server.

## Overview

This library contains the core business logic, data access, and service implementations used by all other projects in the solution.

## Architecture

```
Core/
├── Configuration/
│   ├── AppConfig.cs          # Configuration management
│   └── RagOptions.cs         # RAG-specific options
├── Data/
│   └── RagDatabase.cs        # PostgreSQL + pgvector data access
├── Services/
│   ├── EmbeddingService.cs   # Ollama embedding service
│   ├── IndexerService.cs     # Document indexing logic
│   ├── SearchService.cs      # Hybrid search implementation
│   ├── TextChunker.cs        # Text chunking strategies
│   ├── DocumentParser.cs     # Multi-format document parsing
│   ├── EmbeddingCache.cs     # LRU cache for embeddings
│   ├── FileWatcherService.cs # File system monitoring
│   ├── MetricsService.cs     # Prometheus metrics
│   └── RagSchemaInitializer.cs # Database schema management
└── Tools/
    └── RagTools.cs           # MCP tool definitions
```

## Key Components

### Configuration

**AppConfig**: Static configuration manager that reads from environment variables and JSON files.

```csharp
var value = AppConfig.Get("RAG_EMBEDDING_MODEL");
var intValue = AppConfig.GetInt("RAG_CHUNK_SIZE", defaultValue: 1000);
```

**RagOptions**: Strongly-typed configuration object for RAG server settings.

```csharp
var options = RagOptions.FromEnvironment();
// Access options.ConnectionString, options.OllamaUrl, etc.
```

### Data Access

**RagDatabase**: Manages PostgreSQL connections with pgvector extension.

```csharp
var database = new RagDatabase(options);
await using var connection = await database.DataSource.OpenConnectionAsync(ct);
```

Features:
- Connection pooling with Npgsql
- pgvector integration for vector operations
- Automatic schema creation and migration
- Multi-tenant namespace support

### Services

**EmbeddingService**: Generates embeddings using Ollama.

```csharp
var embeddings = await embeddingService.EmbedDocumentsAsync(texts, ct);
var queryEmbedding = await embeddingService.EmbedQueryAsync(query, ct);
```

Features:
- Rate limiting for concurrent requests
- Retry logic with exponential backoff
- LRU caching for repeated queries

**IndexerService**: Processes and indexes documents.

```csharp
var report = await indexer.IndexAsync(path, ct);
// report.Indexed, report.Updated, report.Skipped, report.Failed
```

Supported formats:
- Markdown (.md, .markdown)
- PDF (.pdf)
- Word (.docx)
- Plain text (.txt)
- HTML (.html, .htm)

**SearchService**: Hybrid search combining vector similarity and full-text search.

```csharp
var hits = await searchService.SearchAsync(query, limit, ct, filter);
```

Search modes:
- Vector similarity (pgvector HNSW index)
- Full-text search (PostgreSQL tsvector)
- Hybrid with Reciprocal Rank Fusion

**TextChunker**: Splits text into overlapping chunks.

```csharp
var chunks = TextChunker.Split(text, chunkSize, overlap);
```

**DocumentParser**: Parses different document formats.

```csharp
var chunks = DocumentParser.ParseMarkdown(text, chunkSize, overlap);
var chunks = DocumentParser.ParsePdf(path, chunkSize, overlap);
var chunks = DocumentParser.ParseDocx(path, chunkSize, overlap);
```

### MCP Tools

**RagTools**: Defines MCP tools exposed to clients.

Tools:
- `search_knowledge_base` - Search the knowledge base
- `index_path` - Index files or directories
- `list_documents` - List indexed documents
- `delete_document` - Remove a document
- `prune_missing` - Clean up missing files

## Database Schema

The library automatically creates the following schema:

```sql
-- Documents table
CREATE TABLE documents (
    id BIGSERIAL PRIMARY KEY,
    path TEXT NOT NULL UNIQUE,
    file_hash TEXT NOT NULL,
    doc_type TEXT NOT NULL,
    indexed_at TIMESTAMPTZ NOT NULL DEFAULT now(),
    metadata JSONB
);

-- Chunks table
CREATE TABLE chunks (
    id BIGSERIAL PRIMARY KEY,
    doc_id BIGINT NOT NULL REFERENCES documents(id) ON DELETE CASCADE,
    ordinal INT NOT NULL,
    heading TEXT,
    content TEXT NOT NULL,
    tsv TSVECTOR NOT NULL,
    embedding VECTOR(dimensions) NOT NULL
);

-- Indexes
CREATE INDEX chunks_hnsw ON chunks USING hnsw (embedding vector_cosine_ops);
CREATE INDEX chunks_fts ON chunks USING gin (tsv);
CREATE INDEX chunks_doc_id ON chunks (doc_id);
```

## Multi-Tenant Support

The library supports namespace-based isolation:

```csharp
var options = new RagOptions
{
    Namespace = "tenant1",
    // ... other options
};
```

Each namespace gets its own schema: `ns_tenant1`, `ns_tenant2`, etc.

## Performance Considerations

1. **Connection Pooling**: Configurable via `RAG_PG_MAX_POOL_SIZE`
2. **Embedding Caching**: LRU cache with configurable size
3. **Batch Processing**: Indexing processes files in batches
4. **Rate Limiting**: Limits concurrent Ollama requests
5. **Query Optimization**: Uses PostgreSQL query plans and indexes

## Testing

The core library is thoroughly tested:

```bash
dotnet test Tests/RagServer.Tests.csproj
```

Test coverage includes:
- Unit tests for all services
- Integration tests with real PostgreSQL
- E2E tests for MCP protocol
- Performance benchmarks

## Dependencies

- .NET 10
- Npgsql (PostgreSQL driver)
- PgVector (vector operations)
- Markdig (Markdown parsing)
- PdfPig (PDF parsing)
- DocumentFormat.OpenXml (Word parsing)
- OllamaSharp (Ollama client)

## See Also

- [Main README](../../README.md) - Project overview
- [Web API Documentation](../Web/README.md) - REST API
- [Client Library](../Client/README.md) - .NET client
- [CLI Documentation](../Cli/README.md) - Command-line interface