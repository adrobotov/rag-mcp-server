using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using JsonSerializer = System.Text.Json.JsonSerializer;

namespace RagServer.Benchmarks;

/// <summary>
/// Benchmark runner for search quality evaluation against ground truth.
/// Measures Recall@10, MRR, MAP, and latency percentiles.
/// </summary>
public class SearchQualityBenchmark
{
    private readonly HttpClient _httpClient;
    private readonly string _baseUrl;
    private readonly string _apiKey;
    private readonly string _groundTruthPath;
    private GroundTruth? _groundTruth;

    public SearchQualityBenchmark(string baseUrl, string apiKey, string groundTruthPath)
    {
        _httpClient = new HttpClient();
        _httpClient.BaseAddress = new Uri(baseUrl);
        _apiKey = apiKey;
        _groundTruthPath = groundTruthPath;
    }

    /// <summary>
    /// Load ground truth data from JSON file.
    /// </summary>
    public async Task LoadGroundTruthAsync()
    {
        var json = await File.ReadAllTextAsync(_groundTruthPath);
        _groundTruth = JsonSerializer.Deserialize<GroundTruth>(json);
        if (_groundTruth == null)
            throw new InvalidOperationException("Ground truth data is null");
    }

    /// <summary>
    /// Run all queries and compute quality metrics.
    /// </summary>
    public async Task<SearchQualityMetrics> RunAsync(int k = 10)
    {
        if (_groundTruth == null)
            await LoadGroundTruthAsync();

        var latencies = new List<double>();
        var recalls = new List<double>();
        var reciprocalRanks = new List<double>();
        var averagePrecisions = new List<double>();
        var queriesWithHits = 0;

        foreach (var query in _groundTruth!.Queries)
        {
            var (results, latencyMs) = await SearchAsync(query.Text, k);
            latencies.Add(latencyMs);

            // Compute metrics
            var recall = ComputeRecallAtK(results, query.ExpectedDocs, k);
            var rr = ComputeReciprocalRank(results, query.ExpectedDocs);
            var ap = ComputeAveragePrecision(results, query.ExpectedDocs);

            recalls.Add(recall);
            reciprocalRanks.Add(rr);
            averagePrecisions.Add(ap);

            if (rr > 0)
                queriesWithHits++;
        }

        var metrics = new SearchQualityMetrics
        {
            RecallAtK = recalls.Average(),
            Mrr = reciprocalRanks.Average(),
            Map = averagePrecisions.Average(),
            P95LatencyMs = ComputePercentile(latencies, 95),
            MeanLatencyMs = latencies.Average(),
            QueryCount = _groundTruth.Queries.Count,
            QueriesWithHits = queriesWithHits
        };

        return metrics;
    }

    /// <summary>
    /// Run a single query and measure latency.
    /// </summary>
    public async Task<(List<SearchResult>, double)> SearchAsync(string query, int k = 10)
    {
        _httpClient.DefaultRequestHeaders.Clear();
        if (!string.IsNullOrEmpty(_apiKey))
            _httpClient.DefaultRequestHeaders.Add("X-Rag-Api-Key", _apiKey);

        var encodedQuery = Uri.EscapeDataString(query);
        var url = $"/api/search?query={encodedQuery}&limit={k}";
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        var results = await _httpClient.GetFromJsonAsync<SearchResponse>(url);

        stopwatch.Stop();

        var searchResults = results?.Results ?? new List<SearchResult>();
        return (searchResults, stopwatch.ElapsedMilliseconds);
    }

    /// <summary>
    /// Compute Recall@K: fraction of relevant documents found in top-K.
    /// </summary>
    private static double ComputeRecallAtK(List<SearchResult> results, List<string> expectedDocs, int k)
    {
        if (expectedDocs.Count == 0) return 1.0;

        // Normalize expected docs to use forward slashes for comparison
        var expectedSet = expectedDocs.Select(d => d.Replace('\\', '/')).ToHashSet();
        var topK = results.Take(k).Select(r => r.DocumentId.Replace('\\', '/')).ToHashSet();
        var relevantFound = expectedDocs.Count(d => topK.Contains(d.Replace('\\', '/')));
        return relevantFound / (double)expectedDocs.Count;
    }

    /// <summary>
    /// Compute Reciprocal Rank: 1/rank of first relevant document, or 0 if none.
    /// </summary>
    private static double ComputeReciprocalRank(List<SearchResult> results, List<string> expectedDocs)
    {
        var expectedSet = expectedDocs.Select(d => d.Replace('\\', '/')).ToHashSet();
        for (var i = 0; i < results.Count; i++)
        {
            if (expectedSet.Contains(results[i].DocumentId.Replace('\\', '/')))
                return 1.0 / (i + 1);
        }
        return 0.0;
    }

    /// <summary>
    /// Compute Average Precision: mean of precision values at each relevant document rank.
    /// </summary>
    private static double ComputeAveragePrecision(List<SearchResult> results, List<string> expectedDocs)
    {
        var expectedSet = expectedDocs.Select(d => d.Replace('\\', '/')).ToHashSet();
        if (expectedSet.Count == 0) return 1.0;

        var hits = 0;
        var sumPrecision = 0.0;

        for (var i = 0; i < results.Count; i++)
        {
            if (expectedSet.Contains(results[i].DocumentId.Replace('\\', '/')))
            {
                hits++;
                sumPrecision += hits / (double)(i + 1);
            }
        }

        return sumPrecision / expectedSet.Count;
    }

    /// <summary>
    /// Compute percentile value from a list of numbers.
    /// </summary>
    private static double ComputePercentile(List<double> values, double percentile)
    {
        if (values.Count == 0) return 0;
        var sorted = values.OrderBy(v => v).ToList();
        var index = (int)Math.Ceiling(percentile / 100.0 * sorted.Count) - 1;
        index = Math.Max(0, Math.Min(index, sorted.Count - 1));
        return sorted[index];
    }

    public void Dispose()
    {
        _httpClient?.Dispose();
    }
}

/// <summary>
/// API response model for search endpoint.
/// </summary>
public class SearchResponse
{
    [JsonPropertyName("results")]
    public List<SearchResult>? Results { get; set; }
}

public class SearchResult
{
    [JsonPropertyName("path")]
    public string DocumentId { get; set; } = "";

    [JsonPropertyName("score")]
    public double Score { get; set; }

    [JsonPropertyName("content")]
    public string Content { get; set; } = "";
}
