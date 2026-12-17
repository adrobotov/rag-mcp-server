# RAG MCP Server - Architecture

This document describes the architecture of the RAG MCP Server system.

## High-Level Architecture

```
┌─────────────────────────────────────────────────────────────┐
│                     AI Models / Clients                     │
│              (Claude, GPT, Custom Agents)                    │
└───────────────────────────┬─────────────────────────────────┘
                            │ MCP Protocol (stdio)
                            │
┌───────────────────────────▼─────────────────────────────────┐
│                    MCP Server (Main)                        │
│  ┌────────────────────────────────────────────────────────┐  │
│  │              MCP Tools (RagTools)                      │  │
│  │  • search_knowledge_base                                │  │
│  │  • index_path                                             │  │
│  │  • list_documents                                           │  │
│  │  • delete_document                                              │  │
│  │  • prune_missing                                                   │  │
│  └────────────────────────────────────────────────────────┘  │
└───────────────────────────┬─────────────────────────────────┘
                            │
        ┌───────────────────┼───────────────────┐
        │                   │                   │
┌───────▼────────┐ ┌────────▼────────┐ ┌────────▼────────┐
│   Core Library │ │   Web API       │ │   CLI           │
│                │ │                 │ │                 │
│ • Services     │ │ • REST endpoints│ │ • Interactive   │
│ • Data Access  │ │ • Swagger       │ │ • Command-line  │
│ • Config       │ │ • CORS          │ │ • Batch ops     │
└───────┬────────┘ └────────┬────────┘ └────────┬────────┘
        │                   │                   │
        └───────────────────┼───────────────────┘
                            │
┌───────────────────────────▼─────────────────────────────────┐
│              PostgreSQL + pgvector                          │
│  ┌────────────────────────────────────────────────────────┐  │
│  │  Tables: documents, chunks, rag_meta                   │  │
│  │  Indexes: HNSW (vectors), GIN (full-text)              │  │
│  └────────────────────────────────────────────────────────┘  │
└───────────────────────────┬─────────────────────────────────┘
                            │
                    ┌───────▼────────┐
                    │    Ollama      │
                    │  (Embeddings)  │
                    └────────────────┘
```

## Component Architecture

### Core Library

The core library provides the fundamental building blocks:

```
Core/
├── Configuration/
│   ├── AppConfig.cs           # Environment & file config
│   └── RagOptions.cs          # Strongly-typed options
├── Data/
│   └── RagDatabase.cs         # PostgreSQL + pgvector
├── Services/
│   ├── EmbeddingService.cs    # Ollama integration
│   ├── IndexerService.cs      # Document processing
│   ├── SearchService.cs       # Hybrid search
│   ├── TextChunker.cs         # Text splitting
│   ├── DocumentParser.cs      # Multi-format parsing
│   ├── EmbeddingCache.cs      # LRU caching
│   ├── FileWatcherService.cs  # File monitoring
│   ├── MetricsService.cs      # Prometheus metrics
│   └── RagSchemaInitializer.cs # Schema management
└── Tools/
    └── RagTools.cs            # MCP tool definitions
```

**Responsibilities:**
- Configuration management
- Database operations
- Business logic
- Document processing
- Search implementation

### Web API

REST API layer for HTTP access:

```
Web/
├── Program.cs                 # ASP.NET Core setup
└── Controllers/
    ├── SearchController.cs    # Search endpoints
    └── IndexController.cs     # Indexing endpoints
```

**Responsibilities:**
- HTTP endpoints
- Request/response handling
- CORS configuration
- API documentation (Swagger)

### CLI

Command-line interface:

```
Cli/
├── Program.cs                 # Entry point
└── InteractiveCli.cs          # Interactive mode
```

**Responsibilities:**
- Command-line interface
- Interactive mode
- Batch operations
- Scripting support

### Client Library

.NET client for integration:

```
Client/
├── RagClient.cs              # Main client
└── RagClientExtensions.cs    # Extension methods
```

**Responsibilities:**
- HTTP client wrapper
- Response models
- Error handling
- Convenience methods

## Data Flow

### Search Flow

```
1. Client Request
   ↓
2. MCP Tool / REST API / CLI
   ↓
3. SearchService.SearchAsync()
   ↓
4. EmbeddingService.EmbedQueryAsync()
   ↓ (Ollama)
5. PostgreSQL Query (Vector + FTS)
   ↓
6. Reciprocal Rank Fusion
   ↓
7. Results Return
```

### Indexing Flow

```
1. Index Request
   ↓
2. MCP Tool / REST API / CLI
   ↓
3. IndexerService.IndexAsync()
   ↓
4. CollectFiles() - Walk directory
   ↓
5. For each file:
   ├─ DocumentParser.Parse*()
   ├─ TextChunker.Split()
   ├─ EmbeddingService.EmbedDocumentsAsync()
   └─ PostgreSQL Insert
   ↓
6. Index Report
```

## Database Schema

```sql
-- Documents table
documents (
    id BIGSERIAL PRIMARY KEY,
    path TEXT NOT NULL UNIQUE,
    file_hash TEXT NOT NULL,
    doc_type TEXT NOT NULL,
    indexed_at TIMESTAMPTZ NOT NULL DEFAULT now(),
    metadata JSONB
)

-- Chunks table
chunks (
    id BIGSERIAL PRIMARY KEY,
    doc_id BIGINT NOT NULL REFERENCES documents(id) ON DELETE CASCADE,
    ordinal INT NOT NULL,
    heading TEXT,
    content TEXT NOT NULL,
    tsv TSVECTOR NOT NULL,
    embedding VECTOR(dimensions) NOT NULL
)

-- Indexes
chunks_hnsw ON chunks USING hnsw (embedding vector_cosine_ops)
chunks_fts ON chunks USING gin (tsv)
chunks_doc_id ON chunks (doc_id)
```

## Multi-Tenant Architecture

Namespace-based isolation:

```
Namespace "default" → schema "public"
Namespace "tenant1" → schema "ns_tenant1"
Namespace "tenant2" → schema "ns_tenant2"
```

Each namespace has:
- Separate documents table
- Separate chunks table
- Separate rag_meta table
- Separate indexes

## Performance Optimizations

1. **Connection Pooling**
   - Configurable pool size
   - Connection reuse
   - Idle connection management

2. **Embedding Cache**
   - LRU cache for repeated queries
   - Configurable size and memory limit
   - Cache hit/miss metrics

3. **Rate Limiting**
   - Concurrent request limiting
   - Prevents Ollama overload
   - Configurable concurrency

4. **Batch Processing**
   - Bulk database inserts
   - Efficient file processing
   - Memory management

5. **Query Optimization**
   - HNSW indexes for vectors
   - GIN indexes for full-text
   - Query plan optimization

## Security Considerations

1. **Path Validation**
   - Allowed roots enforcement
   - Symlink resolution
   - Path traversal prevention

2. **Input Validation**
   - Query sanitization
   - Parameter validation
   - Size limits

3. **Access Control**
   - Namespace isolation
   - Path-based filtering
   - Optional authentication (Web API)

4. **Data Protection**
   - Encrypted connections
   - Credential management
   - Secure defaults

## Scalability

### Vertical Scaling

- Increase PostgreSQL resources
- Add more memory for caching
- Faster storage (SSD/NVMe)

### Horizontal Scaling

- Multiple server instances
- Load balancing
- Read replicas for search
- Sharding by namespace

### Distributed Caching

- Redis for shared cache
- CDN for static content
- Edge caching for API

## Monitoring & Observability

1. **Metrics**
   - Request counts
   - Response times
   - Error rates
   - Cache hit ratios

2. **Logging**
   - Structured logging
   - Log levels
   - Contextual information

3. **Tracing**
   - Distributed tracing
   - Request tracing
   - Performance profiling

## Deployment Patterns

### Single Server

```
Client → MCP Server → PostgreSQL + Ollama
```

### Load Balanced

```
Clients → Load Balancer → Multiple MCP Servers → PostgreSQL Cluster
```

### Microservices

```
Clients → API Gateway → [MCP Service, Web Service, Search Service] → Shared Database
```

## Technology Stack

- **.NET 10** - Runtime and framework
- **PostgreSQL** - Primary database
- **pgvector** - Vector similarity search
- **Ollama** - Embedding generation
- **ASP.NET Core** - Web API (optional)
- **BenchmarkDotNet** - Performance testing
- **xUnit** - Testing framework

## See Also

- [Main README](../../README.md) - Project overview
- [Core Library](../Core/README.md) - Core components
- [Web API](../Web/README.md) - REST API
- [CLI](../Cli/README.md) - Command-line interface
- [Client Library](../Client/README.md) - .NET SDK