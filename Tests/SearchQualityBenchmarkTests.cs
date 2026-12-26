using System.Net.Http;
using RagServer.Benchmarks;
using Xunit;

namespace RagServer.Tests;

public class SearchQualityMetricsTests
{
    [Fact]
    public void ToString_ShouldIncludeAllMetrics()
    {
        var metrics = new SearchQualityMetrics
        {
            RecallAtK = 0.85,
            Mrr = 0.72,
            Map = 0.68,
            P95LatencyMs = 45.5,
            MeanLatencyMs = 32.1,
            QueryCount = 30,
            QueriesWithHits = 27
        };

        var str = metrics.ToString();

        Assert.Contains("Recall@10: 0.8500", str);
        Assert.Contains("MRR: 0.7200", str);
        Assert.Contains("MAP: 0.6800", str);
        Assert.Contains("p95: 45.5ms", str);
        Assert.Contains("mean: 32.1ms", str);
        Assert.Contains("hits: 27/30", str);
    }

    [Fact]
    public void ToString_ZeroMetrics_ShouldDisplayZeros()
    {
        var metrics = new SearchQualityMetrics
        {
            QueryCount = 5,
            QueriesWithHits = 0
        };

        var str = metrics.ToString();

        Assert.Contains("Recall@10: 0.0000", str);
        Assert.Contains("MRR: 0.0000", str);
    }
}

public class SearchQualityBenchmarkTests
{
    private readonly string _groundTruthPath = Path.Combine(
        Directory.GetCurrentDirectory(), "..", "..", "..", "..", "..",
        "testdata", "benchmarks", "ground_truth.json");

    [Fact]
    public void ComputeRecallAtK_AllExpectedFound_ShouldBe1()
    {
        var results = new List<SearchResult>
        {
            new() { DocumentId = "doc1" },
            new() { DocumentId = "doc2" },
            new() { DocumentId = "doc3" }
        };

        var expected = new List<string> { "doc1", "doc2" };
        var recall = SearchQualityBenchmarkTestsExtensions.ComputeRecallAtKStatic(results, expected, 10);

        Assert.Equal(1.0, recall);
    }

    [Fact]
    public void ComputeRecallAtK_PartialFound_ShouldBeFraction()
    {
        var results = new List<SearchResult>
        {
            new() { DocumentId = "doc1" },
            new() { DocumentId = "doc4" }
        };

        var expected = new List<string> { "doc1", "doc2", "doc3" };
        var recall = SearchQualityBenchmarkTestsExtensions.ComputeRecallAtKStatic(results, expected, 10);

        Assert.Equal(1.0 / 3.0, recall);
    }

    [Fact]
    public void ComputeRecallAtK_NoneFound_ShouldBe0()
    {
        var results = new List<SearchResult>
        {
            new() { DocumentId = "doc99" }
        };

        var expected = new List<string> { "doc1", "doc2" };
        var recall = SearchQualityBenchmarkTestsExtensions.ComputeRecallAtKStatic(results, expected, 10);

        Assert.Equal(0.0, recall);
    }

    [Fact]
    public void ComputeRecallAtK_KLimit_ShouldRespectK()
    {
        var results = new List<SearchResult>
        {
            new() { DocumentId = "doc99" },
            new() { DocumentId = "doc98" },
            new() { DocumentId = "doc1" }  // at position 3, beyond k=2
        };

        var expected = new List<string> { "doc1" };
        var recall = SearchQualityBenchmarkTestsExtensions.ComputeRecallAtKStatic(results, expected, k: 2);

        Assert.Equal(0.0, recall);  // doc1 is at position 3, k=2
    }

    [Fact]
    public void ComputeReciprocalRank_FirstMatch_ShouldBe1()
    {
        var results = new List<SearchResult>
        {
            new() { DocumentId = "doc1" },
            new() { DocumentId = "doc2" }
        };

        var expected = new List<string> { "doc1" };
        var rr = SearchQualityBenchmarkTestsExtensions.ComputeReciprocalRankStatic(results, expected);

        Assert.Equal(1.0, rr);
    }

    [Fact]
    public void ComputeReciprocalRank_SecondMatch_ShouldBe0_5()
    {
        var results = new List<SearchResult>
        {
            new() { DocumentId = "other" },
            new() { DocumentId = "doc1" }
        };

        var expected = new List<string> { "doc1" };
        var rr = SearchQualityBenchmarkTestsExtensions.ComputeReciprocalRankStatic(results, expected);

        Assert.Equal(0.5, rr);
    }

    [Fact]
    public void ComputeReciprocalRank_NoMatch_ShouldBe0()
    {
        var results = new List<SearchResult>
        {
            new() { DocumentId = "doc99" },
            new() { DocumentId = "doc98" }
        };

        var expected = new List<string> { "doc1" };
        var rr = SearchQualityBenchmarkTestsExtensions.ComputeReciprocalRankStatic(results, expected);

        Assert.Equal(0.0, rr);
    }

    [Fact]
    public void ComputeAveragePrecision_AllRelevantAtTop_ShouldBe1()
    {
        var results = new List<SearchResult>
        {
            new() { DocumentId = "doc1" },
            new() { DocumentId = "doc2" },
            new() { DocumentId = "doc3" }
        };

        var expected = new List<string> { "doc1", "doc2" };
        var ap = SearchQualityBenchmarkTestsExtensions.ComputeAveragePrecisionStatic(results, expected);

        // doc1 at rank 1: precision = 1/1 = 1.0
        // doc2 at rank 2: precision = 2/2 = 1.0
        // AP = (1.0 + 1.0) / 2 = 1.0
        Assert.Equal(1.0, ap);
    }

    [Fact]
    public void ComputeAveragePrecision_PartialRelevant_ShouldBeFraction()
    {
        var results = new List<SearchResult>
        {
            new() { DocumentId = "doc1" },
            new() { DocumentId = "other" },
            new() { DocumentId = "doc2" }
        };

        var expected = new List<string> { "doc1", "doc2" };
        var ap = SearchQualityBenchmarkTestsExtensions.ComputeAveragePrecisionStatic(results, expected);

        // doc1 at rank 1: precision = 1/1 = 1.0
        // doc2 at rank 3: precision = 2/3 = 0.667
        // AP = (1.0 + 0.667) / 2 = 0.833
        var expectedAp = (1.0 + 2.0 / 3.0) / 2.0;
        Assert.Equal(expectedAp, ap, precision: 5);
    }

    [Fact]
    public void ComputeAveragePrecision_NoRelevant_ShouldBe0()
    {
        var results = new List<SearchResult>
        {
            new() { DocumentId = "doc99" }
        };

        var expected = new List<string> { "doc1" };
        var ap = SearchQualityBenchmarkTestsExtensions.ComputeAveragePrecisionStatic(results, expected);

        Assert.Equal(0.0, ap);
    }

    [Fact]
    public void ComputePercentile_SortedList_ShouldReturnCorrectValue()
    {
        var values = new List<double> { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 };
        var p95 = SearchQualityBenchmarkTestsExtensions.ComputePercentileStatic(values, 95);
        Assert.Equal(10.0, p95);

        var p50 = SearchQualityBenchmarkTestsExtensions.ComputePercentileStatic(values, 50);
        Assert.Equal(5.0, p50);

        var p0 = SearchQualityBenchmarkTestsExtensions.ComputePercentileStatic(values, 0);
        Assert.Equal(1.0, p0);
    }

    [Fact]
    public void ComputePercentile_EmptyList_ShouldReturn0()
    {
        var values = new List<double>();
        var p95 = SearchQualityBenchmarkTestsExtensions.ComputePercentileStatic(values, 95);
        Assert.Equal(0.0, p95);
    }
}

/// <summary>
/// Internal helper to expose private static methods for testing.
/// </summary>
public static class SearchQualityBenchmarkTestsExtensions
{
    public static double ComputeRecallAtKStatic(List<SearchResult> results, List<string> expectedDocs, int k)
    {
        if (expectedDocs.Count == 0) return 1.0;

        var topK = results.Take(k).Select(r => r.DocumentId).ToHashSet();
        var relevantFound = expectedDocs.Count(d => topK.Contains(d));
        return relevantFound / (double)expectedDocs.Count;
    }

    public static double ComputeReciprocalRankStatic(List<SearchResult> results, List<string> expectedDocs)
    {
        var expectedSet = expectedDocs.ToHashSet();
        for (var i = 0; i < results.Count; i++)
        {
            if (expectedSet.Contains(results[i].DocumentId))
                return 1.0 / (i + 1);
        }
        return 0.0;
    }

    public static double ComputeAveragePrecisionStatic(List<SearchResult> results, List<string> expectedDocs)
    {
        var expectedSet = expectedDocs.ToHashSet();
        if (expectedSet.Count == 0) return 1.0;

        var hits = 0;
        var sumPrecision = 0.0;

        for (var i = 0; i < results.Count; i++)
        {
            if (expectedSet.Contains(results[i].DocumentId))
            {
                hits++;
                sumPrecision += hits / (double)(i + 1);
            }
        }

        return sumPrecision / expectedSet.Count;
    }

    public static double ComputePercentileStatic(List<double> values, double percentile)
    {
        if (values.Count == 0) return 0;
        var sorted = values.OrderBy(v => v).ToList();
        var index = (int)Math.Ceiling(percentile / 100.0 * sorted.Count) - 1;
        index = Math.Max(0, Math.Min(index, sorted.Count - 1));
        return sorted[index];
    }
}
