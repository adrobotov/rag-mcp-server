using Microsoft.Extensions.Logging;
using RagServer.Data;

namespace RagServer.Services;

/// <summary>
/// Creates the pgvector schema once per process, using the embedding width reported by the model.
/// A failed initialization is not cached: the next call retries, so a temporarily unavailable
/// Ollama does not poison the process.
/// </summary>
public sealed class RagSchemaInitializer
{
    private readonly RagDatabase _database;
    private readonly EmbeddingService _embeddings;
    private readonly ILogger<RagSchemaInitializer> _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private bool _ready;

    public RagSchemaInitializer(RagDatabase database, EmbeddingService embeddings, ILogger<RagSchemaInitializer> logger)
    {
        _database = database;
        _embeddings = embeddings;
        _logger = logger;
    }

    public async Task EnsureAsync(CancellationToken ct)
    {
        if (_ready)
            return;

        await _gate.WaitAsync(ct);
        try
        {
            if (_ready)
                return;

            var dimensions = await _embeddings.GetDimensionsAsync(ct);
            await _database.EnsureSchemaAsync(_embeddings.Model, dimensions, ct);

            _ready = true;
            _logger.LogInformation("Using embedding model {Model} with {Dimensions} dimensions",
                _embeddings.Model, dimensions);
        }
        finally
        {
            _gate.Release();
        }
    }
}
