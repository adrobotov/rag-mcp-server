# RAG MCP Server - Sample Applications

This directory contains sample applications demonstrating how to use the RAG MCP Server client library.

## Prerequisites

1. A running RAG MCP Server instance (Web API)
2. .NET 10 SDK

## Setup

1. Start the RAG Server Web API:
```bash
dotnet run --project Web\RagServer.Web.csproj
```

2. Set the server URL (optional, defaults to http://localhost:5000):
```bash
# PowerShell
$env:RAG_SERVER_URL="http://localhost:5000"

# Bash/CMD
export RAG_SERVER_URL=http://localhost:5000
```

## Running Samples

### Basic Search Example

```bash
dotnet run --project Samples\RagServer.Samples.csproj
```

This will:
- Perform a simple search
- List indexed documents
- Demonstrate filtering
- Show extension method usage

### Indexing Example

```bash
dotnet run --project Samples\RagServer.Samples.csproj -- "C:\path\to\docs"
```

This will:
- Index a directory of documents
- Show indexing statistics
- Report any errors

## Client Library Usage

### Basic Usage

```csharp
using RagServer.Client;

using var client = new RagClient("http://localhost:5000");

// Search
var results = await client.SearchAsync("your query", limit: 10);
foreach (var result in results.Results)
{
    Console.WriteLine($"{result.Path}: {result.Content}");
}

// List documents
var documents = await client.ListDocumentsAsync();

// Index a path
var indexResult = await client.IndexAsync(@"C:\docs");

// Delete a document
await client.DeleteDocumentAsync(@"C:\docs\file.md");

// Prune missing documents
var pruned = await client.PruneMissingAsync();
```

### Advanced Usage with Extensions

```csharp
using RagServer.Client;

using var client = new RagClient("http://localhost:5000");

// Get only content
var content = await client.SearchContentAsync("query", limit: 5);

// Get only paths
var paths = await client.SearchPathsAsync("query", limit: 5);

// Filter by score
var highScoreResults = await client.SearchByScoreAsync("query", minScore: 0.8);

// Index multiple paths
var paths = new[] { @"C:\docs1", @"C:\docs2" };
var summary = await client.IndexMultipleAsync(paths);
Console.WriteLine($"Total: {summary.Total}, Failed: {summary.Failed}");
```

## API Endpoints

The client library wraps the following Web API endpoints:

- `GET /api/search` - Search the knowledge base
- `GET /api/search/documents` - List indexed documents
- `DELETE /api/search/documents` - Delete a document
- `POST /api/search/prune` - Prune missing documents
- `POST /api/index` - Index a file or directory

## Troubleshooting

### Connection Refused

If you get a connection error, make sure:
1. The Web API is running
2. The URL is correct
3. Firewall allows the connection

### 404 Not Found

If you get 404 errors:
1. Check that the Web API routes are correct
2. Verify the base URL doesn't have a trailing slash
3. Check the API is accessible in a browser

### Empty Results

If search returns no results:
1. Index some documents first using the indexing example
2. Check that documents were indexed successfully
3. Verify the search query matches indexed content