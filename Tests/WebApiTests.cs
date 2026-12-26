using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using RagServer.Configuration;
using RagServer.Services;
using RagServer.Tools;
using RagServer.Web.Controllers;
using Xunit;

namespace RagServer.Tests;

/// <summary>
/// Unit tests for Web API controller validation logic.
/// Note: Services are sealed, so we test validation paths that don't require service calls.
/// Full integration tests are in WebApiIntegrationTests.cs.
/// </summary>
public class WebApiTests
{
    private readonly RagOptions _options;
    private readonly RagOptions _optionsWithRoots;

    public WebApiTests()
    {
        _options = new RagOptions
        {
            ConnectionString = "Host=localhost",
            OllamaUrl = "http://localhost:11434",
            EmbeddingModel = "test-model",
            AllowedRoots = []
        };

        _optionsWithRoots = new RagOptions
        {
            ConnectionString = "Host=localhost",
            OllamaUrl = "http://localhost:11434",
            EmbeddingModel = "test-model",
            AllowedRoots = ["/allowed/path"]
        };
    }

    // ===== SearchController Validation Tests =====

    [Fact]
    public async Task SearchController_Search_EmptyQuery_ReturnsBadRequest()
    {
        var controller = CreateSearchController(_options);

        var result = await controller.Search("", 10, null, null, default);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task SearchController_Search_NullQuery_ReturnsBadRequest()
    {
        var controller = CreateSearchController(_options);

        var result = await controller.Search(null!, 10, null, null, default);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task SearchController_Search_WhitespaceQuery_ReturnsBadRequest()
    {
        var controller = CreateSearchController(_options);

        var result = await controller.Search("   ", 10, null, null, default);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task SearchController_DeleteDocument_EmptyPath_ReturnsBadRequest()
    {
        var controller = CreateSearchController(_options);

        var result = await controller.DeleteDocument("", default);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task SearchController_DeleteDocument_NullPath_ReturnsBadRequest()
    {
        var controller = CreateSearchController(_options);

        var result = await controller.DeleteDocument(null!, default);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task SearchController_DeleteDocument_PathOutsideAllowedRoots_Returns403()
    {
        var controller = CreateSearchController(_optionsWithRoots);

        var result = await controller.DeleteDocument("/not/allowed/path", default);

        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(403, objectResult.StatusCode);
    }

    [Fact]
    public async Task SearchController_Prune_WithAllowedRoots_ReturnsConflict()
    {
        var controller = CreateSearchController(_optionsWithRoots);

        var result = await controller.PruneMissing(default);

        var conflictResult = Assert.IsType<ConflictObjectResult>(result);
        Assert.Equal(409, conflictResult.StatusCode);
    }

    // ===== IndexController Validation Tests =====

    [Fact]
    public async Task IndexController_Index_EmptyPath_ReturnsBadRequest()
    {
        var controller = CreateIndexController(_options);

        var result = await controller.Index("", default);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task IndexController_Index_NullPath_ReturnsBadRequest()
    {
        var controller = CreateIndexController(_options);

        var result = await controller.Index(null!, default);

        Assert.IsType<BadRequestObjectResult>(result);
    }

    [Fact]
    public async Task IndexController_Index_PathOutsideAllowedRoots_Returns403()
    {
        var controller = CreateIndexController(_optionsWithRoots);

        var result = await controller.Index("/not/allowed/path", default);

        var objectResult = Assert.IsType<ObjectResult>(result);
        Assert.Equal(403, objectResult.StatusCode);
    }

    // ===== Helper Methods =====

    private SearchController CreateSearchController(RagOptions options)
    {
        // Create controller with null service - validation happens before service call
        return new SearchController(null!, NullLogger<SearchController>.Instance, options);
    }

    private IndexController CreateIndexController(RagOptions options)
    {
        // Create controller with null service - validation happens before service call
        return new IndexController(null!, NullLogger<IndexController>.Instance, options);
    }
}