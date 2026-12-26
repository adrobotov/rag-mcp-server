using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;
using RagServer.Benchmarks;
using RagServer.Services;

namespace RagServer.Benchmarks;

/// <summary>
/// Benchmarks for core RAG server operations.
/// Run with: dotnet run -c Release --project Benchmarks
/// </summary>
[MemoryDiagnoser]
[SimpleJob(warmupCount: 3, iterationCount: 10)]
public class CoreBenchmarks
{
    private string _sampleMarkdown = null!;
    private string[] _sampleTexts = null!;

    [GlobalSetup]
    public void Setup()
    {
        // Create sample data for benchmarks
        _sampleMarkdown = GenerateMarkdown(10000);
        _sampleTexts = GenerateTexts(100);
    }

    [Benchmark(Baseline = true)]
    public IReadOnlyList<DocumentChunk> ParseMarkdown_Baseline()
    {
        return DocumentParser.ParseMarkdown(_sampleMarkdown, 1000, 150);
    }

    [Benchmark]
    public IReadOnlyList<DocumentChunk> ParseMarkdown_SmallChunks()
    {
        return DocumentParser.ParseMarkdown(_sampleMarkdown, 500, 50);
    }

    [Benchmark]
    public IReadOnlyList<DocumentChunk> ParseMarkdown_LargeChunks()
    {
        return DocumentParser.ParseMarkdown(_sampleMarkdown, 2000, 300);
    }

    [Benchmark]
    public IReadOnlyList<string> TextChunker_Split()
    {
        return TextChunker.Split(_sampleMarkdown, 1000, 150).ToList();
    }

    [Benchmark]
    public DocumentChunk[] EmbeddingText_Format()
    {
        var chunks = DocumentParser.ParseMarkdown(_sampleMarkdown, 1000, 150);
        return chunks.Select(c => new DocumentChunk(c.Heading, c.Content)).ToArray();
    }

    private static string GenerateMarkdown(int targetLength)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("# Test Document");
        sb.AppendLine();
        
        while (sb.Length < targetLength)
        {
            sb.AppendLine("## Section " + (sb.Length / 1000));
            sb.AppendLine();
            sb.AppendLine(new string('a', 500));
            sb.AppendLine();
        }
        
        return sb.ToString();
    }

    private static string[] GenerateTexts(int count)
    {
        return Enumerable.Range(0, count)
            .Select(i => new string((char)('a' + (i % 26)), 100))
            .ToArray();
    }
}

/// <summary>
/// Search quality benchmark runner.
/// Requires a running RagServer instance and ground truth data.
/// </summary>
public class SearchQualityRunner
{
    public static async Task<int> Main(string[] args)
    {
        var baseUrl = args.Length > 0 ? args[0] : "http://localhost:8080";
        var apiKey = args.Length > 1 ? args[1] : "";
        var groundTruthPath = args.Length > 2 ? args[2] : 
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "..", "..", 
                         "testdata", "benchmarks", "ground_truth.json");

        Console.WriteLine($"Search Quality Benchmark");
        Console.WriteLine($"========================");
        Console.WriteLine($"Server: {baseUrl}");
        Console.WriteLine($"Ground truth: {groundTruthPath}");
        Console.WriteLine();

        try
        {
            var benchmark = new SearchQualityBenchmark(baseUrl, apiKey, groundTruthPath);
            var metrics = await benchmark.RunAsync(k: 10);

            Console.WriteLine("Results (k=10):");
            Console.WriteLine($"  {metrics}");
            Console.WriteLine();
            Console.WriteLine($"  Recall@10: fraction of relevant docs found in top-10");
            Console.WriteLine($"  MRR: mean reciprocal rank of first relevant doc");
            Console.WriteLine($"  MAP: mean average precision");
            Console.WriteLine($"  p95 latency: 95th percentile search time");

            // Run with different chunk sizes for comparison
            Console.WriteLine();
            Console.WriteLine("Chunk size comparison:");
            Console.WriteLine("  Note: Chunk size is configured on the server side.");
            Console.WriteLine("  Run the server with different RAG_CHUNK_SIZE env vars to compare.");

            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Error: {ex.Message}");
            if (ex.InnerException != null)
                Console.Error.WriteLine($"  Inner: {ex.InnerException.Message}");
            return 1;
        }
    }
}

public class Program
{
    public static void Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "--quality")
        {
            // Run search quality benchmark
            Environment.Exit(SearchQualityRunner.Main(args.Skip(1).ToArray()).Result);
            return;
        }

        if (args.Length > 0 && args[0] == "--quick")
        {
            // Quick smoke test
            Console.WriteLine("Running quick benchmark test...");
            var benchmarks = new CoreBenchmarks();
            benchmarks.Setup();
            
            var sampleMarkdown = GenerateMarkdown(10000);
            var chunks = DocumentParser.ParseMarkdown(sampleMarkdown, 1000, 150);
            Console.WriteLine($"Parsed {chunks.Count} chunks from markdown");
            
            return;
        }
        
        BenchmarkRunner.Run<CoreBenchmarks>(args: args);
    }

    private static string GenerateMarkdown(int targetLength)
    {
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("# Test Document");
        sb.AppendLine();
        
        while (sb.Length < targetLength)
        {
            sb.AppendLine("## Section " + (sb.Length / 1000));
            sb.AppendLine();
            sb.AppendLine(new string('a', 500));
            sb.AppendLine();
        }
        
        return sb.ToString();
    }
}
