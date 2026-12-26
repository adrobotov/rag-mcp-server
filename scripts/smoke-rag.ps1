#Requires -Version 7.0
param([string]$Configuration = 'Release')

$ErrorActionPreference = 'Stop'
if (-not $env:RAG_PG_CONNECTION) { throw 'Set RAG_PG_CONNECTION to a disposable pgvector database.' }

$root = Split-Path $PSScriptRoot
$id = [guid]::NewGuid().ToString('N')
$workspace = Join-Path ([IO.Path]::GetTempPath()) "rag-$id"
[void][IO.Directory]::CreateDirectory($workspace)
$httpKey = [guid]::NewGuid().ToString('N')
$headers = @{ 'X-Rag-Api-Key' = $httpKey }
$document = Join-Path $workspace 'smoke.md'
$mcp = $null
$web = $null

function Start-Server($assembly, $namespace = "smoke_$id") {
    $info = [Diagnostics.ProcessStartInfo]::new('dotnet')
    $path = Join-Path $root $assembly
    if (-not (Test-Path -LiteralPath $path)) { throw "Build output not found: $path" }
    $info.ArgumentList.Add($path)
    $info.WorkingDirectory = $workspace
    $info.UseShellExecute = $false
    $info.RedirectStandardInput = $true
    $info.RedirectStandardOutput = $true
    $info.Environment['RAG_NAMESPACE'] = $namespace
    $info.Environment['RAG_ALLOWED_ROOTS'] = $workspace
    $info.Environment['ASPNETCORE_URLS'] = 'http://127.0.0.1:0'
    $info.Environment['RAG_HTTP_API_KEY'] = $httpKey
    $info.Environment['RAG_HTTP_ALLOWED_ORIGINS'] = 'https://rag.example.test'
    [Diagnostics.Process]::Start($info)
}

function Read-Server($server, [scriptblock]$match) {
    $timeout = [Threading.CancellationTokenSource]::new([TimeSpan]::FromSeconds(90))
    try {
        while ($null -ne ($line = $server.StandardOutput.ReadLineAsync($timeout.Token).AsTask().GetAwaiter().GetResult())) {
            $result = & $match $line
            if ($null -ne $result) { return $result }
        }
        throw 'Server closed standard output.'
    }
    finally { $timeout.Dispose() }
}

function Send-Mcp($message) {
    $mcp.StandardInput.WriteLine(($message | ConvertTo-Json -Depth 8 -Compress))
    $mcp.StandardInput.Flush()
}

function Invoke-Mcp($requestId, $method, $parameters) {
    Send-Mcp @{ jsonrpc = '2.0'; id = $requestId; method = $method; params = $parameters }
    Read-Server $mcp {
        param($line)
        $response = ConvertFrom-Json $line
        if ($response.id -eq $requestId) {
            if ($response.error -or $response.result.isError) { throw $line }
            $response.result
        }
    }
}

try {
    $framework = "bin/$Configuration/net10.0"
    $rid = [Runtime.InteropServices.RuntimeInformation]::RuntimeIdentifier
    $mcpAssembly = "$framework/$rid/MCPserver.dll"
    if (-not (Test-Path (Join-Path $root $mcpAssembly))) { $mcpAssembly = "$framework/MCPserver.dll" }
    $mcp = Start-Server $mcpAssembly
    $hello = Invoke-Mcp 1 initialize @{
        protocolVersion = '2024-11-05'
        capabilities = @{}
        clientInfo = @{ name = 'rag-smoke'; version = '1.0' }
    }
    if (-not $hello.serverInfo) { throw 'MCP initialization returned no server info.' }
    Send-Mcp @{ jsonrpc = '2.0'; method = 'notifications/initialized' }

    $original = 'The visitor pass code is amber flamingo.'
    $replacement = 'The visitor pass code is violet pelican.'
    Set-Content -LiteralPath $document -Value $original
    $index = Invoke-Mcp 2 'tools/call' @{ name = 'index_path'; arguments = @{ path = $document } }
    $report = $index.content[0].text | ConvertFrom-Json
    if ($report.indexed -ne 1 -or $report.failed -ne 0) { throw ($index | ConvertTo-Json -Depth 8) }

    $web = Start-Server "Web/bin/$Configuration/net10.0/RagServer.Web.dll"
    $url = Read-Server $web {
        param($line)
        if ($line -match 'Now listening on: (http://[^ ]+)') { $Matches[1] }
    }
    $anonymous = Invoke-WebRequest "$url/api/search?query=test" -TimeoutSec 10 -SkipHttpErrorCheck
    if ($anonymous.StatusCode -ne 401) { throw "Expected HTTP 401, got $($anonymous.StatusCode)." }
    $wrongKey = Invoke-WebRequest "$url/health/ready" -Headers @{ 'X-Rag-Api-Key' = 'incorrect' } -TimeoutSec 10 -SkipHttpErrorCheck
    if ($wrongKey.StatusCode -ne 401) { throw "Expected wrong key to return HTTP 401." }
    $isolatedWeb = Start-Server "Web/bin/$Configuration/net10.0/RagServer.Web.dll" "isolated_$id"
    $isolatedUrl = Read-Server $isolatedWeb {
        param($line)
        if ($line -match 'Now listening on: (http://[^ ]+)') { $Matches[1] }
    }
    $isolatedSearch = Invoke-RestMethod "$isolatedUrl/api/search?query=$([uri]::EscapeDataString('The visitor pass code is amber flamingo.'))" -Headers $headers -TimeoutSec 90
    if ($isolatedSearch.count -ne 0) { throw 'HTTP search returned results from another namespace.' }
    $ready = Invoke-WebRequest "$url/health/ready" -Headers $headers -TimeoutSec 15
    if ($ready.StatusCode -ne 200) { throw "Expected readiness to return HTTP 200." }
    foreach ($origin in 'https://rag.example.test', 'https://other.example.test') {
        $preflight = Invoke-WebRequest "$url/api/search" -Method Options -Headers @{
            Origin = $origin
            'Access-Control-Request-Method' = 'GET'
            'Access-Control-Request-Headers' = 'X-Rag-Api-Key'
        } -TimeoutSec 10
        $actual = $preflight.Headers['Access-Control-Allow-Origin'] -join ''
        $expected = if ($origin -eq 'https://rag.example.test') { $origin } else { '' }
        if ($actual -ne $expected) { throw "Unexpected preflight response for $origin." }
    }

    $outsidePath = [uri]::EscapeDataString((Join-Path $env:TEMP 'rag-outside.md'))
    $outsideIndex = Invoke-WebRequest "$url/api/index?path=$outsidePath" -Method Post -Headers $headers -TimeoutSec 10 -SkipHttpErrorCheck
    if ($outsideIndex.StatusCode -ne 403) { throw "Expected outside index path to return HTTP 403, got $($outsideIndex.StatusCode)." }
    $outsideDelete = Invoke-WebRequest "$url/api/search/documents?path=$outsidePath" -Method Delete -Headers $headers -TimeoutSec 10 -SkipHttpErrorCheck
    if ($outsideDelete.StatusCode -ne 403) { throw "Expected outside delete path to return HTTP 403, got $($outsideDelete.StatusCode)." }
    $prune = Invoke-WebRequest "$url/api/search/prune" -Method Post -Headers $headers -TimeoutSec 10 -SkipHttpErrorCheck
    if ($prune.StatusCode -ne 409) { throw "Expected prune with allowed roots to return HTTP 409." }
    $query = [uri]::EscapeDataString($original)
    $before = Invoke-RestMethod "$url/api/search?query=$query" -Headers $headers -TimeoutSec 90
    if (-not ($before.results | Where-Object { $_.path -eq $document -and $_.content.Contains($original) })) {
        throw 'HTTP search did not return the document indexed through MCP.'
    }

    Set-Content -LiteralPath $document -Value $replacement
    $path = [uri]::EscapeDataString($document)
    $update = Invoke-RestMethod "$url/api/index?path=$path" -Method Post -Headers $headers -TimeoutSec 90
    if ($update.updated -ne 1 -or $update.failed -ne 0) { throw ($update | ConvertTo-Json) }
    $after = Invoke-Mcp 3 'tools/call' @{ name = 'search_knowledge_base'; arguments = @{ query = $replacement } }
    $hits = @($after.content | ForEach-Object { $_.text | ConvertFrom-Json } | Where-Object path -eq $document)
    if (-not ($hits | Where-Object { $_.content.Contains($replacement) }) -or
        ($hits | Where-Object { $_.content.Contains($original) })) {
        throw 'MCP search returned unexpected document content after HTTP update.'
    }
    Write-Host 'MCP and HTTP indexing, search and update passed.'
}
finally {
    foreach ($server in @($isolatedWeb, $web, $mcp)) {
        if ($null -ne $server) {
            if (-not $server.HasExited) { $server.Kill($true); $server.WaitForExit() }
            $server.Dispose()
        }
    }
    if (Test-Path -LiteralPath $document) { Remove-Item -LiteralPath $document }
    Remove-Item -LiteralPath $workspace
}
