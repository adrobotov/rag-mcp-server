# EXPLAIN Plan Analysis for Hybrid Search

This document describes how to analyze PostgreSQL query plans for the hybrid search (vector + full-text) used by RagServer.

## Overview

The hybrid search combines:
1. **Vector similarity search** using pgvector HNSW index
2. **Full-text search** using PostgreSQL GIN index on tsvector
3. **Reciprocal Rank Fusion (RRF)** to merge results

## Query Structure

The main search query uses CTEs (Common Table Expressions):

```sql
WITH vec AS (
    SELECT c.id, ROW_NUMBER() OVER (ORDER BY c.embedding <=> $1) AS rank
    FROM chunks c
    JOIN documents d ON d.id = c.doc_id
    WHERE 1=1 {filterClause}
    ORDER BY c.embedding <=> $1
    LIMIT $2
),
fts AS (
    SELECT c.id, ROW_NUMBER() OVER (ORDER BY ts_rank_cd(c.tsv, q) DESC) AS rank
    FROM chunks c
    JOIN documents d ON d.id = c.doc_id,
         (SELECT websearch_to_tsquery('russian', $3) || websearch_to_tsquery('english', $3) AS q) query
    WHERE c.tsv @@ query.q {filterClause}
    ORDER BY ts_rank_cd(c.tsv, query.q) DESC
    LIMIT $2
),
fused AS (
    SELECT id, SUM(1.0 / ($4 + rank)) AS score
    FROM (SELECT id, rank FROM vec UNION ALL SELECT id, rank FROM fts) ranked
    GROUP BY id
)
SELECT c.content, c.heading, d.path, f.score
FROM fused f
JOIN chunks c ON c.id = f.id
JOIN documents d ON d.id = c.doc_id
ORDER BY f.score DESC
LIMIT $5;
```

## How to Analyze EXPLAIN Plans

### 1. Connect to PostgreSQL

```bash
psql -h localhost -U postgres -d vectors
```

### 2. Run EXPLAIN ANALYZE

```sql
EXPLAIN (ANALYZE, BUFFERS, FORMAT TEXT)
WITH vec AS (
    SELECT c.id, ROW_NUMBER() OVER (ORDER BY c.embedding <=> '[0.1, 0.2, ...]'::vector) AS rank
    FROM public.chunks c
    JOIN public.documents d ON d.id = c.doc_id
    ORDER BY c.embedding <=> '[0.1, 0.2, ...]'::vector
    LIMIT 20
),
fts AS (
    SELECT c.id, ROW_NUMBER() OVER (ORDER BY ts_rank_cd(c.tsv, q) DESC) AS rank
    FROM public.chunks c
    JOIN public.documents d ON d.id = c.doc_id,
         (SELECT websearch_to_tsquery('russian', 'test query') || websearch_to_tsquery('english', 'test query') AS q) query
    WHERE c.tsv @@ query.q
    ORDER BY ts_rank_cd(c.tsv, query.q) DESC
    LIMIT 20
),
fused AS (
    SELECT id, SUM(1.0 / (60 + rank)) AS score
    FROM (SELECT id, rank FROM vec UNION ALL SELECT id, rank FROM fts) ranked
    GROUP BY id
)
SELECT c.content, c.heading, d.path, f.score
FROM fused f
JOIN public.chunks c ON c.id = f.id
JOIN public.documents d ON d.id = c.doc_id
ORDER BY f.score DESC
LIMIT 10;
```

### 3. Key Metrics to Check

| Metric | What to Look For | Expected |
|--------|------------------|----------|
| **Seq Scan** | Full table scan on chunks | Should NOT appear (use index) |
| **Index Scan** | HNSW index scan | Should appear for vector search |
| **Bitmap Index Scan** | GIN index scan on tsvector | Should appear for FTS |
| **Rows Removed by Filter** | Rows filtered out | Should be low |
| **Buffers: shared hit** | Cache hits | Higher is better |
| **Buffers: shared read** | Disk reads | Lower is better |
| **Execution Time** | Total query time | Should be < 100ms for small datasets |

## Expected Query Plan

For a well-indexed database, you should see:

```
Limit (cost=... rows=10)
  -> Sort (cost=... rows=...)
       -> HashAggregate (cost=... rows=...)
            -> CTE Scan on fused
                 -> HashAggregate
                      -> Append
                           -> CTE Scan on vec
                                -> WindowAgg
                                     -> Sort (using HNSW index)
                                          -> Index Scan using chunks_hnsw
                           -> CTE Scan on fts
                                -> WindowAgg
                                     -> Sort
                                          -> Bitmap Heap Scan
                                               -> Bitmap Index Scan on chunks_fts
```

## Common Issues and Solutions

### Issue 1: Sequential Scan on chunks table

**Problem:** Query plan shows `Seq Scan` instead of `Index Scan`

**Cause:** 
- HNSW index not created
- Statistics out of date
- Query planner choosing sequential scan due to small table size

**Solution:**
```sql
-- Create HNSW index if missing
CREATE INDEX IF NOT EXISTS chunks_hnsw ON public.chunks USING hnsw (embedding vector_cosine_ops);

-- Update statistics
ANALYZE public.chunks;
ANALYZE public.documents;
```

### Issue 2: Slow Full-Text Search

**Problem:** FTS portion of query is slow

**Cause:**
- GIN index not created
- tsvector column not indexed

**Solution:**
```sql
-- Create GIN index on tsvector
CREATE INDEX IF NOT EXISTS chunks_fts ON public.chunks USING gin (tsv);
```

### Issue 3: High Memory Usage

**Problem:** Query uses excessive memory (work_mem)

**Cause:**
- Large result sets being sorted
- Inefficient CTE materialization

**Solution:**
```sql
-- Increase work_mem for complex queries
SET work_mem = '256MB';

-- Or use LIMIT more aggressively
```

### Issue 4: Parallel Query Not Used

**Problem:** Query runs on single core

**Cause:**
- parallel_query_cost_threshold too high
- Table too small for parallel scan

**Solution:**
```sql
-- Enable parallel query
SET max_parallel_workers_per_gather = 4;
SET parallel_query_cost_threshold = 1000;
```

## Performance Tuning Recommendations

### 1. Index Configuration

```sql
-- HNSW index for vector search
-- Adjust m (connections per layer) and ef_construction based on data size
CREATE INDEX chunks_hnsw ON chunks USING hnsw (embedding vector_cosine_ops)
WITH (m = 16, ef_construction = 64);

-- GIN index for full-text search
CREATE INDEX chunks_fts ON chunks USING gin (tsv);

-- B-tree index for document lookups
CREATE INDEX chunks_doc_id ON chunks (doc_id);
```

### 2. Connection Pool Settings

```bash
# Environment variables for optimal performance
RAG_PG_MAX_POOL_SIZE=100
RAG_PG_MIN_POOL_SIZE=10
RAG_PG_CONNECTION_IDLE_LIFETIME=300
RAG_PG_COMMAND_TIMEOUT=30
```

### 3. Query Optimization

- Use `LIMIT` to restrict result sets
- Add filters to reduce scanned rows
- Consider partial indexes for filtered searches
- Monitor and tune `work_mem` based on workload

## Monitoring Queries

### Check Index Usage

```sql
-- Check if indexes are being used
SELECT 
    indexrelname,
    idx_scan,
    idx_tup_read,
    idx_tup_fetch
FROM pg_stat_user_indexes
WHERE schemaname = 'public'
ORDER BY idx_scan DESC;
```

### Check Table Statistics

```sql
-- Check table and index sizes
SELECT 
    relname,
    pg_size_pretty(pg_relation_size(relid)) as size
FROM pg_stat_user_tables
ORDER BY pg_relation_size(relid) DESC;
```

### Monitor Query Performance

```sql
-- Enable query logging for slow queries
ALTER SYSTEM SET log_min_duration_statement = '100ms';
SELECT pg_reload_conf();
```

## Benchmark Results

See [BENCHMARK_RESULTS.md](BENCHMARK_RESULTS.md) for actual performance measurements.

## References

- [pgvector documentation](https://github.com/pgvector/pgvector)
- [PostgreSQL EXPLAIN](https://www.postgresql.org/docs/current/sql-explain.html)
- [PostgreSQL Indexes](https://www.postgresql.org/docs/current/indexes.html)
- [HNSW Indexing](https://github.com/pgvector/pgvector#hnsw)