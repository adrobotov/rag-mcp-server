param(
    [int]$Count = 100,
    [string]$Format = "md",
    [string]$ConnectionString = "Host=localhost;Port=5432;Database=vectors;Username=postgres;Password=***"
)

# Measure indexing throughput
Write-Host "Measuring indexing throughput for $Count $Format files..." -ForegroundColor Green

$testDataDir = ".\test-data-throughput"
if (!(Test-Path $testDataDir)) {
    New-Item -ItemType Directory -Path $testDataDir -Force | Out-Null
}

# Generate test data
Write-Host "Generating test data..." -ForegroundColor Yellow
& ".\scripts\generate-test-data.ps1" -Count $Count -Format $Format -OutputDir $testDataDir

# Measure file size
$totalSize = (Get-ChildItem $testDataDir | Measure-Object -Property Length -Sum).Sum
Write-Host "  Total size: $([math]::Round($totalSize / 1MB, 2)) MB"

# Set connection
$env:RAG_PG_CONNECTION = $ConnectionString

# Time the indexing operation
Write-Host "`nStarting indexing..." -ForegroundColor Yellow
$startTime = Get-Date

try {
    $output = dotnet run -- --index $testDataDir 2>&1
    $endTime = Get-Date
    $duration = ($endTime - $startTime).TotalSeconds
    
    Write-Host "`n=== Indexing Results ===" -ForegroundColor Green
    Write-Host "Files indexed: $Count"
    Write-Host "Duration: $([math]::Round($duration, 2)) seconds"
    Write-Host "Throughput: $([math]::Round($Count / $duration, 2)) files/second"
    Write-Host "Data throughput: $([math]::Round($totalSize / 1MB / $duration, 2)) MB/second"
    Write-Host ""
    Write-Host "Output:"
    Write-Host $output
    
}
catch {
    Write-Host "Error during indexing: $_" -ForegroundColor Red
    exit 1
}

# Cleanup
Write-Host "`nCleaning up test data..." -ForegroundColor Yellow
Remove-Item -Path $testDataDir -Recurse -Force

Write-Host "✓ Throughput test completed" -ForegroundColor Green