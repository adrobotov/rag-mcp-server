#Requires -Version 5.1
<#
.SYNOPSIS
    Release build script for RAG MCP Server
.DESCRIPTION
    Generates release artifacts for all platforms
.PARAMETER Version
    Version number (e.g., 0.1.0)
.EXAMPLE
    .\build-release.ps1 -Version 0.1.0
#>

param(
    [Parameter(Mandatory=$false)]
    [string]$Version = "0.1.0"
)

$ErrorActionPreference = "Stop"

$OutputDir = ".\releases\v$Version"
$Timestamp = (Get-Date).ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ")

Write-Host "==========================================" -ForegroundColor Cyan
Write-Host "RAG MCP Server Release Build" -ForegroundColor Cyan
Write-Host "Version: $Version" -ForegroundColor Cyan
Write-Host "Output: $OutputDir" -ForegroundColor Cyan
Write-Host "==========================================" -ForegroundColor Cyan
Write-Host ""

# Clean previous build
if (Test-Path $OutputDir) {
    Remove-Item -Path $OutputDir -Recurse -Force
}
New-Item -ItemType Directory -Path $OutputDir -Force | Out-Null

# Build configurations - все поддерживаемые платформы
$RIDs = @(
    @{ RID = "win-x64"; Platform = "Windows x64"; ArchiveType = "zip" },
    @{ RID = "win-arm64"; Platform = "Windows ARM64"; ArchiveType = "zip" },
    @{ RID = "linux-x64"; Platform = "Linux x64"; ArchiveType = "tar.gz" },
    @{ RID = "linux-arm64"; Platform = "Linux ARM64"; ArchiveType = "tar.gz" },
    @{ RID = "osx-x64"; Platform = "macOS x64"; ArchiveType = "tar.gz" },
    @{ RID = "osx-arm64"; Platform = "macOS ARM64"; ArchiveType = "tar.gz" }
)

# Build MCP Server for each platform
foreach ($config in $RIDs) {
    Write-Host "Building MCP Server for $($config.Platform) ($($config.RID))..." -ForegroundColor Yellow
    
    dotnet publish MCPserver.csproj `
        -c Release `
        -r $config.RID `
        --self-contained `
        -p:Version=$Version `
        -o "$OutputDir\mcp-server-$($config.RID)" `
        /p:PublishSingleFile=false `
        /p:DebugType=embedded
    
    if ($LASTEXITCODE -ne 0) {
        throw "Failed to build MCP Server for $($config.RID)"
    }
    
    Write-Host "✓ MCP Server $($config.RID) built" -ForegroundColor Green
}

# Build CLI for each platform
foreach ($config in $RIDs) {
    Write-Host "Building CLI for $($config.Platform) ($($config.RID))..." -ForegroundColor Yellow
    
    dotnet publish Cli/RagServer.Cli.csproj `
        -c Release `
        -r $config.RID `
        --self-contained `
        -p:Version=$Version `
        -o "$OutputDir\cli-$($config.RID)" `
        /p:PublishSingleFile=false `
        /p:DebugType=embedded
    
    if ($LASTEXITCODE -ne 0) {
        throw "Failed to build CLI for $($config.RID)"
    }
    
    Write-Host "✓ CLI $($config.RID) built" -ForegroundColor Green
}

# Pack client library
Write-Host "Packing client library..." -ForegroundColor Yellow
dotnet pack Client/RagServer.Client.csproj `
    -c Release `
    -p:Version=$Version `
    -o "$OutputDir\packages"

if ($LASTEXITCODE -ne 0) {
    throw "Failed to pack client library"
}

Write-Host "✓ Client library packed" -ForegroundColor Green

# Create archives
Write-Host ""
Write-Host "Creating release archives..." -ForegroundColor Cyan

# Копирование скриптов запуска и настройки в релиз
Write-Host "Копирование скриптов запуска и настройки..." -ForegroundColor Yellow

$scriptsToInclude = @(
    "scripts/start-server.ps1",
    "scripts/start-server.sh",
    "scripts/configure-server.ps1",
    "scripts/configure-server.sh",
    "scripts/check-dependencies.ps1",
    "scripts/check-dependencies.sh",
    "scripts/check-health.ps1",
    "scripts/check-health.sh",
    "scripts/setup-postgresql.ps1",
    "scripts/setup-postgresql.sh",
    "scripts/check-postgresql.ps1",
    "scripts/check-postgresql.sh",
    "scripts/install-client.ps1",
    "scripts/install-client.sh",
    "scripts/uninstall-client.ps1",
    "scripts/uninstall-client.sh",
    "scripts/publish-nuget.ps1",
    "scripts/install-nuget-package.ps1",
    "scripts/install-nuget-package-locally.ps1",
    "scripts/README_LAUNCH_SCRIPTS.md",
    "scripts/README_CLIENT_SCRIPTS.md",
    "scripts/README_NUGET_SCRIPTS.md",
    "scripts/README_POSTGRESQL_SCRIPTS.md"
)

foreach ($script in $scriptsToInclude) {
    if (Test-Path $script) {
        $scriptName = Split-Path $script -Leaf
        Copy-Item $script "$OutputDir\$scriptName" -Force
        Write-Host "  ✓ $scriptName" -ForegroundColor Gray
    }
}

Push-Location $OutputDir

foreach ($config in $RIDs) {
    Write-Host "Creating archives for $($config.Platform)..." -ForegroundColor Yellow
    
    if ($config.ArchiveType -eq "zip") {
        # Use zip for Windows
        Compress-Archive -Path "mcp-server-$($config.RID)\*" -DestinationPath "rag-mcp-server-$($config.RID).zip" -Force
        Compress-Archive -Path "cli-$($config.RID)\*" -DestinationPath "rag-mcp-cli-$($config.RID).zip" -Force
        
        Write-Host "✓ Created rag-mcp-server-$($config.RID).zip" -ForegroundColor Green
        Write-Host "✓ Created rag-mcp-cli-$($config.RID).zip" -ForegroundColor Green
    } else {
        # Use tar.gz for Unix-like systems
        tar -czf "rag-mcp-server-$($config.RID).tar.gz" "mcp-server-$($config.RID)"
        tar -czf "rag-mcp-cli-$($config.RID).tar.gz" "cli-$($config.RID)"
        
        Write-Host "✓ Created rag-mcp-server-$($config.RID).tar.gz" -ForegroundColor Green
        Write-Host "✓ Created rag-mcp-cli-$($config.RID).tar.gz" -ForegroundColor Green
    }
}

# Create packages archive
Compress-Archive -Path "packages\*" -DestinationPath "rag-mcp-packages.zip" -Force
Write-Host "✓ Created rag-mcp-packages.zip" -ForegroundColor Green

# Clean up extracted directories
Remove-Item -Path "mcp-server-*" -Recurse -Force
Remove-Item -Path "cli-*" -Recurse -Force
Remove-Item -Path "packages" -Recurse -Force

Pop-Location

# Generate checksums
Write-Host ""
Write-Host "Generating SHA256 checksums..." -ForegroundColor Cyan
Push-Location $OutputDir
Get-ChildItem -File | Get-FileHash -Algorithm SHA256 | 
    ForEach-Object { "$($_.Hash) $($_.Path | Split-Path -Leaf)" } | 
    Out-File -FilePath "SHA256SUMS.txt" -Encoding utf8
Pop-Location

Write-Host "✓ Checksums generated: $OutputDir\SHA256SUMS.txt" -ForegroundColor Green

# Create release manifest
$ManifestContent = @"
RAG MCP Server Release Manifest
================================
Version: $Version
Build Date: $Timestamp
Platform: $([System.Runtime.InteropServices.RuntimeInformation]::OSDescription)

Artifacts:
"@

foreach ($config in $RIDs) {
    $ManifestContent += "`n  - $($config.RID)"
}

$ManifestContent += @"


Checksums: SHA256SUMS.txt

Installation:
  1. Extract the archive for your platform
  2. Run: ./MCPserver or ./RagServer.Cli
"@

$ManifestContent | Out-File -FilePath "$OutputDir\RELEASE_MANIFEST.txt" -Encoding utf8

Write-Host ""
Write-Host "==========================================" -ForegroundColor Green
Write-Host "Release build completed successfully!" -ForegroundColor Green
Write-Host "Output directory: $OutputDir" -ForegroundColor Green
Write-Host "==========================================" -ForegroundColor Green
Write-Host ""
Get-ChildItem $OutputDir | Format-Table Name, Length, LastWriteTime
