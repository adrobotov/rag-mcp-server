# RAG MCP Server - Client Library

.NET client library for interacting with the RAG MCP Server Web API.

## Overview

The client library provides a strongly-typed .NET API for accessing the RAG knowledge base, enabling easy integration into .NET applications.

## Installation

### From Source

```xml
<ProjectReference Include="path/to/Client/RagServer.Client.csproj" />
```

### From NuGet (when published)

```xml
<PackageReference Include="RagServer.Client" Version="0.1.0" />
```

## Quick Start

```csharp
using RagServer.Client;

// Create client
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

## API Reference

### RagClient

Main client class for interacting with the RAG server.

#### Constructor

```csharp
public RagClient(string baseUrl)
```

**Parameters:**
- `baseUrl` - Base URL of the RAG server (e.g., "http://localhost:5000")

#### Methods

##### SearchAsync

Search the knowledge base.

```csharp
public async Task<SearchResponse> SearchAsync(
    string query,
    int limit = 10,
    string? tag = null,
    string? pathPrefix = null,
    CancellationToken cancellationToken = default)
```

**Parameters:**
- `query` - Search query text (required)
- `limit` - Maximum number of results (default: 10)
- `tag` - Filter by tag (optional)
- `pathPrefix` - Filter by path prefix (optional)
- `cancellationToken` - Cancellation token

**Returns:** `SearchResponse` containing results

**Example:**
```csharp
var results = await client.SearchAsync(
    query: "machine learning",
    limit: 5,
    tag: "tutorial");
```

##### ListDocumentsAsync

List all indexed documents.

```csharp
public async Task<ListDocumentsResponse> ListDocumentsAsync(
    CancellationToken cancellationToken = default)
```

**Returns:** `ListDocumentsResponse` containing document list

**Example:**
```csharp
var documents = await client.ListDocumentsAsync();
Console.WriteLine($"Total: {documents.Count} documents");
```

##### IndexAsync

Index a file or directory.

```csharp
public async Task<IndexResponse> IndexAsync(
    string path,
    CancellationToken cancellationToken = default)
```

**Parameters:**
- `path` - Path to index (required)
- `cancellationToken` - Cancellation token

**Returns:** `IndexResponse` with indexing statistics

**Example:**
```csharp
var result = await client.IndexAsync(@"C:\documents");
Console.WriteLine($"Indexed: {result.Indexed}, Failed: {result.Failed}");
```

##### DeleteDocumentAsync

Delete a document from the knowledge base.

```csharp
public async Task<DeleteDocumentResponse> DeleteDocumentAsync(
    string path,
    CancellationToken cancellationToken = default)
```

**Parameters:**
- `path` - Path of document to delete (required)
- `cancellationToken` - Cancellation token

**Returns:** `DeleteDocumentResponse` indicating success

**Example:**
```csharp
var result = await client.DeleteDocumentAsync(@"C:\docs\old-file.md");
if (result.Deleted)
{
    Console.WriteLine("Document deleted successfully");
}
```

##### PruneMissingAsync

Remove documents whose source files no longer exist.

```csharp
public async Task<PruneResponse> PruneMissingAsync(
    CancellationToken cancellationToken = default)
```

**Returns:** `PruneResponse` with count of pruned documents

**Example:**
```csharp
var result = await client.PruneMissingAsync();
Console.WriteLine($"Pruned {result.Pruned} documents");
```

## Extension Methods

The library provides convenient extension methods:

### SearchContentAsync

Get only the content of search results.

```csharp
public static async Task<IEnumerable<string>> SearchContentAsync(
    this RagClient client,
    string query,
    int limit = 10,
    CancellationToken cancellationToken = default)
```

**Example:**
```csharp
var contents = await client.SearchContentAsync("query", limit: 5);
foreach (var content in contents)
{
    Console.WriteLine(content);
}
```

### SearchPathsAsync

Get only the paths of search results.

```csharp
public static async Task<IEnumerable<string>> SearchPathsAsync(
    this RagClient client,
    string query,
    int limit = 10,
    CancellationToken cancellationToken = default)
```

**Example:**
```csharp
var paths = await client.SearchPathsAsync("query", limit: 5);
foreach (var path in paths.Distinct())
{
    Console.WriteLine(path);
}
```

### SearchByScoreAsync

Filter results by minimum score.

```csharp
public static async Task<IEnumerable<SearchResult>> SearchByScoreAsync(
    this RagClient client,
    string query,
    double minScore,
    int limit = 10,
    CancellationToken cancellationToken = default)
```

**Example:**
```csharp
var highScoreResults = await client.SearchByScoreAsync(
    query: "important topic",
    minScore: 0.8);
```

### IndexMultipleAsync

Index multiple paths sequentially.

```csharp
public static async Task<IndexSummary> IndexMultipleAsync(
    this RagClient client,
    IEnumerable<string> paths,
    CancellationToken cancellationToken = default)
```

**Example:**
```csharp
var paths = new[] { @"C:\docs1", @"C:\docs2", @"C:\docs3" };
var summary = await client.IndexMultipleAsync(paths);
Console.WriteLine($"Total: {summary.Total}, Failed: {summary.Failed}");
```

## Response Models

### SearchResponse

```csharp
public class SearchResponse
{
    public string Query { get; set; }
    public int Count { get; set; }
    public List<SearchResult> Results { get; set; }
}
```

### SearchResult

```csharp
public class SearchResult
{
    public string Path { get; set; }
    public string? Heading { get; set; }
    public string Content { get; set; }
    public double Score { get; set; }
}
```

### ListDocumentsResponse

```csharp
public class ListDocumentsResponse
{
    public int Count { get; set; }
    public List<DocumentInfo> Documents { get; set; }
}
```

### DocumentInfo

```csharp
public class DocumentInfo
{
    public string Path { get; set; }
    public string DocType { get; set; }
    public int Chunks { get; set; }
    public DateTime IndexedAt { get; set; }
}
```

### IndexResponse

```csharp
public class IndexResponse
{
    public int Indexed { get; set; }
    public int Updated { get; set; }
    public int Skipped { get; set; }
    public int Failed { get; set; }
    public List<string> Errors { get; set; }
}
```

### IndexSummary

```csharp
public class IndexSummary
{
    public int Indexed { get; set; }
    public int Updated { get; set; }
    public int Skipped { get; set; }
    public int Failed { get; set; }
    public List<string> Errors { get; set; }
    public int Total => Indexed + Updated + Skipped + Failed;
}
```

## Error Handling

The client throws exceptions for error conditions:

```csharp
try
{
    var results = await client.SearchAsync("query");
}
catch (HttpRequestException ex)
{
    // Network or HTTP error
    Console.WriteLine($"HTTP Error: {ex.Message}");
}
catch (Exception ex)
{
    // Other errors
    Console.WriteLine($"Error: {ex.Message}");
}
```

## Configuration

The client uses standard .NET HTTP client configuration:

```csharp
var client = new RagClient("http://localhost:5000");

// Access underlying HttpClient for custom configuration
// (You would need to expose it or use reflection)
```

## Thread Safety

The `RagClient` class is thread-safe and can be used from multiple threads concurrently.

## Disposal

Always dispose the client when done:

```csharp
using var client = new RagClient("http://localhost:5000");
// Use client...
// Automatically disposed
```

Or manually:

```csharp
var client = new RagClient("http://localhost:5000");
// Use client...
client.Dispose();
```

## Examples

### Basic Search Application

```csharp
using RagServer.Client;

class Program
{
    static async Task Main()
    {
        using var client = new RagClient("http://localhost:5000");
        
        Console.Write("Enter search query: ");
        var query = Console.ReadLine();
        
        var results = await client.SearchAsync(query!, limit: 10);
        
        Console.WriteLine($"\nFound {results.Count} results:");
        foreach (var result in results.Results)
        {
            Console.WriteLine($"\n[{result.Score:F4}] {result.Path}");
            if (!string.IsNullOrEmpty(result.Heading))
                Console.WriteLine($"Heading: {result.Heading}");
            Console.WriteLine($"Content: {result.Content}");
        }
    }
}
```

### Batch Indexing

```csharp
using RagServer.Client;

class Program
{
    static async Task Main()
    {
        using var client = new RagClient("http://localhost:5000");
        
        var paths = Directory.GetDirectories(@"C:\documents");
        
        foreach (var path in paths)
        {
            Console.WriteLine($"Indexing: {path}");
            var result = await client.IndexAsync(path);
            Console.WriteLine($"  Indexed: {result.Indexed}, Failed: {result.Failed}");
        }
    }
}
```

### Real-time Search

```csharp
using RagServer.Client;

class Program
{
    static async Task Main()
    {
        using var client = new RagClient("http://localhost:5000");
        
        while (true)
        {
            Console.Write("\nSearch (or 'quit' to exit): ");
            var query = Console.ReadLine();
            
            if (query?.ToLower() == "quit")
                break;
            
            var results = await client.SearchAsync(query!, limit: 5);
            DisplayResults(results);
        }
    }
    
    static void DisplayResults(SearchResponse results)
    {
        Console.WriteLine($"\nFound {results.Count} results:");
        foreach (var result in results.Results)
        {
            Console.WriteLine($"[{result.Score:F4}] {result.Path}");
        }
    }
}
```

## Troubleshooting

### Connection Refused

If you get connection errors:
1. Verify the Web API is running
2. Check the base URL is correct
3. Ensure firewall allows the connection

### Timeout Errors

If requests timeout:
1. Increase client timeout
2. Check network connectivity
3. Verify server is responding

### Authentication Errors

If authentication is required:
1. Configure authentication in Web API
2. Add authentication headers to client
3. Use appropriate credentials

## See Also

- [Main README](../../README.md) - Project overview
- [Web API](../Web/README.md) - REST API documentation
- [CLI](../Cli/README.md) - Command-line interface
- [Samples](../Samples/README.md) - Example applications