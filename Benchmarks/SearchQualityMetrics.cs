namespace RagServer.Benchmarks;

/// <summary>
/// Search quality metrics.
/// </summary>
public class SearchQualityMetrics
{
    /// <summary>
    /// Recall@K: fraction of relevant documents found in top-K results.
    /// </summary>
    public double RecallAtK { get; set; }

    /// <summary>
    /// MRR: mean reciprocal rank of the first relevant document.
    /// </summary>
    public double Mrr { get; set; }

    /// <summary>
    /// Mean average precision over all queries.
    /// </summary>
    public double Map { get; set; }

    /// <summary>
    /// p95 search latency in milliseconds.
    /// </summary>
    public double P95LatencyMs { get; set; }

    /// <summary>
    /// Mean search latency in milliseconds.
    /// </summary>
    public double MeanLatencyMs { get; set; }

    /// <summary>
    /// Number of queries evaluated.
    /// </summary>
    public int QueryCount { get; set; }

    /// <summary>
    /// Number of queries with at least one relevant result.
    /// </summary>
    public int QueriesWithHits { get; set; }

    public override string ToString()
    {
        var ci = System.Globalization.CultureInfo.InvariantCulture;
        return string.Format(ci,
            "Recall@10: {0:F4}, MRR: {1:F4}, MAP: {2:F4}, p95: {3:F1}ms, mean: {4:F1}ms, hits: {5}/{6}",
            RecallAtK, Mrr, Map, P95LatencyMs, MeanLatencyMs, QueriesWithHits, QueryCount);
    }
}
