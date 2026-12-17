# Deployment Scripts

This directory contains scripts for deploying and installing the RAG MCP Server.

## Quick Start

### Deploy Server

**Windows (PowerShell):**
```powershell
.\scripts\deploy-server.ps1 -Version v1.0.0
```

**Linux/macOS (Bash):**
```bash
./scripts/deploy-server.sh --version v1.0.0
```

### Install Client

**Windows (PowerShell):**
```powershell
.\scripts\install-client.ps1
```

**Linux/macOS (Bash):**
```bash
./scripts/install-client.sh
```

### Get Version

**Windows (PowerShell):**
```powershell
.\scripts\get-version.ps1
```

**Linux/macOS (Bash):**
```bash
./scripts/get-version.sh
```

### Generate PDF Documentation

**Windows (PowerShell):**
```powershell
.\scripts\md-to-pdf.ps1           # Convert changed files
.\scripts\md-to-pdf.ps1 -Force    # Convert all files
.\scripts\md-to-pdf.ps1 -Watch    # Watch for changes
```

**Linux/macOS (Bash):**
```bash
./scripts/md-to-pdf.sh           # Convert changed files
./scripts/md-to-pdf.sh --force   # Convert all files
./scripts/md-to-pdf.sh --watch   # Watch for changes
```

Requires [pandoc](https://pandoc.org/installing.html) and a PDF engine (xelatex, wkhtmltopdf, or weasyprint).

## Available Scripts

| Script | Platform | Purpose |
|--------|----------|---------|
| `deploy-server.ps1` | Windows, Linux, macOS | Deploy server using Docker or standalone |
| `deploy-server.sh` | Linux, macOS | Deploy server using Docker or standalone |
| `install-client.ps1` | Windows, Linux, macOS | Install client tools |
| `install-client.sh` | Linux, macOS | Install client tools |
| `get-version.ps1` | Windows, Linux, macOS | Get version from git tags |
| `get-version.sh` | Linux, macOS | Get version from git tags |
| `md-to-pdf.ps1` | Windows, Linux, macOS | Convert Markdown files to PDF (pandoc) |
| `md-to-pdf.sh` | Linux, macOS | Convert Markdown files to PDF (pandoc) |
| `generate-test-data.ps1` | Windows, Linux, macOS | Generate test data for load testing |
| `load-test.ps1` | Windows, Linux, macOS | Run load tests |
| `index-throughput-test.ps1` | Windows, Linux, macOS | Measure indexing throughput |

## Version Management

The deployment scripts support version tagging for Docker images and deployments. Versions are managed through:

1. **Git Tags**: Create a git tag (e.g., `v1.0.0`) to trigger a release
2. **Directory.Build.props**: Central version management for all .NET projects
3. **GitHub Actions**: Automatic version extraction from git tags during releases

### Version Parameters

**PowerShell:**
```powershell
.\scripts\deploy-server.ps1 -Version v1.0.0
```

**Bash:**
```bash
./scripts/deploy-server.sh --version v1.0.0
```

## Documentation

See [scripts/README.md](README.md) for detailed documentation on all scripts.

## Requirements

- .NET 10 SDK
- Docker (for Docker deployment)
- PostgreSQL with pgvector (for server)
- Ollama (for embeddings)
- Git (for version management)

## See Also

- [Production Deployment Guide](../docs/PRODUCTION_DEPLOYMENT.md)
- [Getting Started Guide](../docs/GETTING_STARTED.md)
- [Load Testing Guide](../docs/LOAD_TESTING.md)