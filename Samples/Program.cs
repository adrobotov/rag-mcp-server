using RagServer.Client;

namespace RagServer.Samples;

public class Program
{
    public static async Task Main(string[] args)
    {
        // Example: Basic search
        Console.WriteLine("=== RAG MCP Server Client Example ===");
        Console.WriteLine();

        // Note: This example assumes a RAG server is running at http://localhost:5000
        // Update the URL to match your server configuration
        var baseUrl = Environment.GetEnvironmentVariable("RAG_SERVER_URL") ?? "http://localhost:5000";

        using var client = new RagClient(baseUrl);

        try
        {
            // Example 1: Simple search
            Console.WriteLine("Example 1: Simple search");
            Console.WriteLine("------------------------");
            var searchResults = await client.SearchAsync("What is RAG?", limit: 5);
            Console.WriteLine($"Found {searchResults.Count} results for query: {searchResults.Query}");
            foreach (var result in searchResults.Results)
            {
                Console.WriteLine($"  [{result.Score:F4}] {result.Path}");
                if (!string.IsNullOrEmpty(result.Heading))
                    Console.WriteLine($"         Heading: {result.Heading}");
                Console.WriteLine($"         Content: {result.Content[..Math.Min(100, result.Content.Length)]}...");
                Console.WriteLine();
            }
            Console.WriteLine();

            // Example 2: List documents
            Console.WriteLine("Example 2: List indexed documents");
            Console.WriteLine("--------------------------------");
            var documents = await client.ListDocumentsAsync();
            Console.WriteLine($"Total documents: {documents.Count}");
            foreach (var doc in documents.Documents.Take(5))
            {
                Console.WriteLine($"  {doc.Path}");
                Console.WriteLine($"    Type: {doc.DocType}, Chunks: {doc.Chunks}, Indexed: {doc.IndexedAt:u}");
            }
            Console.WriteLine();

            // Example 3: Search with filters
            Console.WriteLine("Example 3: Search with path prefix filter");
            Console.WriteLine("----------------------------------------");
            var filteredResults = await client.SearchAsync(
                query: "documentation",
                limit: 3,
                pathPrefix: "/docs");
            Console.WriteLine($"Found {filteredResults.Count} results in /docs path");
            Console.WriteLine();

            // Example 4: Using extension methods
            Console.WriteLine("Example 4: Using extension methods");
            Console.WriteLine("----------------------------------");
            var contentOnly = await client.SearchContentAsync("example query", limit: 3);
            Console.WriteLine($"Retrieved {contentOnly.Count()} content pieces");
            Console.WriteLine();

            Console.WriteLine("✓ Example completed successfully!");
        }
        catch (HttpRequestException ex)
        {
            Console.WriteLine($"✗ HTTP Error: {ex.Message}");
            Console.WriteLine("Make sure the RAG server is running and accessible at: " + baseUrl);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ Error: {ex.Message}");
        }

        Console.WriteLine();
        Console.WriteLine("Press any key to exit...");
        Console.ReadKey();
    }
}