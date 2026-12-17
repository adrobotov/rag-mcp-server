using System.Diagnostics.Metrics;
using Microsoft.Extensions.Logging;

namespace RagServer.Services;

/// <summary>
/// Provides metrics collection for Prometheus monitoring.
/// Uses OpenTelemetry-style metrics that can be scraped by Prometheus.
/// </summary>
public sealed class MetricsService : IDisposable
{
    private readonly Meter _meter;
    private readonly Counter<long> _searchRequests;
    private readonly Histogram<double> _searchDuration;
    private readonly Counter<long> _indexRequests;
    private readonly Histogram<double> _indexDuration;
    private readonly Counter<long> _cacheHits;
    private readonly Counter<long> _cacheMisses;
    private readonly ILogger<MetricsService>? _logger;

    public MetricsService(ILogger<MetricsService>? logger = null)
    {
        _meter = new Meter("RagServer.Metrics", "1.0.0");
        _logger = logger;

        _searchRequests = _meter.CreateCounter<long>(
            "rag_search_requests_total",
            description: "Total number of search requests");

        _searchDuration = _meter.CreateHistogram<double>(
            "rag_search_duration_seconds",
            description: "Search request duration in seconds");

        _indexRequests = _meter.CreateCounter<long>(
            "rag_index_requests_total",
            description: "Total number of index requests");

        _indexDuration = _meter.CreateHistogram<double>(
            "rag_index_duration_seconds",
            description: "Index request duration in seconds");

        _cacheHits = _meter.CreateCounter<long>(
            "rag_cache_hits_total",
            description: "Total number of cache hits");

        _cacheMisses = _meter.CreateCounter<long>(
            "rag_cache_misses_total",
            description: "Total number of cache misses");
    }

    public void RecordSearch(string query, int resultCount, double durationSeconds)
    {
        _searchRequests.Add(1, new KeyValuePair<string, object?>("query_length", query.Length));
        _searchDuration.Record(durationSeconds, new KeyValuePair<string, object?>("result_count", resultCount));
        
        _logger?.LogInformation(
            "Search completed: query_length={QueryLength}, result_count={ResultCount}, duration={Duration}s",
            query.Length, resultCount, durationSeconds);
    }

    public void RecordIndex(int fileCount, double durationSeconds)
    {
        _indexRequests.Add(1);
        _indexDuration.Record(durationSeconds, new KeyValuePair<string, object?>("file_count", fileCount));
        
        _logger?.LogInformation(
            "Index completed: file_count={FileCount}, duration={Duration}s",
            fileCount, durationSeconds);
    }

    public void RecordCacheHit()
    {
        _cacheHits.Add(1);
    }

    public void RecordCacheMiss()
    {
        _cacheMisses.Add(1);
    }

    public void Dispose()
    {
        _meter.Dispose();
    }
}