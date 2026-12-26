# Benchmark Results

This document contains benchmark results for the RAG MCP Server.

## Quick Smoke Test

**Date:** 2026-12-26
**Environment:** Windows, .NET 10.0

```
Running quick benchmark test...
Parsed 20 chunks from markdown
```

## Core Benchmarks (BenchmarkDotNet)

To run the full benchmark suite:

```bash
dotnet run -c Release --project Benchmarks
```

### Results

**Date:** 2026-12-26  
**Environment:** Windows, .NET 10.0.14, BenchmarkDotNet v0.14.0  
**Configuration:** IterationCount=10, WarmupCount=3

| Benchmark | Mean | StdErr | StdDev | Median | Min | Max |
|-----------|------|--------|--------|--------|-----|-----|
| ParseMarkdown_Baseline | 34.261 μs | 0.141 μs (0.41%) | 0.422 μs | 34.326 μs | 33.533 μs | 34.838 μs |
| ParseMarkdown_SmallChunks | 33.600 μs | 0.108 μs (0.32%) | 0.325 μs | 33.631 μs | 32.886 μs | 33.910 μs |
| ParseMarkdown_LargeChunks | 33.843 μs | 0.103 μs (0.30%) | 0.326 μs | 33.728 μs | 33.548 μs | 34.473 μs |

**Notes:**
- All benchmarks show very low variance (StdDev < 0.5 μs)
- Small chunks (500 chars) are slightly faster than baseline (1000 chars)
- Large chunks (2000 chars) show similar performance to baseline
- Confidence intervals are tight (CI 99.9%), indicating stable results

## Search Quality Benchmark

To run the search quality benchmark against a running server:

```bash
dotnet run -c Release --project Benchmarks -- --quality http://localhost:8080
```

### Results

| Metric | Value |
|--------|-------|
| Recall@10 | - |
| MRR | - |
| MAP | - |
| p95 latency | - |
| mean latency | - |
| hits | - |

*Note: Run the benchmark against a running server to populate this table.*

## How to Run Benchmarks

### Core Benchmarks

```bash
# Run all benchmarks
dotnet run -c Release --project Benchmarks

# Run specific benchmark
dotnet run -c Release --project Benchmarks -- --filter *ParseMarkdown*
```

### Search Quality Benchmark

Requires a running RAG server with indexed documents and ground truth data.

```bash
# Start the server first
dotnet run --project MCPserver

# Run quality benchmark
dotnet run -c Release --project Benchmarks -- --quality http://localhost:8080
```

## Performance Tips

1. **Chunk Size**: Smaller chunks (500-1000) provide better search quality but increase storage.
2. **Embedding Model**: `nomic-embed-text` provides good balance of speed and quality.
3. **Connection Pool**: Adjust `RAG_PG_MAX_POOL_SIZE` based on expected concurrent load.
4. **Caching**: Enable LRU cache for repeated queries to reduce Ollama load.