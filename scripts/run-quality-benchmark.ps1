param(
    [string]$PgConnection = "Host=localhost;Port=5432;Database=vectors;Username=postgres;Password=19721129",
    [string]$OllamaUrl = "http://localhost:11434",
    [string]$EmbeddingModel = "nomic-embed-text",
    [string]$ServerPort = "8080",
    [string]$DataDir = "$PWD\testdata\benchmarks",
    [string]$ApiKey = ""
)

$ErrorActionPreference = "Stop"
$ProgressPreference = "SilentlyContinue"

Write-Host "=== RagServer Search Quality Benchmark ===" -ForegroundColor Cyan
Write-Host ""

# Step 1: Verify services
Write-Host "[1/7] Verifying services..." -ForegroundColor Yellow

$ollamaOk = $false
try {
    $resp = Invoke-RestMethod -Uri "$OllamaUrl/api/tags" -TimeoutSec 5
    $hasModel = $resp.models | Where-Object { $_.name -like "*nomic*" }
    if ($hasModel) {
        Write-Host "  Ollama: OK (model: $($hasModel.name))" -ForegroundColor Green
        $ollamaOk = $true
    } else {
        Write-Host "  Ollama: OK but nomic-embed-text not found" -ForegroundColor Yellow
    }
} catch {
    Write-Host "  Ollama: NOT AVAILABLE at $OllamaUrl" -ForegroundColor Red
}

$pgOk = $false
try {
    $null = Test-NetConnection -ComputerName localhost -Port 5432 -WarningAction SilentlyContinue | Select-Object -ExpandProperty TcpTestSucceeded
    $pgOk = $true
    Write-Host "  PostgreSQL: OK (localhost:5432)" -ForegroundColor Green
} catch {
    Write-Host "  PostgreSQL: NOT AVAILABLE" -ForegroundColor Red
}

if (-not $pgOk) {
    Write-Host "`nERROR: PostgreSQL is not available. Start it with:" -ForegroundColor Red
    Write-Host "  docker run -d -p 5432:5432 -e POSTGRES_DB=vectors -e POSTGRES_USER=postgres -e POSTGRES_PASSWORD=postgres pgvector/pgvector:pg18" -ForegroundColor Gray
    exit 1
}

# Step 2: Build Web server
Write-Host "`n[2/7] Building Web server..." -ForegroundColor Yellow
dotnet build Web/RagServer.Web.csproj -c Release --property WarningLevel=0 -v q
if ($LASTEXITCODE -ne 0) {
    Write-Host "ERROR: Build failed" -ForegroundColor Red
    exit 1
}
Write-Host "  Build: OK" -ForegroundColor Green

# Step 3: Copy benchmark documents
Write-Host "`n[3/7] Setting up benchmark data..." -ForegroundColor Yellow
if (Test-Path $DataDir) {
    $docCount = (Get-ChildItem "$DataDir\*.md" | Measure-Object).Count
    Write-Host "  Found $docCount benchmark documents in $DataDir" -ForegroundColor Green
} else {
    Write-Host "  ERROR: Data directory not found: $DataDir" -ForegroundColor Red
    exit 1
}

# Step 4: Index documents with MCP server CLI
Write-Host "`n[4/7] Indexing benchmark documents..." -ForegroundColor Yellow
$indexDir = "$PWD\bin\Release\net10.0\win-x64"
if (-not (Test-Path "$indexDir\MCPserver.dll")) {
    Write-Host "  Building MCP server..." -ForegroundColor Yellow
    dotnet build MCPserver.csproj -c Release --property WarningLevel=0 -v q
}

$env:RAG_PG_CONNECTION = $PgConnection
$env:RAG_OLLAMA_URL = $OllamaUrl
$env:RAG_EMBEDDING_MODEL = $EmbeddingModel

$indexResult = & "$indexDir\MCPserver.exe" --index $DataDir 2>&1
Write-Host "  $indexResult" -ForegroundColor Green

# Step 5: Start Web server in background
Write-Host "`n[5/7] Starting Web server on port $ServerPort..." -ForegroundColor Yellow

$env:ASPNETCORE_URLS = "http://localhost:$ServerPort"

$process = Start-Process -FilePath "dotnet" `
    -ArgumentList "RagServer.Web.dll" `
    -Environment @{
        "RAG_PG_CONNECTION" = $PgConnection
        "RAG_OLLAMA_URL" = $OllamaUrl
        "RAG_EMBEDDING_MODEL" = $EmbeddingModel
        "ASPNETCORE_URLS" = "http://localhost:$ServerPort"
    } `
    -WorkingDirectory "$PWD\Web\bin\Release\net10.0" `
    -PassThru `
    -NoNewWindow

Write-Host "  Server PID: $($process.Id)" -ForegroundColor Green

try {
    # Wait for server to be ready
    Write-Host "  Waiting for server to be ready..." -ForegroundColor Yellow
    $ready = $false
    for ($i = 0; $i -lt 30; $i++) {
        Start-Sleep -Seconds 2
        try {
            $health = Invoke-RestMethod -Uri "http://localhost:$ServerPort/health/ready" -TimeoutSec 5
            $ready = $true
            Write-Host "  Server is ready (attempt $($i+1))" -ForegroundColor Green
            break
        } catch {
            Write-Host "  Waiting... (attempt $($i+1))" -NoNewline
        }
    }

    if (-not $ready) {
        Write-Host "`n  ERROR: Server did not become ready within 60 seconds" -ForegroundColor Red
        exit 1
    }

    # Step 6: Run benchmark
    Write-Host "`n[6/7] Running search quality benchmark..." -ForegroundColor Yellow
    Write-Host ""

    $groundTruthPath = Join-Path $PWD "testdata\benchmarks\ground_truth.json"
    $benchmarkArgs = @("--quality", "http://localhost:$ServerPort", $ApiKey, $groundTruthPath)
    
    & dotnet run --project Benchmarks -- @benchmarkArgs
    $benchmarkExit = $LASTEXITCODE

    # Step 7: Cleanup
    Write-Host "`n[7/7] Shutting down server..." -ForegroundColor Yellow
    Stop-Process -Id $process.Id -Force
    Write-Host "  Server stopped." -ForegroundColor Green

    if ($benchmarkExit -ne 0) {
        Write-Host "`nBenchmark failed with exit code $benchmarkExit" -ForegroundColor Red
        exit $benchmarkExit
    }
} finally {
    # Ensure server is stopped
    if ($process -and -not $process.HasExited) {
        Stop-Process -Id $process.Id -Force
    }
}

Write-Host "`n=== Benchmark complete ===" -ForegroundColor Cyan
