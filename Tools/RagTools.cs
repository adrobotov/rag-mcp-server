using System.ComponentModel;
using System.Text.Json;
using ModelContextProtocol.Server;
using RagServer.Services;

namespace RagServer.Tools;

/// <summary>
/// MCP tools that expose the local knowledge base to an agent.
/// </summary>
[McpServerToolType]
internal sealed class RagTools
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
    };

    private readonly IndexerService _indexer;
    private readonly SearchService _search;

    public RagTools(IndexerService indexer, SearchService search)
    {
        _indexer = indexer;
        _search = search;
    }

    [McpServerTool(Name = "search_knowledge_base")]
    [Description("Semantic + keyword search over the local knowledge base of Markdown and PDF files. " +
                 "Returns the most relevant fragments together with the source file and heading, so answers can be cited.")]
    public async Task<string> SearchAsync(
        [Description("Search query in natural language")] string query,
        [Description("Maximum number of fragments to return")] int limit = 8,
        CancellationToken cancellationToken = default)
    {
        limit = Math.Clamp(limit, 1, 50);
        var hits = await _search.SearchAsync(query, limit, cancellationToken);

        if (hits.Count == 0)
            return "No matching fragments found. The knowledge base may be empty — call index_path first.";

        return JsonSerializer.Serialize(hits, JsonOptions);
    }

    [McpServerTool(Name = "index_path")]
    [Description("Indexes a file or a folder (Markdown and PDF) into the knowledge base. " +
                 "Repeated calls only re-index files whose content changed.")]
    public async Task<string> IndexPathAsync(
        [Description("Absolute path to a file or folder")] string path,
        CancellationToken cancellationToken = default)
    {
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
        var deleted = await _search.DeleteDocumentAsync(path, cancellationToken);
        return deleted
            ? $"Deleted {path} from the knowledge base."
            : $"No indexed document found at {path}.";
    }
}