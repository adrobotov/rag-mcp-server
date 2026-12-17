using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RagServer.Cli;
using RagServer.Configuration;
using RagServer.Data;
using RagServer.Services;

var options = RagOptions.FromEnvironment();

// Handle version flag
if (args.Length > 0 && (args[0] == "--version" || args[0] == "-v" || args[0] == "-version"))
{
    var version = typeof(InteractiveCli).Assembly.GetName().Version?.ToString() ?? "0.1.0";
    Console.WriteLine($"RAG MCP Server CLI version {version}");
    return 0;
}

var builder = Host.CreateApplicationBuilder(args);

// Configure logging to stderr
builder.Logging.AddConsole(o => o.LogToStandardErrorThreshold = LogLevel.Trace);

// Register services
builder.Services.AddSingleton(options);
builder.Services.AddSingleton<RagDatabase>();
builder.Services.AddSingleton<EmbeddingService>();
builder.Services.AddSingleton<RagSchemaInitializer>();
builder.Services.AddSingleton<MetricsService>();
builder.Services.AddSingleton<IndexerService>();
builder.Services.AddSingleton<SearchService>();

// Build host
using var host = builder.Build();

// Check for command-line mode
if (args.Length > 0)
{
    // Run in command mode (same as main MCPserver)
    await RunCommandModeAsync(host, args);
    return 0;
}

// Run interactive CLI
using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (s, e) =>
{
    e.Cancel = true;
    cts.Cancel();
};

var search = host.Services.GetRequiredService<SearchService>();
var indexer = host.Services.GetRequiredService<IndexerService>();

using var cli = new InteractiveCli(search, indexer, options);
await cli.RunAsync(cts.Token);

return 0;

static async Task RunCommandModeAsync(IHost host, string[] args)
{
    var search = host.Services.GetRequiredService<SearchService>();

    switch (args[0])
    {
        case "--index" when args.Length > 1:
            var indexer = host.Services.GetRequiredService<IndexerService>();
            var report = await indexer.IndexAsync(args[1], CancellationToken.None);
            Console.WriteLine($"indexed={report.Indexed} updated={report.Updated} skipped={report.Skipped} failed={report.Failed}");
            foreach (var error in report.Errors)
                Console.WriteLine($"  {error}");
            break;

        case "--search" when args.Length > 1:
            var limit = args.Length > 2 && int.TryParse(args[2], out var l) ? l : 8;
            var hits = await search.SearchAsync(args[1], limit, CancellationToken.None);
            foreach (var hit in hits)
                Console.WriteLine($"[{hit.Score:F4}] {hit.Path} :: {hit.Heading}\n{hit.Content}\n");
            break;

        case "--list":
            var documents = await search.ListDocumentsAsync(CancellationToken.None);
            foreach (var doc in documents)
                Console.WriteLine($"{doc.Path} ({doc.DocType}, {doc.Chunks} chunks, {doc.IndexedAt:u})");
            break;

        case "--delete" when args.Length > 1:
            var deleted = await search.DeleteDocumentAsync(args[1], CancellationToken.None);
            Console.WriteLine(deleted
                ? $"Deleted {Path.GetFullPath(args[1])} from the knowledge base."
                : $"No indexed document found at {args[1]}.");
            break;

        case "--prune":
            var pruned = await search.PruneMissingAsync(CancellationToken.None);
            Console.WriteLine($"pruned={pruned}");
            break;

        case "--health":
            var database = host.Services.GetRequiredService<RagDatabase>();
            var embeddings = host.Services.GetRequiredService<EmbeddingService>();
            
            Console.WriteLine("Checking PostgreSQL connection...");
            try
            {
                await using var connection = await database.DataSource.OpenConnectionAsync(CancellationToken.None);
                await using var command = new Npgsql.NpgsqlCommand("SELECT 1", connection);
                await command.ExecuteScalarAsync(CancellationToken.None);
                Console.WriteLine("✓ PostgreSQL: OK");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ PostgreSQL: FAILED - {ex.Message}");
                Environment.ExitCode = 1;
                return;
            }

            Console.WriteLine("Checking Ollama connection...");
            try
            {
                var dimensions = await embeddings.GetDimensionsAsync(CancellationToken.None);
                Console.WriteLine($"✓ Ollama: OK (model: {embeddings.Model}, dimensions: {dimensions})");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"✗ Ollama: FAILED - {ex.Message}");
                Environment.ExitCode = 1;
                return;
            }

            Console.WriteLine("\nAll services healthy!");
            break;

        default:
            Console.Error.WriteLine("Usage: RagServer.Cli [--index <path> | --search <query> [limit] | --list | --delete <path> | --prune | --health]");
            Console.Error.WriteLine("       RagServer.Cli  (interactive mode)");
            Environment.ExitCode = 2;
            break;
    }
}