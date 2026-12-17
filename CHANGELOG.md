# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased] - Sprint 4: Production Hardening + Expansion

### Added
- **DOCX support** — parse Word documents via DocumentFormat.OpenXml
- **Document metadata** — JSONB column in documents table with file stats (path, size, dates, extension, frontmatter)
- **Search filtering** — optional filter parameter for search_knowledge_base (tag, dateFrom, dateTo, pathPrefix)
- **Prometheus metrics** — OpenTelemetry-style metrics for search, indexing, and cache operations
- **Docker support** — multi-stage Dockerfile and docker-compose service for production deployment
- **Multi-tenant isolation** — namespace-based schema isolation (RAG_NAMESPACE env var)
- **Enhanced index_path description** — now documents DOCX, TXT, HTML support

### Changed
- **search_knowledge_base** — accepts optional filterJson parameter for advanced filtering
- **Schema migration** — documents table now includes metadata column
- **README** — updated to reflect DOCX support and metadata filtering

## [0.1.2] - 2026-12-17

### Added
- **CI services** — PostgreSQL (pgvector) and Ollama now run as CI services, enabling full integration testing in CI
- **Service readiness checks** — CI workflow verifies PostgreSQL and Ollama availability before running tests
- **Environment variables** — RAG_PG_CONNECTION, RAG_OLLAMA_URL, RAG_EMBEDDING_MODEL set automatically in CI

### Changed
- **CI workflow** — upgraded to actions v6 (Node.js 24), suppressed NU1903 warnings
- **McpStdioE2ETests** — now resilient in CI environments where PostgreSQL/Ollama may be unavailable
- **Version 0.1.2** — patch release with CI improvements

### Fixed
- **CI test failures** — McpStdioE2ETests.Server_Starts_And_AcceptsConnections no longer fails when services unavailable
- **Node.js 20 deprecation warnings** — all GitHub Actions updated to v6

## [0.1.1] - 2026-12-17

### Added
- **Markdown-to-PDF automation** — `scripts/md-to-pdf.ps1` and `scripts/md-to-pdf.sh` convert all repository Markdown files to PDF via pandoc, with `--watch` mode for automatic regeneration on file changes
- **Version tag support** — central versioning via Directory.Build.props; deployment scripts accept `-Version`/`--version`; `get-version.ps1`/`get-version.sh` extract versions from git tags; `--version` flag in MCPserver and CLI
- **GitHub Actions reliability** — all actions pinned to v4 (Node.js 24), `continue-on-error` and `if: always()` guards against runner capacity failures

### Changed
- **Version 0.1.1** — first stable release (no longer beta)
- **All PDF documentation regenerated** — 34 Markdown files converted to PDF with table of contents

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
