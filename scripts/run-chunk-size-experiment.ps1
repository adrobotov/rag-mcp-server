param(
    [int[]]$ChunkSizes = @(512, 768, 1000, 1500, 2048),
    [string]$PgConnection = "Host=localhost;Port=5432;Database=vectors;Username=postgres;Password=19721129",
    [string]$OllamaUrl = "http://localhost:11434",
    [int]$ServerPort = 8080,
    [string]$GroundTruthPath = "$PWD\testdata\benchmarks\ground_truth.json",
    [string]$DataDir = "$PWD\testdata\benchmarks"
)

$ErrorActionPreference = "Stop"

Write-Host "`n=== RagServer Chunk Size Experiment ===" -ForegroundColor Cyan
Write-Host "Testing: $($ChunkSizes -join ', ')" -ForegroundColor Yellow

$results = @()
$timestamp = Get-Date -Format "yyyyMMdd_HHmmss"
$indexDir = "$PWD\bin\Release\net10.0\win-x64"
$webDir = "$PWD\Web\bin\Release\net10.0"

if (-not (Test-Path "$indexDir\MCPserver.dll")) {
    dotnet build MCPserver.csproj -c Release --property WarningLevel=0 -v q | Out-Null
}

for ($i = 0; $i -lt $ChunkSizes.Count; $i++) {
    $cs = $ChunkSizes[$i]
    $pct = [math]::Round(($i + 1) / $ChunkSizes.Count * 100)
    
    Write-Host "`n[$(($i+1))/$($ChunkSizes.Count)] chunk_size=$cs ($pct %)..." -ForegroundColor Cyan
    
    # Clean DB
    $env:PGPASSWORD = "19721129"
    & psql -h localhost -U postgres -d vectors -c "DROP TABLE IF EXISTS chunks CASCADE;" 2>&1 | Out-Null
    & psql -h localhost -U postgres -d vectors -c "DROP TABLE IF EXISTS documents CASCADE;" 2>&1 | Out-Null
    Start-Sleep -Seconds 1
    
    # Index
    $env:RAG_PG_CONNECTION = $PgConnection
    $env:RAG_OLLAMA_URL = $OllamaUrl
    $env:RAG_CHUNK_SIZE = $cs.ToString()
    
    $idxOut = & "$indexDir\MCPserver.exe" --index $DataDir 2>&1 | Out-String
    $idxMatch = [regex]::Match($idxOut, 'indexed=(\d+)')
    $indexed = if ($idxMatch.Success) { [int]$idxMatch.Groups[1].Value } else { 0 }
    
    if ($indexed -eq 0) {
        Write-Host "  SKIP: no files indexed" -ForegroundColor Red
        continue
    }
    
    # Start Web server with stderr redirect
    $env:ASPNETCORE_URLS = "http://localhost:$ServerPort"
    $logFile = "$PWD\.server-log-${cs}.txt"
    $proc = Start-Process -FilePath "dotnet" -ArgumentList "RagServer.Web.dll" `
        -Environment @{
            "RAG_PG_CONNECTION" = $PgConnection
            "RAG_OLLAMA_URL" = $OllamaUrl
            "RAG_CHUNK_SIZE" = $cs.ToString()
            "ASPNETCORE_URLS" = "http://localhost:$ServerPort"
        } -WorkingDirectory $webDir -PassThru -NoNewWindow `
        -RedirectStandardError $logFile
    
    try {
        # Wait ready
        for ($a = 0; $a -lt 10; $a++) {
            try {
                Invoke-RestMethod -Uri "http://localhost:$ServerPort/health/ready" -TimeoutSec 3 | Out-Null
                break
            } catch { Start-Sleep -Seconds 2 }
        }
        
        # Benchmark - capture both stdout and stderr
        $benchArgs = @("--quality", "http://localhost:$ServerPort", "", $GroundTruthPath)
        $benchOut = dotnet run --project Benchmarks -- @benchArgs 2>&1 | Out-String
        
        # Extract metrics using last matching lines
        $lines = $benchOut -split "`n" | Where-Object { $_ -match 'Recall@10|hits:' }
        $recallLine = $lines | Where-Object { $_ -match 'Recall@10' } | Select-Object -Last 1
        $hitsLine = $lines | Where-Object { $_ -match 'hits:' } | Select-Object -Last 1
        
        # Parse
        $recall = 0; $mrr = 0; $p95 = 0
        $hitsStr = "0/0"
        
        if ($recallLine) {
            $r = [regex]::Match($recallLine, 'Recall@10:\s+([\d.]+)')
            $m = [regex]::Match($recallLine, 'MRR:\s+([\d.]+)')
            $p = [regex]::Match($recallLine, 'p95:\s+([\d.]+)ms')
            $ci = [System.Globalization.CultureInfo]::InvariantCulture
            
            if ($r.Success) { $recall = [double]::Parse($r.Groups[1].Value, $ci) }
            if ($m.Success) { $mrr = [double]::Parse($m.Groups[1].Value, $ci) }
            if ($p.Success) { $p95 = [double]::Parse($p.Groups[1].Value, $ci) }
        }
        
        if ($hitsLine) {
            $h = [regex]::Match($hitsLine, 'hits:\s+(\d+)/(\d+)')
            if ($h.Success) { $hitsStr = "$($h.Groups[1].Value)/$($h.Groups[2].Value)" }
        }
        
        $results += [PSCustomObject]@{
            ChunkSize = $cs
            Indexed = $indexed
            Recall = $recall
            Mrr = $mrr
            P95 = $p95
            Hits = $hitsStr
        }
        
        Write-Host "  Recall@10=$recall MRR=$mrr p95=${p95}ms indexed=$indexed" -ForegroundColor Green
        
        Stop-Process -Id $proc.Id -Force -ErrorAction SilentlyContinue
        Start-Sleep -Seconds 1
    } catch {
        Write-Host "  ERROR: $($_.Exception.Message)" -ForegroundColor Red
        if ($proc -and -not $proc.HasExited) { Stop-Process -Id $proc.Id -Force }
    }
    
    Remove-Item Env:\PGPASSWORD -ErrorAction SilentlyContinue
    Remove-Item $logFile -ErrorAction SilentlyContinue
}

# Results table
Write-Host "`n=== Results ===" -ForegroundColor Cyan
Write-Host "`n{0,-12} {1,-8} {2,-10} {3,-10} {4,-10} {5,-12}" -f "ChunkSize", "Indexed", "Recall@10", "MRR", "p95_ms", "Hits" -ForegroundColor Yellow
Write-Host ("-" * 64) -ForegroundColor Gray

$bestRecall = 0
if ($results.Count -gt 0) {
    $bestRecall = ($results | Measure-Object -Maximum -Property Recall).Maximum
}

foreach ($r in $results) {
    $marker = if ($r.Recall -eq $bestRecall) { " <-- BEST" } else { "" }
    Write-Host "{0,-12} {1,-8} {2,-10:F4} {3,-10:F4} {4,-10:F1} {5,-12}{6}" -f $r.ChunkSize, $r.Indexed, $r.Recall, $r.Mrr, $r.P95, $r.Hits, $marker
}

# Save CSV
$csvPath = "$PWD\benchmarks_chunk_experiment_${timestamp}.csv"
$results | Export-Csv -Path $csvPath -NoTypeInformation -Encoding UTF8
Write-Host "`nSaved: $csvPath" -ForegroundColor Yellow

if ($results.Count -gt 0) {
    $best = $results | Sort-Object Recall -Descending | Select-Object -First 1
    $ci = [System.Globalization.CultureInfo]::InvariantCulture
    Write-Host ""
    Write-Host "Optimal chunk_size: $($best.ChunkSize) (Recall@10: $([math]::Round($best.Recall, 4).ToString('F4', $ci)))" -ForegroundColor Green
}

Write-Host "`n=== Done ===" -ForegroundColor Cyan
