using System.ComponentModel;
using ModelContextProtocol.Protocol;
using System.Text.Json;
using ModelContextProtocol.Server;
using RagServer.Configuration;
using RagServer.Services;

namespace RagServer.Tools;

/// <summary>
/// MCP tools that expose the local knowledge base to an agent.
/// Paths are checked against RagOptions.AllowedRoots when it is configured,
/// so a client cannot read or delete files outside the agreed knowledge base.
/// </summary>
[McpServerToolType]
public sealed class RagTools
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    private readonly IndexerService _indexer;
    private readonly SearchService _search;
    private readonly RagOptions _options;
    private readonly FileWatcherService? _fileWatcher;

    public RagTools(IndexerService indexer, SearchService search, RagOptions options, FileWatcherService? fileWatcher = null)
    {
        _indexer = indexer;
        _search = search;
        _options = options;
        _fileWatcher = fileWatcher;
    }

    [McpServerTool(Name = "search_knowledge_base")]
    [Description("Semantic + keyword search over the local knowledge base of Markdown, PDF, DOCX, TXT, and HTML files. " +
                 "Returns the most relevant fragments together with the source file and heading, so answers can be cited. " +
                 "Optionally filter by tag, date range, or path prefix.")]
    public async Task<CallToolResult> SearchAsync(
        [Description("Search query in natural language")] string query,
        [Description("Maximum number of fragments to return")] int limit = 8,
        [Description("Optional JSON filter object with fields: tag, dateFrom, dateTo, pathPrefix")] string? filterJson = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return SearchResult("Error: 'query' must not be empty.");
        }

        limit = Math.Clamp(limit, 1, 50);

        SearchFilter? filter = null;
        if (!string.IsNullOrWhiteSpace(filterJson))
        {
            var parseError = false;
            string? errorMessage = null;
            try
            {
                filter = JsonSerializer.Deserialize<SearchFilter>(filterJson, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
            }
            catch (Exception ex)
            {
                parseError = true;
                errorMessage = ex.Message;
            }

            if (parseError)
            {
                return SearchResult($"Error: Invalid filter JSON: {errorMessage}");
            }
        }

        var hits = await _search.SearchAsync(query, limit, cancellationToken, filter);

        if (hits.Count == 0)
        {
            return SearchResult("No matching fragments found. The knowledge base may be empty — call index_path first.");
        }

        return new CallToolResult
        {
            Content = hits.Select(hit => (ContentBlock)new TextContentBlock
            {
                Text = JsonSerializer.Serialize(hit, JsonOptions),
            }).ToList(),
        };
    }

    private static CallToolResult SearchResult(string text) =>
        new() { Content = [new TextContentBlock { Text = text }] };

    [McpServerTool(Name = "index_path")]
    [Description("Indexes a file or a folder (Markdown, PDF, DOCX, TXT, HTML) into the knowledge base. " +
                 "Repeated calls only re-index files whose content changed.")]
    public async Task<string> IndexPathAsync(
        [Description("Absolute path to a file or folder")] string path,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(path))
            return "Error: 'path' must not be empty.";

        if (!IsPathAllowed(path))
            return PathNotAllowedMessage(path);

        var report = await _indexer.IndexAsync(path, cancellationToken);
        return JsonSerializer.Serialize(report, JsonOptions);
    }

    [McpServerTool(Name = "list_documents")]
    [Description("Lists indexed documents with their chunk counts and indexing time.")]
    public async Task<string> ListDocumentsAsync(CancellationToken cancellationToken = default)
    {
        var documents = await _search.ListDocumentsAsync(cancellationToken);
        return documents.Count == 0
            ? "The knowledge base is empty."
            : JsonSerializer.Serialize(documents, JsonOptions);
    }

    [McpServerTool(Name = "delete_document")]
    [Description("Removes a document and all of its fragments from the knowledge base.")]
    public async Task<string> DeleteDocumentAsync(
        [Description("Absolute path of the indexed document")] string path,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(path))
            return "Error: 'path' must not be empty.";

        if (!IsPathAllowed(path))
            return PathNotAllowedMessage(path);

        var deleted = await _search.DeleteDocumentAsync(path, cancellationToken);
        return deleted
            ? $"Deleted {path} from the knowledge base."
            : $"No indexed document found at {path}.";
    }

    [McpServerTool(Name = "prune_missing")]
    [Description("Removes knowledge base entries whose source file no longer exists on disk " +
                 "(after files were renamed or deleted outside the server). Returns the number of pruned documents.")]
    public async Task<string> PruneMissingAsync(CancellationToken cancellationToken = default)
    {
        var pruned = await _search.PruneMissingAsync(cancellationToken);
        return pruned == 0
            ? "Nothing to prune: every indexed file still exists."
            : $"Pruned {pruned} document(s) whose source files are missing.";
    }

    private bool IsPathAllowed(string path) => IsAllowedPath(_options.AllowedRoots, path);

    /// <summary>
    /// An empty root list means no restriction. Restricted paths must stay inside
    /// an allowed root and cannot traverse symbolic links or junctions.
    /// </summary>
    public static bool IsAllowedPath(IReadOnlyList<string> allowedRoots, string path)
    {
        if (allowedRoots.Count == 0)
            return true;

        if (string.IsNullOrWhiteSpace(path))
            return false;

        var comparison = OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;

        try
        {
            var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
            if (!allowedRoots.Any(root =>
                full.Equals(root, comparison) ||
                full.StartsWith(Path.EndsInDirectorySeparator(root) ? root : root + Path.DirectorySeparatorChar, comparison)))
                return false;

            for (string? component = full; component is not null; component = Path.GetDirectoryName(component))
            {
                try
                {
                    if ((File.GetAttributes(component) & FileAttributes.ReparsePoint) != 0)
                        return false;
                }
                catch (FileNotFoundException) { }
                catch (DirectoryNotFoundException) { }
            }

            return true;
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static string PathNotAllowedMessage(string path)
        => $"Path '{path}' is outside the allowed roots configured via RAG_ALLOWED_ROOTS.";

    [McpServerTool(Name = "watch_directory")]
    [Description("Starts watching a directory for file changes and automatically re-indexes them. " +
                 "Only works if RAG_WATCH_ENABLED is true.")]
    public string WatchDirectory([Description("Absolute path to a directory")] string path)
    {
        if (_fileWatcher is null)
            return "Error: File watching is not enabled (RAG_WATCH_ENABLED=false).";

        if (string.IsNullOrWhiteSpace(path))
            return "Error: 'path' must not be empty.";

        if (!IsPathAllowed(path))
            return PathNotAllowedMessage(path);

        try
        {
            _fileWatcher.Watch(path);
            return $"Started watching directory: {path}";
        }
        catch (Exception ex)
        {
            return $"Error watching directory: {ex.Message}";
        }
    }
}