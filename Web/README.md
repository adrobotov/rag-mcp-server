# RAG MCP Server - Web API

REST API for the RAG MCP Server, providing HTTP endpoints for search, indexing, and document management.

## Overview

The Web API project provides a RESTful interface to the RAG knowledge base, enabling integration with web applications, mobile apps, and any HTTP client.

## Installation

```bash
dotnet build Web/RagServer.Web.csproj -c Release
```

## Running the Server

### Development

```bash
dotnet run --project Web/RagServer.Web.csproj
```

The API will be available at `http://localhost:5000` (or configured port).

### Production

Use the provided Docker Compose configuration:

```bash
docker-compose -f docker-compose.prod.yml up -d
```

## API Endpoints

### Search

**GET** `/api/search`

Search the knowledge base with optional filtering.

**Query Parameters:**
- `query` (required) - Search query text
- `limit` (optional, default: 10) - Maximum number of results
- `tag` (optional) - Filter by tag
- `pathPrefix` (optional) - Filter by path prefix

**Example:**
```bash
curl "http://localhost:5000/api/search?query=machine+learning&limit=5"
```

**Response:**
```json
{
  "query": "machine learning",
  "count": 5,
  "results": [
    {
      "path": "/docs/ml-guide.md",
      "heading": "Introduction",
      "content": "Machine learning is...",
      "score": 0.8542
    }
  ]
}
```

### List Documents

**GET** `/api/search/documents`

List all indexed documents.

**Example:**
```bash
curl "http://localhost:5000/api/search/documents"
```

**Response:**
```json
{
  "count": 42,
  "documents": [
    {
      "path": "/docs/ml-guide.md",
      "docType": "md",
      "chunks": 15,
      "indexedAt": "2024-12-17T10:30:00Z"
    }
  ]
}
```

### Delete Document

**DELETE** `/api/search/documents`

Delete a document from the knowledge base.

**Query Parameters:**
- `path` (required) - Path of document to delete

**Example:**
```bash
curl -X DELETE "http://localhost:5000/api/search/documents?path=/docs/old-file.md"
```

**Response:**
```json
{
  "deleted": true,
  "path": "/docs/old-file.md"
}
```

### Prune Missing

**POST** `/api/search/prune`

Remove documents whose source files no longer exist.

**Example:**
```bash
curl -X POST "http://localhost:5000/api/search/prune"
```

**Response:**
```json
{
  "pruned": 3
}
```

### Index

**POST** `/api/index`

Index a file or directory.

**Query Parameters:**
- `path` (required) - Path to index

**Example:**
```bash
curl -X POST "http://localhost:5000/api/index?path=/docs"
```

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

## Configuration

The Web API uses the same environment variables as the CLI and main server. See [Core Configuration](../Core/README.md#configuration) for details.

## CORS

CORS is enabled by default for all origins. For production, configure specific origins:

```csharp
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins("https://yourapp.com")
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});
```

## Swagger/OpenAPI

In development mode, Swagger UI is available at `/swagger`.

Access the interactive API documentation:
```
http://localhost:5000/swagger
```

## Error Handling

The API returns standard HTTP status codes:

- `200 OK` - Success
- `400 Bad Request` - Invalid input
- `404 Not Found` - Resource not found
- `500 Internal Server Error` - Server error

Error responses include details:

```json
{
  "error": "Query parameter is required"
}
```

## Performance Tips

1. **Connection Pooling**: Adjust `RAG_PG_MAX_POOL_SIZE` for high load
2. **Caching**: Enable embedding cache for repeated queries
3. **Rate Limiting**: Configure `RAG_MAX_CONCURRENT_EMBEDDINGS`
4. **Compression**: Enable response compression in production

## Security Considerations

1. **Authentication**: Add authentication middleware for production
2. **Rate Limiting**: Implement rate limiting to prevent abuse
3. **Input Validation**: Validate all user inputs
4. **HTTPS**: Use HTTPS in production
5. **CORS**: Restrict origins in production

## Examples

### JavaScript/TypeScript

```typescript
const response = await fetch('http://localhost:5000/api/search?query=test&limit=5');
const data = await response.json();
console.log(data.results);
```

### Python

```python
import requests

response = requests.get('http://localhost:5000/api/search', 
                       params={'query': 'test', 'limit': 5})
data = response.json()
print(data['results'])
```

### cURL

```bash
# Search
curl "http://localhost:5000/api/search?query=test"

# Index
curl -X POST "http://localhost:5000/api/index?path=/docs"

# List documents
curl "http://localhost:5000/api/search/documents"
```

## Monitoring

The API exposes metrics via the MetricsService:

- `rag_search_requests_total` - Total search requests
- `rag_search_duration_seconds` - Search duration histogram
- `rag_index_requests_total` - Total index operations
- `rag_index_duration_seconds` - Index duration histogram

Configure Prometheus scraping in `prometheus.yml`.

## See Also

- [Main README](../../README.md) - Project overview
- [CLI Documentation](../Cli/README.md) - Command-line interface
- [Client Library](../Client/README.md) - .NET SDK
- [Samples](../Samples/README.md) - Example applications
- [Production Deployment](../../docs/PRODUCTION_DEPLOYMENT.md) - Deployment guide