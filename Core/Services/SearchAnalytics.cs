using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace RagServer.Services;

/// <summary>
/// Tracks search query analytics for monitoring and optimization.
/// Records frequent queries, zero-result queries, and query patterns.
/// </summary>
public sealed class SearchAnalytics : IDisposable
{
    private readonly ConcurrentDictionary<string, QueryStats> _queryStats = new();
    private readonly ConcurrentDictionary<string, int> _zeroResultQueries = new();
    private readonly ILogger<SearchAnalytics>? _logger;
    private readonly Timer? _cleanupTimer;
    private readonly TimeSpan _retentionPeriod = TimeSpan.FromHours(24);
    private readonly int _maxTrackedQueries = 10000;

    public SearchAnalytics(ILogger<SearchAnalytics>? logger = null)
    {
        _logger = logger;
        
        // Periodic cleanup of old stats
        _cleanupTimer = new Timer(_ => CleanupOldStats(), null, TimeSpan.FromHours(1), TimeSpan.FromHours(1));
    }

    /// <summary>
    /// Records a search query and its result count.
    /// </summary>
    public void RecordQuery(string query, int resultCount)
    {
        if (string.IsNullOrWhiteSpace(query))
            return;

        var normalizedQuery = NormalizeQuery(query);
        
        var stats = _queryStats.AddOrUpdate(
            normalizedQuery,
            _ => new QueryStats { Count = 1, ZeroResultCount = resultCount == 0 ? 1 : 0, LastSeen = DateTimeOffset.UtcNow },
            (_, existing) => { existing.Count++; if (resultCount == 0) existing.ZeroResultCount++; existing.LastSeen = DateTimeOffset.UtcNow; return existing; });

        // Track zero-result queries separately
        if (resultCount == 0)
        {
            _zeroResultQueries.AddOrUpdate(normalizedQuery, 1, (_, count) => count + 1);
        }

        // Cleanup if too many queries are tracked
        if (_queryStats.Count > _maxTrackedQueries)
        {
            CleanupOldStats();
        }

        _logger?.LogDebug("Recorded query '{Query}' with {ResultCount} results", query, resultCount);
    }

    /// <summary>
    /// Gets the most frequent queries.
    /// </summary>
    public IReadOnlyList<QueryAnalytics> GetTopQueries(int limit = 10)
    {
        return _queryStats
            .OrderByDescending(kvp => kvp.Value.Count)
            .Take(limit)
            .Select(kvp => new QueryAnalytics
            {
                Query = kvp.Key,
                Count = kvp.Value.Count,
                ZeroResultCount = kvp.Value.ZeroResultCount,
                LastSeen = kvp.Value.LastSeen
            })
            .ToList();
    }

    /// <summary>
    /// Gets queries that returned zero results (potential gaps in knowledge base).
    /// </summary>
    public IReadOnlyList<QueryAnalytics> GetZeroResultQueries(int limit = 10)
    {
        return _zeroResultQueries
            .OrderByDescending(kvp => kvp.Value)
            .Take(limit)
            .Select(kvp => new QueryAnalytics
            {
                Query = kvp.Key,
                Count = kvp.Value,
                ZeroResultCount = kvp.Value,
                LastSeen = DateTimeOffset.UtcNow
            })
            .ToList();
    }

    /// <summary>
    /// Gets analytics summary.
    /// </summary>
    public AnalyticsSummary GetSummary()
    {
        var totalQueries = _queryStats.Values.Sum(s => s.Count);
        var zeroResultQueries = _queryStats.Values.Sum(s => s.ZeroResultCount);
        var uniqueQueries = _queryStats.Count;
        
        return new AnalyticsSummary
        {
            TotalQueries = totalQueries,
            UniqueQueries = uniqueQueries,
            ZeroResultQueries = zeroResultQueries,
            ZeroResultRate = totalQueries > 0 ? (double)zeroResultQueries / totalQueries : 0
        };
    }

    private string NormalizeQuery(string query)
    {
        // Normalize query for grouping (lowercase, trim, remove extra whitespace)
        return query.Trim().ToLowerInvariant();
    }

    private void CleanupOldStats()
    {
        var cutoff = DateTimeOffset.UtcNow.Subtract(_retentionPeriod);
        
        var oldQueries = _queryStats
            .Where(kvp => kvp.Value.LastSeen < cutoff)
            .Select(kvp => kvp.Key)
            .ToList();

        foreach (var query in oldQueries)
        {
            _queryStats.TryRemove(query, out _);
            _zeroResultQueries.TryRemove(query, out _);
        }

        if (oldQueries.Count > 0)
        {
            _logger?.LogDebug("Cleaned up {Count} old query stats", oldQueries.Count);
        }
    }

    public void Dispose()
    {
        _cleanupTimer?.Dispose();
    }
}

/// <summary>
/// Statistics for a single query.
/// </summary>
internal sealed class QueryStats
{
    public int Count { get; set; }
    public int ZeroResultCount { get; set; }
    public DateTimeOffset LastSeen { get; set; }
}

/// <summary>
/// Analytics data for a query.
/// </summary>
public sealed record QueryAnalytics
{
    public required string Query { get; init; }
    public int Count { get; init; }
    public int ZeroResultCount { get; init; }
    public DateTimeOffset LastSeen { get; init; }
}

/// <summary>
/// Summary of search analytics.
/// </summary>
public sealed record AnalyticsSummary
{
    public long TotalQueries { get; init; }
    public int UniqueQueries { get; init; }
    public long ZeroResultQueries { get; init; }
    public double ZeroResultRate { get; init; }
}