using Microsoft.Extensions.Logging;
using RagServer.Data;

namespace RagServer.Services;

/// <summary>
/// Creates the pgvector schema once per process, using the embedding width reported by the model.
/// </summary>
public sealed class RagSchemaInitializer
{
    private readonly RagDatabase _database;
    private readonly EmbeddingService _embeddings;
    private readonly ILogger<RagSchemaInitializer> _logger;
    private Task? _initialization;

    public RagSchemaInitializer(RagDatabase database, EmbeddingService embeddings, ILogger<RagSchemaInitializer> logger)
    {
        _database = database;
        _embeddings = embeddings;
        _logger = logger;
    }

    public Task EnsureAsync(CancellationToken ct) => _initialization ??= InitializeAsync(ct);

    private async Task InitializeAsync(CancellationToken ct)
    {
        var dimensions = await _embeddings.GetDimensionsAsync(ct);
        _logger.LogInformation("Using embedding model {Model} with {Dimensions} dimensions",
            _embeddings.Model, dimensions);

        await _database.EnsureSchemaAsync(_embeddings.Model, dimensions, ct);
    }
}