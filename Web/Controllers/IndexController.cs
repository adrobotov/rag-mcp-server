using RagServer.Configuration;
using RagServer.Tools;
using Microsoft.AspNetCore.Mvc;
using RagServer.Services;

namespace RagServer.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public class IndexController : ControllerBase
{
    private readonly IndexerService _indexer;
    private readonly ILogger<IndexController> _logger;
    private readonly RagOptions _options;

    public IndexController(IndexerService indexer, ILogger<IndexController> logger, RagOptions options)
    {
        _indexer = indexer;
        _logger = logger;
        _options = options;
    }

    /// <summary>
    /// Index a file or directory
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Index([FromQuery] string path, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(path))
            return BadRequest(new { error = "Path parameter is required" });

        if (!RagTools.IsAllowedPath(_options.AllowedRoots, path))
            return StatusCode(403, new { error = "Path is outside the allowed roots" });

        try
        {
            var report = await _indexer.IndexAsync(path, ct);
            return Ok(new
            {
                indexed = report.Indexed,
                updated = report.Updated,
                skipped = report.Skipped,
                failed = report.Failed,
                errors = report.Errors
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Indexing failed");
            return StatusCode(500, new { error = ex.Message });
        }
    }
}
