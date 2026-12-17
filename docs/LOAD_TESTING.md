# Load Testing Guide

This directory contains load testing scripts for the RAG MCP Server.

## Prerequisites

- PostgreSQL with pgvector running
- Ollama with embedding model loaded
- .NET 10 SDK
- (Optional) Apache Bench or similar load testing tool

## Quick Load Test

Run a simple load test with 100 concurrent users:

```powershell
.\load-test.ps1 -Users 100 -Duration 60
```

## Benchmark Scenarios

### 1. Search Performance

Test search performance with varying database sizes:

```powershell
# Index 1000 documents
.\index-test-data.ps1 -Count 1000

# Run search benchmark
dotnet run --project Benchmarks -c Release --filter *Search*
```

### 2. Indexing Throughput

Measure indexing speed for different file formats:

```powershell
# Test Markdown indexing
.\index-throughput-test.ps1 -Format md -Count 500

# Test PDF indexing
.\index-throughput-test.ps1 -Format pdf -Count 100
```

### 3. Multi-tenant Performance

Test namespace isolation overhead:

```powershell
# Create 10 namespaces with 100 docs each
1..10 | ForEach-Object {
    $env:RAG_NAMESPACE = "tenant$_"
    dotnet run -- --index ".\test-data\tenant$_"
}
```

## Monitoring

During load tests, monitor:

1. **PostgreSQL performance:**
```sql
-- Check active connections
SELECT count(*) FROM pg_stat_activity;

-- Check slow queries
SELECT * FROM pg_stat_statements ORDER BY total_exec_time DESC LIMIT 10;

-- Check index usage
SELECT * FROM pg_stat_user_indexes ORDER BY idx_scan DESC;
```

2. **System resources:**
```powershell
# CPU and Memory
Get-Counter -Counter "\Processor(_Total)\% Processor Time", "\Memory\Available MBytes"
```

3. **Ollama performance:**
```bash
# Check Ollama logs
docker logs rag-ollama --tail 100
```

## Expected Results

### Baseline Performance (single namespace)

- **Search latency:** < 100ms for 10K chunks
- **Indexing throughput:** ~50 docs/second
- **Cache hit ratio:** > 80% for repeated queries

### Multi-tenant Overhead

- **Schema creation:** < 1s per namespace
- **Query overhead:** < 5% vs single namespace
- **Connection pool:** Shared across namespaces

## Optimization Tips

1. **Increase connection pool** for high concurrency:
   ```bash
   RAG_PG_MAX_POOL_SIZE=200
   ```

2. **Tune HNSW parameters** for better recall:
   ```sql
   -- Increase ef_search for better accuracy
   SET hnsw.ef_search = 100;
   ```

3. **Enable query caching** at application level:
   - LRU cache is enabled by default
   - Monitor cache hit rates via metrics

4. **Batch indexing** for large datasets:
   ```bash
   # Index in smaller batches
   .\index-test-data.ps1 -Count 100 -BatchSize 10
   ```

## Troubleshooting

### Slow searches

1. Check if HNSW index is being used:
   ```sql
   EXPLAIN ANALYZE SELECT ... FROM chunks ORDER BY embedding <=> ...;
   ```

2. Verify index exists:
   ```sql
   \d chunks
   ```

3. Check connection pool utilization:
   ```sql
   SELECT state, count(*) FROM pg_stat_activity GROUP BY state;
   ```

### High memory usage

1. Reduce cache size:
   ```bash
   RAG_CACHE_MAX_ENTRIES=500
   ```

2. Monitor .NET GC:
   ```bash
   dotnet-counters monitor -p <pid> System.Runtime
   ```

### Connection timeouts

1. Increase timeout:
   ```bash
   RAG_PG_COMMAND_TIMEOUT=60
   ```

2. Check network latency:
   ```powershell
   Test-NetConnection -ComputerName localhost -Port 5432
   ```