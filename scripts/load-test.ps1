param(
    [int]$Users = 10,
    [int]$Duration = 30,
    [string]$Query = "test document",
    [string]$ConnectionString = "Host=localhost;Port=5432;Database=vectors;Username=postgres;Password=***"
)

# Simple load testing script for RAG MCP Server
Write-Host "Starting load test..." -ForegroundColor Green
Write-Host "  Users: $Users"
Write-Host "  Duration: $Duration seconds"
Write-Host "  Query: $Query"
Write-Host ""

$startTime = Get-Date
$results = @()
$errors = 0

# Create test data if needed
$testDataDir = ".\test-data"
if (!(Test-Path $testDataDir)) {
    Write-Host "Generating test data..." -ForegroundColor Yellow
    & ".\scripts\generate-test-data.ps1" -Count 100 -Format md -OutputDir $testDataDir
}

# Index test data first
Write-Host "Indexing test data..." -ForegroundColor Yellow
$env:RAG_PG_CONNECTION = $ConnectionString
dotnet run -- --index $testDataDir

Write-Host ""
Write-Host "Starting load test with $Users concurrent users for $Duration seconds..." -ForegroundColor Green
Write-Host ""

$jobScript = {
    param($query, $connectionString)
    
    $env:RAG_PG_CONNECTION = $connectionString
    
    while ($true) {
        try {
            $start = Get-Date
            $output = dotnet run -- --search $query 5 2>$null
            $duration = ((Get-Date) - $start).TotalMilliseconds
            
            [PSCustomObject]@{
                Timestamp = Get-Date
                Duration = $duration
                Success = $true
                Output = $output
            }
        }
        catch {
            [PSCustomObject]@{
                Timestamp = Get-Date
                Duration = 0
                Success = $false
                Error = $_.Exception.Message
            }
        }
        
        Start-Sleep -Milliseconds 100
    }
}

# Start background jobs
$jobs = @()
for ($i = 1; $i -le $Users; $i++) {
    $job = Start-Job -ScriptBlock $jobScript -ArgumentList $Query, $ConnectionString
    $jobs += $job
}

# Collect results for duration
$timeout = (Get-Date).AddSeconds($Duration)
while ((Get-Date) -lt $timeout) {
    Start-Sleep -Seconds 1
    
    # Receive from jobs
    foreach ($job in $jobs) {
        $received = Receive-Job -Job $job -Keep
        if ($received) {
            $results += $received
        }
    }
    
    # Progress
    $elapsed = ((Get-Date) - $startTime).TotalSeconds
    Write-Progress -Activity "Load Testing" -Status "$([math]::Round($elapsed))s / ${Duration}s" -PercentComplete (($elapsed / $Duration) * 100)
}

# Stop jobs
Write-Host "`nStopping load test..." -ForegroundColor Yellow
foreach ($job in $jobs) {
    Stop-Job -Job $job
    Remove-Job -Job $job -Force
}

# Analyze results
Write-Progress -Activity "Load Testing" -Completed

if ($results.Count -eq 0) {
    Write-Host "No results collected. Check connection and configuration." -ForegroundColor Red
    exit 1
}

$successCount = ($results | Where-Object { $_.Success }).Count
$failCount = $results.Count - $successCount
$avgDuration = ($results | Where-Object { $_.Success } | Measure-Object -Property Duration -Average).Average
$minDuration = ($results | Where-Object { $_.Success } | Measure-Object -Property Duration -Minimum).Minimum
$maxDuration = ($results | Where-Object { $_.Success } | Measure-Object -Property Duration -Maximum).Maximum
$p95Duration = ($results | Where-Object { $_.Success } | Measure-Object -Property Duration -Property @{Name="P95"; Expression={[math]::Round($_.Duration, 2)}}).P95

Write-Host ""
Write-Host "=== Load Test Results ===" -ForegroundColor Green
Write-Host "Total requests: $($results.Count)"
Write-Host "Successful: $successCount"
Write-Host "Failed: $failCount"
Write-Host "Average duration: $([math]::Round($avgDuration, 2))ms"
Write-Host "Min duration: $([math]::Round($minDuration, 2))ms"
Write-Host "Max duration: $([math]::Round($maxDuration, 2))ms"
Write-Host "Throughput: $([math]::Round($results.Count / $Duration, 2)) req/s"
Write-Host ""

if ($failCount -gt 0) {
    Write-Host "Errors encountered:" -ForegroundColor Red
    $results | Where-Object { -not $_.Success } | Select-Object -First 5 | ForEach-Object {
        Write-Host "  - $($_.Error)"
    }
}

Write-Host "✓ Load test completed" -ForegroundColor Green