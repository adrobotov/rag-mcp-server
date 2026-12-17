# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [0.1.0] - 2026-12-17

### Added
- MCP server with stdio transport for RAG (Retrieval Augmented Generation)
- Hybrid search: pgvector (HNSW) + PostgreSQL full-text search with RRF fusion
- Support for Markdown, PDF, TXT, and HTML file formats
- Local Ollama embeddings (no cloud dependency)
- SHA256-based change detection for incremental indexing
- Configurable connection pooling for PostgreSQL
- LRU embedding cache (configurable size and memory limit)
- Rate limiting for Ollama requests (configurable concurrency)
- Filesystem watcher for auto-reindexing (optional)
- Health check CLI command (`--health`)
- Symlink traversal protection for allowed roots
- Configuration from environment variables and JSON file
- Graceful shutdown with proper disposal
- Docker Compose development environment
- Comprehensive test suite (39 tests: unit + integration)
- GitHub Actions CI (Windows + Ubuntu)
- MIT License

### Changed
- Reorganized project structure: Core/ library + Tests/ project
- Upgraded to .NET 10
- Streaming search results via IAsyncEnumerable

### Security
- Input validation on all MCP tools
- Allowed roots enforcement with symlink resolution
- Environment variable precedence over config file

[0.1.0]: https://github.com/adrobotov/rag-mcp-server/releases/tag/v0.1.0
