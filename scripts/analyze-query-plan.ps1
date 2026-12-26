#requires -Version 5.1
<#
.SYNOPSIS
    Analyzes PostgreSQL query plans for RagServer hybrid search.
.DESCRIPTION
    Connects to PostgreSQL and runs EXPLAIN ANALYZE on the hybrid search query
    to identify performance bottlenecks and optimization opportunities.
.EXAMPLE
    .\analyze-query-plan.ps1 -ConnectionString "Host=localhost;Database=vectors;Username=postgres"
#>

param(
    [string]$ConnectionString = "Host=localhost;Port=5432;Database=vectors;Username=postgres;Password=postgres",
    [string]$Query = "test query",
    [int]$Limit = 10,
    [switch]$Verbose
)

Write-Host "=== RagServer Query Plan Analyzer ===" -ForegroundColor Cyan
Write-Host ""

# Check if psql is available
$psqlPath = Get-Command psql -ErrorAction SilentlyContinue
if (-not $psqlPath) {
    Write-Host "ERROR: psql not found in PATH. Please install PostgreSQL client tools." -ForegroundColor Red
    exit 1
}

# Build the EXPLAIN ANALYZE query
$explainQuery = @"
EXPLAIN (ANALYZE, BUFFERS, FORMAT TEXT)
WITH vec AS (
    SELECT c.id, ROW_NUMBER() OVER (ORDER BY c.embedding <=> (SELECT embedding FROM chunks LIMIT 1)) AS rank
    FROM chunks c
    JOIN documents d ON d.id = c.doc_id
    ORDER BY c.embedding <=> (SELECT embedding FROM chunks LIMIT 1)
    LIMIT $Limit
),
fts AS (
    SELECT c.id, ROW_NUMBER() OVER (ORDER BY ts_rank_cd(c.tsv, q) DESC) AS rank
    FROM chunks c
    JOIN documents d ON d.id = c.doc_id,
         (SELECT websearch_to_tsquery('russian', '$Query') || websearch_to_tsquery('english', '$Query') AS q) query
    WHERE c.tsv @@ query.q
    ORDER BY ts_rank_cd(c.tsv, query.q) DESC
    LIMIT $Limit
),
fused AS (
    SELECT id, SUM(1.0 / (60 + rank)) AS score
    FROM (SELECT id, rank FROM vec UNION ALL SELECT id, rank FROM fts) ranked
    GROUP BY id
)
SELECT c.content, c.heading, d.path, f.score
FROM fused f
JOIN chunks c ON c.id = f.id
JOIN documents d ON d.id = c.doc_id
ORDER BY f.score DESC
LIMIT $Limit;
"@

Write-Host "Running EXPLAIN ANALYZE..." -ForegroundColor Yellow
Write-Host ""

# Execute the query
try {
    $result = $explainQuery | & psql $ConnectionString 2>&1
    
    if ($LASTEXITCODE -ne 0) {
        Write-Host "ERROR: Query failed with exit code $LASTEXITCODE" -ForegroundColor Red
        Write-Host $result
        exit 1
    }
    
    Write-Host "Query Plan:" -ForegroundColor Green
    Write-Host $result
    Write-Host ""
    
    # Analyze the plan
    Write-Host "=== Analysis ===" -ForegroundColor Cyan
    
    $planText = $result | Out-String
    
    # Check for sequential scans
    if ($planText -match "Seq Scan") {
        Write-Host "⚠ WARNING: Sequential scan detected!" -ForegroundColor Yellow
        Write-Host "  Consider creating indexes or updating statistics." -ForegroundColor Yellow
    } else {
        Write-Host "✓ No sequential scans detected" -ForegroundColor Green
    }
    
    # Check for index scans
    if ($planText -match "Index Scan|Bitmap Index Scan") {
        Write-Host "✓ Index scans detected" -ForegroundColor Green
    } else {
        Write-Host "⚠ WARNING: No index scans detected" -ForegroundColor Yellow
    }
    
    # Extract execution time
    if ($planText -match "Execution Time:\s*([\d.]+)\s*ms") {
        $executionTime = [double]$matches[1]
        Write-Host "Execution Time: $executionTime ms" -ForegroundColor Cyan
        
        if ($executionTime -gt 1000) {
            Write-Host "⚠ WARNING: Query execution time > 1 second" -ForegroundColor Yellow
        } elseif ($executionTime -gt 100) {
            Write-Host "⚠ NOTICE: Query execution time > 100ms" -ForegroundColor Yellow
        } else {
            Write-Host "✓ Query execution time is acceptable" -ForegroundColor Green
        }
    }
    
    # Check buffer usage
    if ($planText -match "Buffers: shared hit=(\d+)") {
        $cacheHits = [int]$matches[1]
        Write-Host "Cache Hits: $cacheHits" -ForegroundColor Cyan
    }
    
    if ($planText -match "Buffers: shared read=(\d+)") {
        $diskReads = [int]$matches[1]
        Write-Host "Disk Reads: $diskReads" -ForegroundColor Cyan
        
        if ($diskReads -gt 1000) {
            Write-Host "⚠ WARNING: High number of disk reads" -ForegroundColor Yellow
        }
    }
    
} catch {
    Write-Host "ERROR: $_" -ForegroundColor Red
    exit 1
}

Write-Host ""
Write-Host "=== Recommendations ===" -ForegroundColor Cyan

# Provide recommendations based on the plan
if ($planText -match "Seq Scan") {
    Write-Host "1. Create HNSW index for vector search:" -ForegroundColor Yellow
    Write-Host "   CREATE INDEX chunks_hnsw ON chunks USING hnsw (embedding vector_cosine_ops);" -ForegroundColor White
}

if ($planText -match "Seq Scan.*chunks") {
    Write-Host "2. Update table statistics:" -ForegroundColor Yellow
    Write-Host "   ANALYZE chunks;" -ForegroundColor White
}

Write-Host "3. Monitor query performance:" -ForegroundColor Yellow
Write-Host "   SELECT * FROM pg_stat_user_indexes WHERE schemaname = 'public';" -ForegroundColor White

Write-Host ""
Write-Host "Analysis complete." -ForegroundColor Green