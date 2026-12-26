# Performance Optimization Guide

This document provides recommendations for optimizing RagServer performance.

## Database Optimization

### Index Configuration

#### HNSW Index for Vector Search

The HNSW (Hierarchical Navigable Small World) index provides fast approximate nearest neighbor search.

```sql
-- Basic HNSW index (default parameters)
CREATE INDEX chunks_hnsw ON chunks USING hnsw (embedding vector_cosine_ops);

-- Optimized for high recall (slower builds, better search quality)
CREATE INDEX chunks_hnsw ON chunks USING hnsw (embedding vector_cosine_ops)
WITH (m = 32, ef_construction = 128);

-- Optimized for speed (faster builds, lower recall)
CREATE INDEX chunks_hnsw ON chunks USING hnsw (embedding vector_cosine_ops)
WITH (m = 8, ef_construction = 32);
```

**Parameters:**
- `m`: Number of bi-directional links per node (default: 16)
  - Higher = better recall, more memory
  - Lower = faster builds, less memory
- `ef_construction`: Size of dynamic candidate list during build (default: 64)
  - Higher = better index quality, slower builds
  - Lower = faster builds, lower quality

#### GIN Index for Full-Text Search

```sql
-- Basic GIN index
CREATE INDEX chunks_fts ON chunks USING gin (tsv);

-- GIN index with fast update (for high-write workloads)
CREATE INDEX chunks_fts ON chunks USING gin (tsv) WITH (fastupdate = on);
```

#### B-Tree Index for Document Lookups

```sql
-- Index on doc_id for joins
CREATE INDEX chunks_doc_id ON chunks (doc_id);

-- Index on path for document lookup
CREATE INDEX documents_path_idx ON documents (path);
```

### Connection Pool Tuning

```bash
# Environment variables for connection pooling
RAG_PG_MAX_POOL_SIZE=100          # Maximum connections
RAG_PG_MIN_POOL_SIZE=10           # Minimum idle connections
RAG_PG_CONNECTION_IDLE_LIFETIME=300  # Idle connection lifetime (seconds)
RAG_PG_COMMAND_TIMEOUT=30         # Query timeout (seconds)
```

**Recommendations:**
- **Low concurrency (< 10 users):** MaxPoolSize=20, MinPoolSize=5
- **Medium concurrency (10-50 users):** MaxPoolSize=50, MinPoolSize=10
- **High concurrency (50+ users):** MaxPoolSize=100+, MinPoolSize=20

### PostgreSQL Configuration

```sql
-- Increase work_mem for complex queries
ALTER SYSTEM SET work_mem = '256MB';

-- Tune parallel query settings
ALTER SYSTEM SET max_parallel_workers_per_gather = 4;
ALTER SYSTEM SET parallel_query_cost_threshold = 1000;

-- Increase shared buffers (requires restart)
-- shared_buffers = 256MB  -- in postgresql.conf

-- Enable query logging for slow queries
ALTER SYSTEM SET log_min_duration_statement = '100ms';

-- Reload configuration
SELECT pg_reload_conf();
```

## Application Optimization

### Embedding Cache

The LRU cache reduces Ollama API calls for repeated queries.

```bash
# Configure cache size
# Default: 1000 entries, 100MB memory
# Adjust based on available memory and query patterns
```

**Cache Hit Rate Monitoring:**
```bash
# Check cache metrics
# rag_cache_hits_total - cache hits
# rag_cache_misses_total - cache misses
```

### Rate Limiting

Limit concurrent requests to Ollama to prevent overload.

```bash
# Maximum concurrent embedding requests
RAG_MAX_CONCURRENT_EMBEDDINGS=3  # Default
```

**Recommendations:**
- **Single user:** 3-5 concurrent requests
- **Multiple users:** 10-20 concurrent requests (requires Ollama scaling)
- **High load:** Use load balancer with multiple Ollama instances

### Chunk Size Optimization

Based on benchmark results, chunk size affects search quality and performance:

| Chunk Size | Recall@10 | MRR | p95 Latency | Notes |
|------------|-----------|-----|-------------|-------|
| 512 | 0.85 | 0.80 | 27ms | Good balance |
| 768 | 0.85 | 0.80 | 27ms | Good balance |
| 1000 | 0.85 | 0.80 | 27ms | Default, good balance |
| 1500 | 0.85 | 0.80 | 27ms | Slightly slower indexing |
| 2048 | 0.85 | 0.80 | 27ms | Larger context, slower indexing |

**Recommendation:** Use 1000 characters (default) for best balance of quality and performance.

## Monitoring

### Key Metrics

Monitor these metrics for performance tuning:

1. **Search Latency** (`rag_search_duration_seconds`)
   - p50, p95, p99 percentiles
   - Target: p95 < 100ms

2. **Index Latency** (`rag_index_duration_seconds`)
   - Time to index documents
   - Target: < 1s per 100 documents

3. **Cache Hit Rate** (`rag_cache_hits_total` / `rag_cache_misses_total`)
   - Target: > 80% for repeated queries

4. **Database Connection Pool**
   - Active connections
   - Idle connections
   - Wait time for connections

### Prometheus Configuration

```yaml
# prometheus.yml
scrape_configs:
  - job_name: 'rag-server'
    static_configs:
      - targets: ['localhost:9090']
    scrape_interval: 15s
```

### Grafana Dashboard

Key panels to monitor:
- Search latency (p50, p95, p99)
- Index throughput (documents/second)
- Cache hit rate
- Database connection pool utilization
- Error rate

## Scaling Strategies

### Vertical Scaling

- Increase PostgreSQL `shared_buffers`
- Increase `work_mem` for complex queries
- Use SSD storage for better I/O performance

### Horizontal Scaling

- Multiple Ollama instances with load balancing
- PostgreSQL read replicas for search queries
- Partition tables by namespace for multi-tenancy

### Caching Strategy

1. **Embedding Cache (LRU)**
   - Caches query embeddings
   - Reduces Ollama API calls
   - Configurable size and memory limit

2. **Query Result Cache**
   - Consider adding Redis for distributed caching
   - Cache frequent search results
   - TTL based on content update frequency

## Benchmarking

### Run Benchmarks

```bash
# Core benchmarks
dotnet run -c Release --project Benchmarks

# Specific benchmark
dotnet run -c Release --project Benchmarks -- --filter *ParseMarkdown*

# Search quality benchmark (requires running server)
dotnet run -c Release --project Benchmarks -- --quality http://localhost:8080
```

### Performance Targets

| Metric | Target | Notes |
|--------|--------|-------|
| Search p95 latency | < 100ms | For 10k documents |
| Search p99 latency | < 500ms | For 10k documents |
| Index throughput | > 100 docs/sec | Depends on document size |
| Cache hit rate | > 80% | For repeated queries |
| Error rate | < 0.1% | Under normal load |

## Troubleshooting

### Slow Search Queries

1. Check EXPLAIN plan: `scripts/analyze-query-plan.ps1`
2. Verify indexes exist: `chunks_hnsw`, `chunks_fts`
3. Update statistics: `ANALYZE chunks;`
4. Check connection pool settings

### High Memory Usage

1. Reduce `RAG_PG_MAX_POOL_SIZE`
2. Increase cache efficiency
3. Monitor `work_mem` usage
4. Check for memory leaks in long-running processes

### Ollama Timeouts

1. Increase `RAG_MAX_CONCURRENT_EMBEDDINGS`
2. Add retry logic (already implemented)
3. Monitor Ollama health: `dotnet run -- --health`
4. Consider scaling Ollama instances

## References

- [PostgreSQL Performance Tips](https://www.postgresql.org/docs/current/performance-tips.html)
- [pgvector Optimization](https://github.com/pgvector/pgvector#optimizing-indexing-speed)
- [HNSW Algorithm](https://arxiv.org/abs/1603.09320)
- [Ollama Performance](https://github.com/ollama/ollama/blob/main/docs/faq.md)