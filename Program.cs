using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using RagServer.Configuration;
using RagServer.Data;
using RagServer.Services;
using RagServer.Tools;

var options = RagOptions.FromEnvironment();

var builder = Host.CreateApplicationBuilder(args);

// stdout carries the MCP protocol, so every log line must go to stderr.
builder.Logging.AddConsole(o => o.LogToStandardErrorThreshold = LogLevel.Trace);

builder.Services.AddSingleton(options);
builder.Services.AddSingleton<RagDatabase>();
builder.Services.AddSingleton<EmbeddingService>();
builder.Services.AddSingleton<RagSchemaInitializer>();
builder.Services.AddSingleton<MetricsService>();
builder.Services.AddSingleton<IndexerService>();
builder.Services.AddSingleton<SearchService>();

// FileWatcherService is registered only when watching is enabled, so the DI
// container never has to deal with a nullable service registration.
if (options.WatchEnabled)
{
    builder.Services.AddSingleton(sp => new FileWatcherService(
        sp.GetRequiredService<IndexerService>(),
        options,
        sp.GetRequiredService<ILogger<FileWatcherService>>()));
}

// RagDatabase and EmbeddingService implement IDisposable/IAsyncDisposable,
// which the DI container will dispose on shutdown.
builder.Services
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithTools<RagTools>();

// Command line helpers for manual checks: --index, --search, --list, --delete, --prune, --health, --version.
if (args.Length > 0 && args[0] is "--version" or "-v" or "-version")
{
    var version = typeof(RagTools).Assembly.GetName().Version?.ToString() ?? "0.1.0";
    Console.WriteLine($"RAG MCP Server version {version}");
    return 0;
}

if (args.Length > 0 && args[0] is "--index" or "--search" or "--list" or "--delete" or "--prune" or "--health")
{
    using var host = builder.Build();
    var search = host.Services.GetRequiredService<SearchService>();

    switch (args[0])
    {
        case "--index" when args.Length > 1 && !RagTools.IsAllowedPath(options.AllowedRoots, args[1]):
            Console.Error.WriteLine($"Path '{args[1]}' is outside the allowed roots configured via RAG_ALLOWED_ROOTS.");
            return 3;

        case "--index" when args.Length > 1:
            var report = await host.Services.GetRequiredService<IndexerService>().IndexAsync(args[1], CancellationToken.None);
            Console.WriteLine($"indexed={report.Indexed} updated={report.Updated} skipped={report.Skipped} failed={report.Failed}");
            foreach (var error in report.Errors)
                Console.WriteLine($"  {error}");
            return report.Failed == 0 ? 0 : 1;

        case "--search" when args.Length > 1:
            var limit = args.Length > 2 && int.TryParse(args[2], out var parsed) ? parsed : 8;
            var hits = await search.SearchAsync(args[1], limit, CancellationToken.None);
            foreach (var hit in hits)
                Console.WriteLine($"[{hit.Score:F4}] {hit.Path} :: {hit.Heading}\n{hit.Content}\n");
            return 0;

        case "--list":
            var documents = await search.ListDocumentsAsync(CancellationToken.None);
            foreach (var document in documents)
                Console.WriteLine($"{document.Path} ({document.DocType}, {document.Chunks} chunks, {document.IndexedAt:u})");
            return 0;

        case "--delete" when args.Length > 1 && !RagTools.IsAllowedPath(options.AllowedRoots, args[1]):
            Console.Error.WriteLine($"Path '{args[1]}' is outside the allowed roots configured via RAG_ALLOWED_ROOTS.");
            return 3;

        case "--delete" when args.Length > 1:
            var deleted = await search.DeleteDocumentAsync(args[1], CancellationToken.None);
            Console.WriteLine(deleted
                ? $"Deleted {Path.GetFullPath(args[1])} from the knowledge base."
                : $"No indexed document found at {args[1]}.");
            return deleted ? 0 : 1;

        case "--prune":
            var pruned = await search.PruneMissingAsync(CancellationToken.None);
            Console.WriteLine($"pruned={pruned}");
            return 0;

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
                return 1;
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
                return 1;
            }

            Console.WriteLine("\nAll services healthy!");
            return 0;

        default:
            Console.Error.WriteLine("Usage: --index <path> | --search <query> [limit] | --list | --delete <path> | --prune | --health");
            return 2;
    }
}

await builder.Build().RunAsync();
return 0;