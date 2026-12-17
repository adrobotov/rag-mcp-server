using Microsoft.AspNetCore.Mvc;
using RagServer.Services;

namespace RagServer.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SearchController : ControllerBase
{
    private readonly SearchService _search;
    private readonly ILogger<SearchController> _logger;

    public SearchController(SearchService search, ILogger<SearchController> logger)
    {
        _search = search;
        _logger = logger;
    }

    /// <summary>
    /// Search the knowledge base
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Search(
        [FromQuery] string query,
        [FromQuery] int limit = 10,
        [FromQuery] string? tag = null,
        [FromQuery] string? pathPrefix = null,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(query))
            return BadRequest(new { error = "Query parameter is required" });

        try
        {
            SearchFilter? filter = null;
            if (!string.IsNullOrWhiteSpace(tag) || !string.IsNullOrWhiteSpace(pathPrefix))
            {
                filter = new SearchFilter
                {
                    Tag = tag,
                    PathPrefix = pathPrefix
                };
            }

            var hits = await _search.SearchAsync(query, limit, ct, filter);

            return Ok(new
            {
                query,
                count = hits.Count,
                results = hits.Select(h => new
                {
                    path = h.Path,
                    heading = h.Heading,
                    content = h.Content,
                    score = h.Score
                })
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Search failed");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>
    /// List all indexed documents
    /// </summary>
    [HttpGet("documents")]
    public async Task<IActionResult> ListDocuments(CancellationToken ct)
    {
        try
        {
            var documents = await _search.ListDocumentsAsync(ct);
            return Ok(new
            {
                count = documents.Count,
                documents = documents.Select(d => new
                {
                    path = d.Path,
                    docType = d.DocType,
                    chunks = d.Chunks,
                    indexedAt = d.IndexedAt
                })
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "List documents failed");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Delete a document
    /// </summary>
    [HttpDelete("documents")]
    public async Task<IActionResult> DeleteDocument([FromQuery] string path, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(path))
            return BadRequest(new { error = "Path parameter is required" });

        try
        {
            var deleted = await _search.DeleteDocumentAsync(path, ct);
            return Ok(new { deleted, path });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Delete document failed");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Prune missing documents
    /// </summary>
    [HttpPost("prune")]
    public async Task<IActionResult> PruneMissing(CancellationToken ct)
    {
        try
        {
            var pruned = await _search.PruneMissingAsync(ct);
            return Ok(new { pruned });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Prune missing failed");
            return StatusCode(500, new { error = ex.Message });
        }
    }
}