using Microsoft.Extensions.Logging;
using OllamaSharp;
using OllamaSharp.Models;
using RagServer.Configuration;

namespace RagServer.Services;

/// <summary>
/// Produces text embeddings with a local Ollama model.
/// </summary>
public sealed class EmbeddingService : IDisposable
{
    private const int BatchSize = 16;

    private readonly OllamaApiClient _client;
    private readonly RagOptions _options;
    private readonly ILogger<EmbeddingService> _logger;
    private readonly bool _useTaskPrefixes;

    public EmbeddingService(RagOptions options, ILogger<EmbeddingService> logger)
    {
        _options = options;
        _logger = logger;
        _client = new OllamaApiClient(new Uri(options.OllamaUrl), options.EmbeddingModel);

        // Nomic models are trained with task prefixes, other models ignore them.
        _useTaskPrefixes = options.EmbeddingModel.Contains("nomic", StringComparison.OrdinalIgnoreCase);
    }

    public string Model => _options.EmbeddingModel;

    /// <summary>Embedding width reported by the model.</summary>
    public async Task<int> GetDimensionsAsync(CancellationToken ct)
    {
        var probe = await EmbedAsync(["dimension probe"], ct);
        return probe[0].Length;
    }

    public Task<float[][]> EmbedDocumentsAsync(IReadOnlyList<string> texts, CancellationToken ct)
        => EmbedAsync(texts.Select(t => Prefix("search_document: ", t)).ToList(), ct);

    public async Task<float[]> EmbedQueryAsync(string query, CancellationToken ct)
    {
        var result = await EmbedAsync([Prefix("search_query: ", query)], ct);
        return result[0];
    }

    private string Prefix(string prefix, string text) => _useTaskPrefixes ? prefix + text : text;

    private async Task<float[][]> EmbedAsync(IReadOnlyList<string> texts, CancellationToken ct)
    {
        var results = new List<float[]>(texts.Count);

        foreach (var batch in texts.Chunk(BatchSize))
        {
            var response = await _client.EmbedAsync(new EmbedRequest
            {
                Model = _options.EmbeddingModel,
                Input = batch.ToList(),
            }, ct);

            if (response.Embeddings.Count != batch.Length)
            {
                throw new InvalidOperationException(
                    $"Ollama returned {response.Embeddings.Count} embeddings for a batch of {batch.Length}.");
            }

            results.AddRange(response.Embeddings);
        }

        _logger.LogDebug("Embedded {Count} text(s) with {Model}", texts.Count, _options.EmbeddingModel);
        return results.ToArray();
    }

    public void Dispose() => _client.Dispose();
}