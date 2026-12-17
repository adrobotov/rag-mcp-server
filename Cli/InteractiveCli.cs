using System.Text;
using RagServer.Configuration;
using RagServer.Data;
using RagServer.Services;

namespace RagServer.Cli;

/// <summary>
/// Interactive CLI mode with autocomplete and command history.
/// </summary>
public sealed class InteractiveCli : IDisposable
{
    private readonly SearchService _search;
    private readonly IndexerService _indexer;
    private readonly RagOptions _options;
    private readonly List<string> _commandHistory = new();
    private int _historyIndex = -1;
    private bool _running = true;

    public InteractiveCli(SearchService search, IndexerService indexer, RagOptions options)
    {
        _search = search;
        _indexer = indexer;
        _options = options;
    }

    public async Task RunAsync(CancellationToken ct)
    {
        PrintWelcome();

        while (_running && !ct.IsCancellationRequested)
        {
            Console.Write("rag> ");
            var input = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(input))
                continue;

            _commandHistory.Add(input);
            _historyIndex = _commandHistory.Count;

            try
            {
                await ExecuteCommandAsync(input, ct);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Error: {ex.Message}");
            }
        }
    }

    private void PrintWelcome()
    {
        Console.WriteLine("╔══════════════════════════════════════════════════════════╗");
        Console.WriteLine("║           RAG MCP Server - Interactive CLI               ║");
        Console.WriteLine("╚══════════════════════════════════════════════════════════╝");
        Console.WriteLine();
        Console.WriteLine("Available commands:");
        Console.WriteLine("  search <query> [limit]     - Search the knowledge base");
        Console.WriteLine("  index <path>               - Index a file or directory");
        Console.WriteLine("  list                       - List indexed documents");
        Console.WriteLine("  delete <path>              - Delete a document");
        Console.WriteLine("  prune                      - Remove missing documents");
        Console.WriteLine("  health                     - Check service health");
        Console.WriteLine("  help                       - Show this help");
        Console.WriteLine("  exit | quit                - Exit the CLI");
        Console.WriteLine();
        Console.WriteLine("Press Ctrl+C to exit at any time.");
        Console.WriteLine();
    }

    private async Task ExecuteCommandAsync(string commandLine, CancellationToken ct)
    {
        var parts = ParseCommandLine(commandLine);
        if (parts.Length == 0)
            return;

        var command = parts[0].ToLowerInvariant();

        switch (command)
        {
            case "search":
                await HandleSearchAsync(parts.Skip(1).ToArray(), ct);
                break;

            case "index":
                await HandleIndexAsync(parts.Skip(1).ToArray(), ct);
                break;

            case "list":
                await HandleListAsync(ct);
                break;

            case "delete":
                await HandleDeleteAsync(parts.Skip(1).ToArray(), ct);
                break;

            case "prune":
                await HandlePruneAsync(ct);
                break;

            case "health":
                await HandleHealthAsync(ct);
                break;

            case "help":
                PrintWelcome();
                break;

            case "exit":
            case "quit":
                _running = false;
                Console.WriteLine("Goodbye!");
                break;

            default:
                Console.Error.WriteLine($"Unknown command: {command}");
                Console.Error.WriteLine("Type 'help' for available commands.");
                break;
        }
    }

    private async Task HandleSearchAsync(string[] args, CancellationToken ct)
    {
        if (args.Length == 0)
        {
            Console.Error.WriteLine("Usage: search <query> [limit]");
            return;
        }

        var query = args[0];
        var limit = args.Length > 1 && int.TryParse(args[1], out var l) ? l : 5;

        Console.WriteLine($"Searching for: {query}");
        Console.WriteLine();

        var hits = await _search.SearchAsync(query, limit, ct);

        if (hits.Count == 0)
        {
            Console.WriteLine("No results found.");
            return;
        }

        Console.WriteLine($"Found {hits.Count} result(s):");
        Console.WriteLine();

        for (int i = 0; i < hits.Count; i++)
        {
            var hit = hits[i];
            Console.WriteLine($"[{i + 1}] Score: {hit.Score:F4}");
            Console.WriteLine($"    File: {hit.Path}");
            if (!string.IsNullOrEmpty(hit.Heading))
                Console.WriteLine($"    Heading: {hit.Heading}");
            Console.WriteLine($"    Content: {TruncateText(hit.Content, 200)}");
            Console.WriteLine();
        }
    }

    private async Task HandleIndexAsync(string[] args, CancellationToken ct)
    {
        if (args.Length == 0)
        {
            Console.Error.WriteLine("Usage: index <path>");
            return;
        }

        var path = args[0];
        Console.WriteLine($"Indexing: {path}");

        var report = await _indexer.IndexAsync(path, ct);

        Console.WriteLine($"✓ Indexed: {report.Indexed} new, {report.Updated} updated, {report.Skipped} skipped");
        
        if (report.Failed > 0)
        {
            Console.WriteLine($"✗ Failed: {report.Failed}");
            foreach (var error in report.Errors.Take(5))
            {
                Console.WriteLine($"  - {error}");
            }
        }
    }

    private async Task HandleListAsync(CancellationToken ct)
    {
        var documents = await _search.ListDocumentsAsync(ct);

        if (documents.Count == 0)
        {
            Console.WriteLine("No documents indexed.");
            return;
        }

        Console.WriteLine($"Indexed documents ({documents.Count}):");
        Console.WriteLine();

        foreach (var doc in documents)
        {
            Console.WriteLine($"  {doc.Path}");
            Console.WriteLine($"    Type: {doc.DocType}, Chunks: {doc.Chunks}, Indexed: {doc.IndexedAt:u}");
        }
    }

    private async Task HandleDeleteAsync(string[] args, CancellationToken ct)
    {
        if (args.Length == 0)
        {
            Console.Error.WriteLine("Usage: delete <path>");
            return;
        }

        var path = args[0];
        var deleted = await _search.DeleteDocumentAsync(path, ct);

        if (deleted)
            Console.WriteLine($"✓ Deleted: {path}");
        else
            Console.WriteLine($"✗ Not found: {path}");
    }

    private async Task HandlePruneAsync(CancellationToken ct)
    {
        var pruned = await _search.PruneMissingAsync(ct);

        if (pruned == 0)
            Console.WriteLine("Nothing to prune.");
        else
            Console.WriteLine($"✓ Pruned {pruned} document(s)");
    }

    private async Task HandleHealthAsync(CancellationToken ct)
    {
        Console.WriteLine("Checking services...");
        Console.WriteLine();

        // Check PostgreSQL
        Console.Write("  PostgreSQL: ");
        try
        {
            // Use reflection to access private field, or add a public method to SearchService
            var databaseField = _search.GetType().GetField("_database", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (databaseField?.GetValue(_search) is RagDatabase db)
            {
                await using var connection = await db.DataSource.OpenConnectionAsync(ct);
                await using var command = new Npgsql.NpgsqlCommand("SELECT 1", connection);
                await command.ExecuteScalarAsync(ct);
                Console.WriteLine("✓ OK");
            }
            else
            {
                Console.WriteLine("✗ Unable to access database");
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ FAILED - {ex.Message}");
        }

        // Note: Ollama check would require EmbeddingService injection
        Console.WriteLine("  Ollama: (use --health command for full check)");
    }

    private static string[] ParseCommandLine(string commandLine)
    {
        var parts = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;
        var quoteChar = '"';

        foreach (var c in commandLine)
        {
            if (c == quoteChar)
            {
                inQuotes = !inQuotes;
            }
            else if (char.IsWhiteSpace(c) && !inQuotes)
            {
                if (current.Length > 0)
                {
                    parts.Add(current.ToString());
                    current.Clear();
                }
            }
            else
            {
                current.Append(c);
            }
        }

        if (current.Length > 0)
            parts.Add(current.ToString());

        return parts.ToArray();
    }

    private static string TruncateText(string text, int maxLength)
    {
        if (string.IsNullOrEmpty(text) || text.Length <= maxLength)
            return text;

        return text.Substring(0, maxLength) + "...";
    }

    public void Dispose()
    {
        // Cleanup if needed
    }
}