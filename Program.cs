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
builder.Services.AddSingleton<IndexerService>();
builder.Services.AddSingleton<SearchService>();

builder.Services
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithTools<RagTools>();

// Command line helpers for manual checks: --index <path>, --search <query>, --list.
if (args.Length > 0 && args[0] is "--index" or "--search" or "--list")
{
    using var host = builder.Build();
    var search = host.Services.GetRequiredService<SearchService>();

    switch (args[0])
    {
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

        default:
            Console.Error.WriteLine("Usage: --index <path> | --search <query> [limit] | --list");
            return 2;
    }
}

await builder.Build().RunAsync();
return 0;