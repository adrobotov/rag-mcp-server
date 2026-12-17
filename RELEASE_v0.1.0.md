# RAG MCP Server v0.1.0 Release Notes

**Release Date:** December 17, 2026  
**Tag:** [v0.1.0](https://github.com/adrobotov/rag-mcp-server/tree/v0.1.0)  
**Commit:** [6264e3a](https://github.com/adrobotov/rag-mcp-server/commit/6264e3aa1798a966084f6b0090016ca6e7c72854)

## 🎉 Major Features

### Version Tag Support
- **Central Versioning**: Implemented `Directory.Build.props` for centralized version management across all projects
- **Git Tag Integration**: Automatic version extraction from git tags using `get-version.ps1` and `get-version.sh`
- **Version Flags**: Added `--version` flag to MCPserver and CLI applications
- **Deployment Scripts**: Added `-Version` parameter to `deploy-server.ps1` and `--version` to `deploy-server.sh`

### Cross-Platform Support
- **Windows**: Full support with PowerShell scripts
- **Linux**: Full support with Bash scripts  
- **macOS**: Full support with both Intel (x64) and Apple Silicon (ARM64) architectures
- **Unified Versioning**: All platforms use the same version management system

### CI/CD Enhancements
- **GitHub Actions**: Automated release workflow triggered by git tags
- **Multi-Platform Builds**: Automatic builds for linux-x64 (additional platforms can be enabled)
- **Automated Releases**: GitHub releases created automatically with versioned assets
- **Test Coverage**: 118+ unit tests passing on Linux (integration tests included)
- **Cross-Platform Release Scripts**: Build scripts for Windows (PowerShell) and Linux/macOS (Bash)
- **Ollama Integration**: Automated Ollama setup and embedding model pull on Linux CI

## 📦 What's Included

### Core Features
- RAG (Retrieval-Augmented Generation) MCP server
- PostgreSQL + pgvector backend for vector storage
- Ollama integration for embeddings
- Multi-tenant support with schema-per-namespace
- Hybrid search (semantic + keyword)
- Document metadata extraction (JSONB)
- Search filtering by tag, date range, and path prefix
- Prometheus-style metrics (OpenTelemetry)

### Deployment Options
- **Docker**: Containerized deployment with docker-compose
- **Standalone**: Self-contained .NET applications
- **System Services**: systemd (Linux) and Windows services support
- **Client Installation**: CLI tools and .NET client library

### Documentation
- Comprehensive README.md with examples
- Architecture documentation
- API reference
- Deployment guides
- Load testing documentation
- Troubleshooting guides

## 🔧 Installation

### Quick Start

**Windows (PowerShell):**
```powershell
# Deploy server
.\scripts\deploy-server.ps1 -Version v0.1.0

# Install client
.\scripts\install-client.ps1
```

**Linux/macOS (Bash):**
```bash
# Deploy server
./scripts/deploy-server.sh --version v0.1.0

# Install client
./scripts/install-client.sh
```

### Version Management

**Get Current Version:**
```powershell
# Windows
.\scripts\get-version.ps1

# Linux/macOS
./scripts/get-version.sh
```

**Check Application Version:**
```bash
# MCP Server
MCPserver --version

# CLI
RagServer.Cli --version
```

## 🐳 Docker Deployment

```bash
# Build with version tag
docker build -t rag-mcp-server:v0.1.0 .

# Run with docker-compose
RAG_MCP_VERSION=v0.1.0 docker-compose -f docker-compose.prod.yml up -d
```

## 📋 Requirements

- .NET 10 SDK
- Docker (for containerized deployment)
- PostgreSQL 14+ with pgvector extension
- Ollama with embedding models
- Git (for version management)

## 🔄 Upgrade Path

This is the first public release. Future releases will follow semantic versioning:
- **Patch** (v0.1.x): Bug fixes and security patches
- **Minor** (v0.x.0): New features, backward compatible
- **Major** (vX.0.0): Breaking changes

## 📊 Statistics

- **Total Tests**: 118+ (all passing on Linux with full integration test coverage)
- **Supported Platforms**: Windows, Linux, macOS
- **Architectures**: x64, ARM64
- **Deployment Methods**: Docker, Standalone
- **CI/CD Workflows**: 3 (CI, Release, Deployment Scripts)
- **Release Testing**: Linux-only for now (other platforms can be enabled in workflow)

## 🙏 Acknowledgments

Thanks to all contributors and the open-source community for feedback and support.

## 📚 Documentation

- [Architecture Guide](docs/ARCHITECTURE.md)
- [API Reference](docs/API_REFERENCE.md)
- [Getting Started](docs/GETTING_STARTED.md)
- [Production Deployment](docs/PRODUCTION_DEPLOYMENT.md)
- [Load Testing](docs/LOAD_TESTING.md)
- [FAQ](docs/FAQ.md)
- [Glossary](docs/GLOSSARY.md)

## 🐛 Known Issues

- NU1903 vulnerability warnings for System.Text.Json 10.0.1 (tracking update)
- Docker deployment requires Docker daemon running locally
- **CI/CD**: Currently testing only on Linux runners (Windows/macOS workflows disabled but can be enabled)

## 🔗 Links

- **Repository**: https://github.com/adrobotov/rag-mcp-server
- **Issues**: https://github.com/adrobotov/rag-mcp-server/issues
- **Discussions**: https://github.com/adrobotov/rag-mcp-server/discussions
- **Documentation**: https://github.com/adrobotov/rag-mcp-server/tree/master/docs

## 📝 Changelog

See [CHANGELOG.md](CHANGELOG.md) for detailed version history.

---

**Full Changelog**: https://github.com/adrobotov/rag-mcp-server/compare/v0.1.0