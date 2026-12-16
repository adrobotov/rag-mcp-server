using Microsoft.Extensions.Logging;
using OllamaSharp;
using OllamaSharp.Models;
using RagServer.Configuration;

namespace RagServer.Services;

/// <summary>
/// Produces text embeddings with a local Ollama model.
/// Transient failures (Ollama restarting, connection resets, timeouts) are retried
/// with exponential backoff so indexing and searching survive brief outages.
/// Includes rate limiting to prevent overwhelming the Ollama server with parallel requests.
/// Includes LRU caching for frequently repeated queries.
/// </summary>
public sealed class EmbeddingService : IDisposable
{
    private const int BatchSize = 16;
    internal const int MaxAttempts = 4;
    private const int MaxConcurrentRequests = 3; // Limit parallel Ollama requests
    private const int DefaultCacheSize = 1000;
    private const long DefaultCacheMemoryBytes = 100 * 1024 * 1024; // 100MB

    private readonly OllamaApiClient _client;
    private readonly RagOptions _options;
    private readonly ILogger<EmbeddingService> _logger;
    private readonly bool _useTaskPrefixes;
    private readonly SemaphoreSlim _rateLimiter;
    private readonly EmbeddingCache _cache;

    public EmbeddingService(RagOptions options, ILogger<EmbeddingService> logger)
        : this(options, logger, DefaultCacheSize, DefaultCacheMemoryBytes)
    {
    }

    public EmbeddingService(RagOptions options, ILogger<EmbeddingService> logger, int cacheSize, long cacheMemoryBytes)
    {
        _options = options;
        _logger = logger;
        _client = new OllamaApiClient(new Uri(options.OllamaUrl), options.EmbeddingModel);
        _rateLimiter = new SemaphoreSlim(MaxConcurrentRequests, MaxConcurrentRequests);
        _cache = new EmbeddingCache(cacheSize, cacheMemoryBytes);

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
        // Check cache first
        var cacheKey = Prefix("search_query: ", query);
        if (_cache.TryGet(cacheKey, out var cachedEmbedding))
        {
            _logger.LogDebug("Cache hit for query embedding");
            return cachedEmbedding!;
        }

        var result = await EmbedAsync([cacheKey], ct);
        
        // Store in cache
        _cache.Set(cacheKey, result[0]);
        
        return result[0];
    }

    private string Prefix(string prefix, string text) => _useTaskPrefixes ? prefix + text : text;

    private async Task<float[][]> EmbedAsync(IReadOnlyList<string> texts, CancellationToken ct)
    {
        var results = new List<float[]>(texts.Count);

        foreach (var batch in texts.Chunk(BatchSize))
        {
            await _rateLimiter.WaitAsync(ct);
            try
            {
                var embeddings = await WithRetriesAsync(
                    () => _client.EmbedAsync(new EmbedRequest
                    {
                        Model = _options.EmbeddingModel,
                        Input = batch.ToList(),
                    }, ct),
                    ct,
                    _logger);

                if (embeddings.Embeddings.Count != batch.Length)
                {
                    throw new InvalidOperationException(
                        $"Ollama returned {embeddings.Embeddings.Count} embeddings for a batch of {batch.Length}.");
                }

                results.AddRange(embeddings.Embeddings);
            }
            finally
            {
                _rateLimiter.Release();
            }
        }

        _logger.LogDebug("Embedded {Count} text(s) with {Model}", texts.Count, _options.EmbeddingModel);
        return results.ToArray();
    }

    /// <summary>
    /// Retries transient failures with exponential backoff and jitter.
    /// Non-transient errors and caller cancellation are propagated immediately.
    /// </summary>
    internal static async Task<T> WithRetriesAsync<T>(
        Func<Task<T>> action,
        CancellationToken ct,
        ILogger? logger = null,
        int maxAttempts = MaxAttempts,
        TimeSpan? baseDelay = null)
    {
        baseDelay ??= TimeSpan.FromMilliseconds(400);
        var initialDelay = baseDelay.Value;
        var attempt = 0;

        while (true)
        {
            attempt++;
            try
            {
                return await action();
            }
            catch (Exception ex) when (attempt < maxAttempts && IsTransient(ex) && !ct.IsCancellationRequested)
            {
                var delay = TimeSpan.FromMilliseconds(initialDelay.TotalMilliseconds * Math.Pow(2, attempt - 1));
                delay += TimeSpan.FromMilliseconds(Random.Shared.Next(0, 100));

                logger?.LogWarning(ex,
                    "Transient embedding failure (attempt {Attempt}/{MaxAttempts}), retrying in {Delay:F0} ms",
                    attempt, maxAttempts, delay.TotalMilliseconds);

                await Task.Delay(delay, ct);
            }
        }
    }

    /// <summary>
    /// Connection-level problems that are usually temporary: Ollama restarting,
    /// socket resets, HTTP timeouts. Model-level errors (400/404) are not retried.
    /// </summary>
    private static bool IsTransient(Exception ex) =>
        ex is HttpRequestException or TimeoutException or IOException or TaskCanceledException
        or System.Net.Sockets.SocketException;

    public void Dispose()
    {
        _logger.LogDebug("Disposing OllamaApiClient");
        _client.Dispose();
        _rateLimiter.Dispose();
        _cache.Dispose();
    }
}