# RAG MCP Server - Benchmarks

Performance benchmarks for the RAG MCP Server using BenchmarkDotNet.

## Overview

The benchmarks project measures the performance of core operations and helps identify performance regressions.

## Running Benchmarks

### All Benchmarks

```bash
dotnet run -c Release --project Benchmarks
```

### Quick Smoke Test

```bash
dotnet run -c Release --project Benchmarks -- --quick
```

### Specific Benchmark

```bash
dotnet run -c Release --project Benchmarks -- --filter *Markdown*
```

## Available Benchmarks

### CoreBenchmarks

Benchmarks for core operations:

- **ParseMarkdown_Baseline** - Markdown parsing performance
- **ParseMarkdown_SmallChunks** - Small chunk size performance
- **ParseMarkdown_LargeChunks** - Large chunk size performance
- **TextChunker_Split** - Text chunking performance
- **EmbeddingText_Format** - Embedding text formatting

## Benchmark Configuration

Benchmarks use BenchmarkDotNet attributes:

```csharp
[MemoryDiagnoser]
[SimpleJob(warmupCount: 3, iterationCount: 10)]
public class CoreBenchmarks
{
    [Benchmark(Baseline = true)]
    public void MyBenchmark() { }
}
```

## Interpreting Results

Benchmark results include:

- **Mean** - Average execution time
- **StdDev** - Standard deviation
- **Median** - Median execution time
- **Alloc** - Memory allocated per operation

Example output:

```
| Method                  | Mean      | Error     | StdDev    | Allocated |
|------------------------|----------:|----------:|----------:|----------:|
| ParseMarkdown_Baseline  | 1.23 ms   | 0.02 ms   | 0.02 ms   | 1.2 KB    |
```

## Performance Tips

1. **Run in Release mode** - Benchmarks must run in Release configuration
2. **Close other applications** - Reduce system noise
3. **Run multiple times** - Verify consistency
4. **Compare baselines** - Track changes over time

## Adding New Benchmarks

1. Create a benchmark class with `[MemoryDiagnoser]` attribute
2. Add `[Benchmark]` attributes to methods
3. Use `[GlobalSetup]` for initialization
4. Run and analyze results

Example:

```csharp
[MemoryDiagnoser]
public class MyBenchmarks
{
    private string _testData = null!;
    
    [GlobalSetup]
    public void Setup()
    {
        _testData = GenerateTestData();
    }
    
    [Benchmark]
    public void MyOperation()
    {
        // Code to benchmark
    }
}
```

## Continuous Performance Monitoring

Benchmarks can be integrated into CI to detect performance regressions:

```yaml
# .github/workflows/benchmarks.yml
- name: Run benchmarks
  run: dotnet run -c Release --project Benchmarks
```

## See Also

- [BenchmarkDotNet Documentation](https://benchmarkdotnet.org/)
- [Main README](../../README.md) - Project overview
- [Core Library](../Core/README.md) - Core components