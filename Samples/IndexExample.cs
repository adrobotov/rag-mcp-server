using RagServer.Client;

// Example: Indexing documents
Console.WriteLine("=== RAG MCP Server - Indexing Example ===");
Console.WriteLine();

var baseUrl = Environment.GetEnvironmentVariable("RAG_SERVER_URL") ?? "http://localhost:5000";

using var client = new RagClient(baseUrl);

try
{
    // Example: Index a directory
    Console.WriteLine("Example: Index a directory");
    Console.WriteLine("---------------------------");
    
    var indexPath = args.Length > 0 ? args[0] : @"C:\docs";
    Console.WriteLine($"Indexing path: {indexPath}");
    
    var indexResult = await client.IndexAsync(indexPath);
    
    Console.WriteLine($"Results:");
    Console.WriteLine($"  Indexed: {indexResult.Indexed}");
    Console.WriteLine($"  Updated: {indexResult.Updated}");
    Console.WriteLine($"  Skipped: {indexResult.Skipped}");
    Console.WriteLine($"  Failed: {indexResult.Failed}");
    
    if (indexResult.Errors.Count > 0)
    {
        Console.WriteLine($"  Errors:");
        foreach (var error in indexResult.Errors.Take(5))
        {
            Console.WriteLine($"    - {error}");
        }
    }
    
    Console.WriteLine();
    Console.WriteLine("✓ Indexing completed!");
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