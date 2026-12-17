# RAG MCP Server - API Reference

Complete API reference for all interfaces provided by the RAG MCP Server.

## Table of Contents

1. [MCP Protocol](#mcp-protocol)
2. [REST API](#rest-api)
3. [CLI Commands](#cli-commands)
4. [.NET Client Library](#net-client-library)

## MCP Protocol

The server implements the Model Context Protocol (MCP) over stdio transport.

### Tools

#### search_knowledge_base

Search the knowledge base with optional filtering.

**Parameters:**
- `query` (string, required) - Search query text
- `limit` (integer, optional, default: 8) - Maximum number of results
- `filterJson` (string, optional) - JSON filter object

**Filter Object:**
```json
{
  "tag": "string",
  "dateFrom": "2024-01-01T00:00:00Z",
  "dateTo": "2024-12-31T23:59:59Z",
  "pathPrefix": "/docs"
}
```

**Returns:** Stream of JSON objects, each containing:
```json
{
  "path": "/docs/file.md",
  "heading": "Section Title",
  "content": "Text content...",
  "score": 0.8542
}
```

#### index_path

Index a file or directory.

**Parameters:**
- `path` (string, required) - Absolute path to file or directory

**Returns:** JSON object:
```json
{
  "indexed": 10,
  "updated": 2,
  "skipped": 5,
  "failed": 0,
  "errors": []
}
```

#### list_documents

List all indexed documents.

**Parameters:** None

**Returns:** JSON array:
```json
[
  {
    "path": "/docs/file.md",
    "docType": "md",
    "chunks": 15,
    "indexedAt": "2024-12-17T10:30:00Z"
  }
]
```

#### delete_document

Delete a document from the knowledge base.

**Parameters:**
- `path` (string, required) - Absolute path of document

**Returns:** String message indicating success or failure

#### prune_missing

Remove documents whose source files no longer exist.

**Parameters:** None

**Returns:** String message with count of pruned documents

#### watch_directory

Start watching a directory for changes (requires RAG_WATCH_ENABLED=true).

**Parameters:**
- `path` (string, required) - Absolute path to directory

**Returns:** String message confirming watch started

## REST API

Base URL: `http://localhost:5000` (configurable)

### Search

#### GET /api/search

Search the knowledge base.

**Query Parameters:**
- `query` (string, required) - Search query
- `limit` (integer, optional, default: 10) - Maximum results
- `tag` (string, optional) - Filter by tag
- `pathPrefix` (string, optional) - Filter by path prefix

**Response:**
```json
{
  "query": "search query",
  "count": 10,
  "results": [
    {
      "path": "/docs/file.md",
      "heading": "Section",
      "content": "Text...",
      "score": 0.85
    }
  ]
}
```

**Example:**
```bash
curl "http://localhost:5000/api/search?query=test&limit=5"
```

### Documents

#### GET /api/search/documents

List all indexed documents.

**Response:**
```json
{
  "count": 42,
  "documents": [
    {
      "path": "/docs/file.md",
      "docType": "md",
      "chunks": 15,
      "indexedAt": "2024-12-17T10:30:00Z"
    }
  ]
}
```

**Example:**
```bash
curl "http://localhost:5000/api/search/documents"
```

#### DELETE /api/search/documents

Delete a document.

**Query Parameters:**
- `path` (string, required) - Document path

**Response:**
```json
{
  "deleted": true,
  "path": "/docs/file.md"
}
```

**Example:**
```bash
curl -X DELETE "http://localhost:5000/api/search/documents?path=/docs/file.md"
```

#### POST /api/search/prune

Remove documents with missing source files.

**Response:**
```json
{
  "pruned": 3
}
```

**Example:**
```bash
curl -X POST "http://localhost:5000/api/search/prune"
```

### Indexing

#### POST /api/index

Index a file or directory.

**Query Parameters:**
- `path` (string, required) - Path to index

**Response:**
```json
{
  "indexed": 10,
  "updated": 2,
  "skipped": 5,
  "failed": 0,
  "errors": []
}
```

**Example:**
```bash
curl -X POST "http://localhost:5000/api/index?path=/docs"
```

## CLI Commands

### Interactive Mode

```bash
dotnet run --project Cli/RagServer.Cli.csproj
```

Commands:
- `search <query> [limit]`
- `index <path>`
- `list`
- `delete <path>`
- `prune`
- `health`
- `help`
- `exit`

### Command-Line Mode

#### Search
```bash
dotnet run --project Cli/RagServer.Cli.csproj -- --search "query" 10
```

#### Index
```bash
dotnet run --project Cli/RagServer.Cli.csproj -- --index /path/to/docs
```

#### List
```bash
dotnet run --project Cli/RagServer.Cli.csproj -- --list
```

#### Delete
```bash
dotnet run --project Cli/RagServer.Cli.csproj -- --delete /path/to/file.md
```

#### Prune
```bash
dotnet run --project Cli/RagServer.Cli.csproj -- --prune
```

#### Health
```bash
dotnet run --project Cli/RagServer.Cli.csproj -- --health
```

## .NET Client Library

### Installation

```xml
<PackageReference Include="RagServer.Client" Version="0.1.0" />
```

### Usage

```csharp
using RagServer.Client;

using var client = new RagClient("http://localhost:5000");

// Search
var results = await client.SearchAsync("query", limit: 10);

// List documents
var documents = await client.ListDocumentsAsync();

// Index
var indexResult = await client.IndexAsync("/path/to/docs");

// Delete
await client.DeleteDocumentAsync("/path/to/file.md");

// Prune
var pruned = await client.PruneMissingAsync();
```

### Extension Methods

```csharp
// Get only content
var contents = await client.SearchContentAsync("query");

// Get only paths
var paths = await client.SearchPathsAsync("query");

// Filter by score
var results = await client.SearchByScoreAsync("query", minScore: 0.8);

// Index multiple paths
var summary = await client.IndexMultipleAsync(paths);
```

## Error Handling

### HTTP Status Codes

- `200 OK` - Success
- `400 Bad Request` - Invalid input
- `404 Not Found` - Resource not found
- `500 Internal Server Error` - Server error

### Error Response Format

```json
{
  "error": "Error message"
}
```

### Client Exceptions

- `HttpRequestException` - HTTP/network errors
- `ArgumentException` - Invalid parameters
- `InvalidOperationException` - Deserialization errors

## Rate Limits

The server implements rate limiting for Ollama requests:

- Default: 3 concurrent requests
- Configurable via `RAG_MAX_CONCURRENT_EMBEDDINGS`

## Authentication

Currently, no authentication is implemented. For production use:

1. Add authentication middleware to Web API
2. Implement API keys or OAuth
3. Use HTTPS in production
4. Configure CORS appropriately

## Versioning

The API follows semantic versioning:

- Major: Breaking changes
- Minor: New features (backward compatible)
- Patch: Bug fixes

Current version: **0.1.0**

## See Also

- [Architecture](ARCHITECTURE.md) - System architecture
- [Main README](../README.md) - Project overview
- [Deployment Guide](PRODUCTION_DEPLOYMENT.md) - Production deployment