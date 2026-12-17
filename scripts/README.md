# Deployment Scripts

This directory contains scripts for deploying and installing the RAG MCP Server.

## Quick Start

### Deploy Server

**Windows (PowerShell):**
```powershell
.\scripts\deploy-server.ps1
```

**Linux/macOS (Bash):**
```bash
./scripts/deploy-server.sh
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

## Available Scripts

| Script | Platform | Purpose |
|--------|----------|---------|
| `deploy-server.ps1` | Windows, Linux, macOS | Deploy server using Docker or standalone |
| `deploy-server.sh` | Linux, macOS | Deploy server using Docker or standalone |
| `install-client.ps1` | Windows, Linux, macOS | Install client tools |
| `install-client.sh` | Linux, macOS | Install client tools |
| `generate-test-data.ps1` | Windows, Linux, macOS | Generate test data for load testing |
| `load-test.ps1` | Windows, Linux, macOS | Run load tests |
| `index-throughput-test.ps1` | Windows, Linux, macOS | Measure indexing throughput |

## Documentation

See [scripts/README.md](README.md) for detailed documentation on all scripts.

## Requirements

- .NET 10 SDK
- Docker (for Docker deployment)
- PostgreSQL with pgvector (for server)
- Ollama (for embeddings)

## See Also

- [Production Deployment Guide](../docs/PRODUCTION_DEPLOYMENT.md)
- [Getting Started Guide](../docs/GETTING_STARTED.md)
- [Load Testing Guide](../docs/LOAD_TESTING.md)