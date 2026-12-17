using Microsoft.AspNetCore.Mvc;
using RagServer.Services;

namespace RagServer.Web.Controllers;

[ApiController]
[Route("api/[controller]")]
public class IndexController : ControllerBase
{
    private readonly IndexerService _indexer;
    private readonly ILogger<IndexController> _logger;

    public IndexController(IndexerService indexer, ILogger<IndexController> logger)
    {
        _indexer = indexer;
        _logger = logger;
    }

    /// <summary>
    /// Index a file or directory
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Index([FromQuery] string path, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(path))
            return BadRequest(new { error = "Path parameter is required" });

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