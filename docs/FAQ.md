# Frequently Asked Questions (FAQ)

## General

### What is RAG MCP Server?

RAG MCP Server is a Model Context Protocol server that provides Retrieval Augmented Generation (RAG) capabilities. It enables AI models to search and retrieve information from a local knowledge base of documents.

### What file formats are supported?

- Markdown (.md, .markdown)
- PDF (.pdf)
- Word (.docx)
- Plain text (.txt)
- HTML (.html, .htm)

### What databases are supported?

PostgreSQL with the pgvector extension. Other databases are not currently supported.

### Is it production-ready?

Yes! The server includes:
- Connection pooling
- Caching
- Rate limiting
- Metrics
- Docker deployment
- Comprehensive tests

### What is the performance like?

Performance depends on:
- Hardware (CPU, RAM, SSD)
- Number of documents
- Query complexity
- Configuration

See [Benchmarks](../Benchmarks/README.md) for performance measurements.

## Installation & Setup

### Do I need Docker?

Docker is optional but recommended for:
- Easy setup
- Consistent environments
- Production deployments

You can run without Docker if you have:
- PostgreSQL with pgvector
- Ollama installed
- .NET 10 SDK

### How do I install pgvector?

**Using Docker (easiest):**
```bash
docker run -d pgvector/pgvector:pg18
```

**Manual installation:**
```bash
git clone --branch v0.8.7 https://github.com/pgvector/pgvector.git
cd pgvector
make
sudo make install
```

See [Getting Started](GETTING_STARTED.md) for detailed instructions.

### How do I install Ollama?

```bash
# Linux/macOS
curl -https://ollama.ai/install.sh | sh

# Windows
# Download installer from https://ollama.ai/download
```

Then pull an embedding model:
```bash
ollama pull nomic-embed-text
```

### What .NET version is required?

.NET 10 SDK or later.

## Configuration

### How do I configure the server?

Via environment variables or appsettings.json. See [Core Configuration](../Core/README.md#configuration) for all options.

Key variables:
- `RAG_PG_CONNECTION` - PostgreSQL connection string
- `RAG_OLLAMA_URL` - Ollama service URL
- `RAG_EMBEDDING_MODEL` - Embedding model name

### Can I use a different embedding model?

Yes! Set `RAG_EMBEDDING_MODEL` to any Ollama embedding model. The server will automatically detect the vector dimensions.

### How do I change chunk size?

Set `RAG_CHUNK_SIZE` environment variable:
```bash
export RAG_CHUNK_SIZE=2000
```

### What are allowed roots?

Allowed roots are directories that the server is permitted to index. This is a security feature to prevent indexing unauthorized files.

Configure via `RAG_ALLOWED_ROOTS`:
```bash
export RAG_ALLOWED_ROOTS="/docs;/data"
```

## Usage

### How do I index documents?

Three ways:

1. **CLI:**
   ```bash
   dotnet run --project Cli/RagServer.Cli.csproj -- --index /path/to/docs
   ```

2. **Web API:**
   ```bash
   curl -X POST "http://localhost:5000/api/index?path=/docs"
   ```

3. **MCP Client:**
   Use the `index_path` tool

### How do I search?

Three ways:

1. **CLI:**
   ```bash
   dotnet run --project Cli/RagServer.Cli.csproj -- --search "query" 10
   ```

2. **Web API:**
   ```bash
   curl "http://localhost:5000/api/search?query=test"
   ```

3. **MCP Client:**
   Use the `search_knowledge_base` tool

### Can I search with filters?

Yes! The Web API and MCP tool support filtering:

- `tag` - Filter by tag
- `dateFrom` / `dateTo` - Date range
- `pathPrefix` - Path prefix

Example:
```bash
curl "http://localhost:5000/api/search?query=test&tag=important"
```

### How do I delete documents?

Three ways:

1. **CLI:**
   ```bash
   dotnet run --project Cli/RagServer.Cli.csproj -- --delete /path/to/file.md
   ```

2. **Web API:**
   ```bash
   curl -X DELETE "http://localhost:5000/api/search/documents?path=/docs/file.md"
   ```

3. **MCP Client:**
   Use the `delete_document` tool

### What is pruning?

Pruning removes documents from the database whose source files no longer exist on disk. This is useful after:
- File deletions
- File renames
- File moves

## Performance

### Why is search slow?

Possible causes:
- Large number of documents
- Insufficient indexes
- Network latency
- Resource constraints

Solutions:
- Increase connection pool size
- Verify indexes exist
- Check hardware resources
- Review query complexity

### How do I improve performance?

1. **Increase connection pool:**
   ```bash
   export RAG_PG_MAX_POOL_SIZE=200
   ```

2. **Adjust chunk size:**
   ```bash
   export RAG_CHUNK_SIZE=2000
   ```

3. **Use SSD storage**

4. **Increase PostgreSQL resources:**
   - shared_buffers
   - work_mem
   - maintenance_work_mem

### What is the cache hit rate?

Monitor via metrics:
- `rag_cache_hits_total`
- `rag_cache_misses_total`

High hit rates indicate good cache configuration.

## Deployment

### How do I deploy to production?

See [Production Deployment Guide](PRODUCTION_DEPLOYMENT.md) for detailed instructions.

Quick start:
```bash
docker-compose -f docker-compose.prod.yml up -d
```

### Can I use Kubernetes?

Yes! See [Production Deployment Guide](PRODUCTION_DEPLOYMENT.md) for Kubernetes deployment patterns.

### How do I backup?

Backup PostgreSQL:
```bash
pg_dump -h localhost -U postgres vectors > backup.sql
```

See [Production Deployment Guide](PRODUCTION_DEPLOYMENT.md#backup-strategy) for automated backup scripts.

### Is HTTPS supported?

Yes, for the Web API. Configure in production:
```csharp
builder.WebHost.UseUrls("https://localhost:5001");
```

## Troubleshooting

### Connection refused errors

1. Check PostgreSQL is running:
   ```bash
   pg_isready
   ```

2. Verify connection string

3. Check firewall settings

4. Review PostgreSQL logs

### Search returns no results

1. Verify documents were indexed:
   ```bash
   dotnet run -- --list
   ```

2. Check indexing report for errors

3. Verify search query matches content

4. Check indexes exist:
   ```sql
   SELECT * FROM pg_indexes WHERE tablename = 'chunks';
   ```

### Ollama connection errors

1. Check Ollama is running:
   ```bash
   curl http://localhost:11434/api/tags
   ```

2. Verify model is available:
   ```bash
   ollama list
   ```

3. Check Ollama logs

### High memory usage

1. Reduce cache size
2. Increase chunk size (fewer chunks)
3. Monitor .NET GC
4. Check for memory leaks

### Slow indexing

1. Check disk I/O
2. Verify network connectivity
3. Review chunk size
4. Monitor Ollama performance

## Development

### How do I run tests?

```bash
# All tests
dotnet test Tests/RagServer.Tests.csproj

# Unit tests only
dotnet test Tests/RagServer.Tests.csproj --filter "FullyQualifiedName!~Integration&FullyQualifiedName!~Docker"

# Integration tests only
dotnet test Tests/RagServer.Tests.csproj --filter "FullyQualifiedName~Integration"
```

### How do I contribute?

1. Fork the repository
2. Create a feature branch
3. Make changes
4. Add tests
5. Submit a pull request

See [CONTRIBUTING.md](../CONTRIBUTING.md) for details.

### What is the code style?

- Nullable reference types enabled
- Sealed classes by default
- Async all the way
- Environment variables: `RAG_*` prefix

See [CONTRIBUTING.md](../CONTRIBUTING.md) for full guidelines.

## License & Support

### What is the license?

MIT License - see [LICENSE](../LICENSE)

### How do I get help?

- 📖 [Documentation](../README.md)
- 🐛 [Issue Tracker](https://github.com/adrobotov/rag-mcp-server/issues)
- 💬 [Discussions](https://github.com/adrobotov/rag-mcp-server/discussions)

### Is there commercial support?

Not currently. The project is community-supported.

## See Also

- [Getting Started](GETTING_STARTED.md) - Quick start guide
- [Architecture](ARCHITECTURE.md) - System architecture
- [API Reference](API_REFERENCE.md) - Complete API docs
- [Production Deployment](PRODUCTION_DEPLOYMENT.md) - Deployment guide
- [Glossary](GLOSSARY.md) - Term definitions