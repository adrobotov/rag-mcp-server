#Requires -Version 5.1
<#
.SYNOPSIS
    Installs RAG MCP Server client on a client machine.
.DESCRIPTION
    This script installs the RAG MCP Server client tools on a client machine,
    including the CLI, client library, and configures MCP client integration.
.PARAMETER InstallPath
    Installation directory (default: user profile or /usr/local/rag-client)
.PARAMETER ServerUrl
    RAG Server URL (default: http://localhost:5000)
.PARAMETER ConfigureMcp
    Configure MCP client integration (Claude Desktop, etc.)
.PARAMETER InstallClientLibrary
    Install the .NET client library as a NuGet package
.EXAMPLE
    .\install-client.ps1 -ServerUrl "http://rag-server.example.com:5000"
    .\install-client.ps1 -ConfigureMcp -InstallClientLibrary
#>

[CmdletBinding()]
param(
    [string]$InstallPath,
    
    [string]$ServerUrl = "http://localhost:5000",
    
    [switch]$ConfigureMcp,
    
    [switch]$InstallClientLibrary
)

$ErrorActionPreference = "Stop"

# Set default install path
if ([string]::IsNullOrWhiteSpace($InstallPath)) {
    if ($IsLinux -or $IsMacOS) {
        $InstallPath = "/usr/local/rag-client"
    } else {
        $InstallPath = "$env:LOCALAPPDATA\RagClient"
    }
}

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "RAG MCP Server - Client Installation" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Install Path: $InstallPath"
Write-Host "Server URL: $ServerUrl"
Write-Host ""

# Function to check prerequisites
function Test-Prerequisites {
    Write-Host "Checking prerequisites..." -ForegroundColor Yellow
    
    $missing = @()
    
    # Check .NET SDK (for building client library)
    if ($InstallClientLibrary) {
        try {
            $dotnetVersion = dotnet --version 2>$null
            if ($dotnetVersion) {
                Write-Host "✓ .NET SDK found: $dotnetVersion" -ForegroundColor Green
            } else {
                $missing += ".NET 10 SDK (required for client library)"
            }
        } catch {
            $missing += ".NET 10 SDK (required for client library)"
        }
    }
    
    if ($missing.Count -gt 0) {
        Write-Host ""
        Write-Host "Missing prerequisites:" -ForegroundColor Red
        $missing | ForEach-Object { Write-Host "  - $_" -ForegroundColor Red }
        Write-Host ""
        exit 1
    }
    
    Write-Host "✓ All prerequisites satisfied" -ForegroundColor Green
    Write-Host ""
}

# Function to install CLI
function Install-Cli {
    Write-Host "Installing CLI..." -ForegroundColor Yellow
    
    # Create installation directory
    New-Item -ItemType Directory -Path $InstallPath -Force | Out-Null
    
    # Publish CLI
    Write-Host "Publishing CLI..." -ForegroundColor Cyan
    
    if ($IsLinux) {
        dotnet publish Cli/RagServer.Cli.csproj -c Release -r linux-x64 --self-contained -o "$InstallPath"
    } elseif ($IsMacOS) {
        dotnet publish Cli/RagServer.Cli.csproj -c Release -r osx-x64 --self-contained -o "$InstallPath"
    } else {
        dotnet publish Cli/RagServer.Cli.csproj -c Release -r win-x64 --self-contained -o "$InstallPath"
    }
    
    if ($LASTEXITCODE -ne 0) {
        Write-Host "✗ CLI publication failed" -ForegroundColor Red
        exit 1
    }
    
    Write-Host "✓ CLI installed successfully" -ForegroundColor Green
    
    # Create CLI wrapper script
    $cliWrapper = Join-Path $InstallPath $(if ($IsWindows) { "rag-cli.bat" } else { "rag-cli" })
    
    if ($IsWindows) {
        @"
@echo off
"%InstallPath%\RagServer.Cli.exe" %*
"@ | Set-Content $cliWrapper
    } else {
        @"
#!/bin/bash
"$InstallPath/RagServer.Cli" "`$@"
"@ | Set-Content $cliWrapper
        
        # Make executable
        chmod +x $cliWrapper
    }
    
    Write-Host "✓ CLI wrapper created: $cliWrapper" -ForegroundColor Green
    Write-Host ""
}

# Function to install client library
function Install-ClientLibrary {
    Write-Host "Installing client library..." -ForegroundColor Yellow
    
    # Create packages directory
    $packagesPath = Join-Path $InstallPath "packages"
    New-Item -ItemType Directory -Path $packagesPath -Force | Out-Null
    
    # Pack client library
    Write-Host "Creating NuGet package..." -ForegroundColor Cyan
    dotnet pack Client/RagServer.Client.csproj -c Release -o $packagesPath
    
    if ($LASTEXITCODE -ne 0) {
        Write-Host "✗ Client library packaging failed" -ForegroundColor Red
        exit 1
    }
    
    Write-Host "✓ Client library package created" -ForegroundColor Green
    
    # Add to NuGet sources if on Windows
    if ($IsWindows) {
        Write-Host "Adding to NuGet sources..." -ForegroundColor Cyan
        dotnet nuget add source $packagesPath --name "RagClient" 2>$null
        Write-Host "✓ NuGet source added" -ForegroundColor Green
    }
    
    Write-Host ""
}

# Function to configure MCP client
function Set-McpClient {
    Write-Host "Configuring MCP client..." -ForegroundColor Yellow
    
    # Create configuration file
    $configPath = Join-Path $InstallPath "mcp-config.json"
    
    $config = @{
        mcpServers = @{
            rag = @{
                command = "dotnet"
                args = @("run", "--project", (Join-Path $PSScriptRoot "..\MCPserver.csproj"))
                env = @{
                    RAG_SERVER_URL = $ServerUrl
                }
            }
        }
    }
    
    $config | ConvertTo-Json -Depth 10 | Set-Content $configPath
    
    Write-Host "✓ MCP configuration created: $configPath" -ForegroundColor Green
    Write-Host ""
    Write-Host "Add this to your MCP client configuration:" -ForegroundColor Cyan
    Write-Host $configPath
    Write-Host ""
}

# Function to create environment file
function New-EnvironmentFile {
    Write-Host "Creating environment configuration..." -ForegroundColor Yellow
    
    $envPath = Join-Path $InstallPath "rag-client.env"
    
    @"
# RAG MCP Server Client Configuration
RAG_SERVER_URL=$ServerUrl
RAG_NAMESPACE=default
RAG_TIMEOUT=30
"@ | Set-Content $envPath
    
    Write-Host "✓ Environment file created: $envPath" -ForegroundColor Green
    Write-Host ""
}

# Function to create quick start guide
function New-QuickStartGuide {
    Write-Host "Creating quick start guide..." -ForegroundColor Yellow
    
    $guidePath = Join-Path $InstallPath "QUICKSTART.md"
    
    $cliPath = Join-Path $InstallPath $(if ($IsWindows) { "rag-cli.bat" } else { "rag-cli" })
    
    @"
# RAG MCP Server Client - Quick Start

## Installation Complete!

Your client has been installed to: $InstallPath

## Configuration

Server URL: $ServerUrl

## Usage

### CLI Commands

```bash
# Search
$cliPath -- --search "your query" 10

# Index documents
$cliPath -- --index /path/to/docs

# List documents
$cliPath -- --list

# Health check
$cliPath -- --health
```

### Interactive Mode

```bash
$cliPath
```

Then use commands:
- search <query> [limit]
- index <path>
- list
- delete <path>
- prune
- health
- help
- exit

### Using the Client Library

If you installed the client library, add it to your .NET project:

```xml
<ProjectReference Include="$InstallPath\packages\RagClient.0.1.0.nupkg" />
```

Or if using NuGet:

```xml
<PackageReference Include="RagClient" Version="0.1.0" />
```

## Next Steps

1. Configure your MCP client (if applicable)
2. Index your documents
3. Start searching!

## Support

- Documentation: See docs/ directory
- Issues: https://github.com/adrobotov/rag-mcp-server/issues
"@ | Set-Content $guidePath
    
    Write-Host "✓ Quick start guide created: $guidePath" -ForegroundColor Green
    Write-Host ""
}

# Function to add to PATH (Windows)
function Add-ToPath {
    if (-not $IsWindows) {
        return
    }
    
    Write-Host "Adding to PATH..." -ForegroundColor Yellow
    
    $currentPath = [Environment]::GetEnvironmentVariable("Path", "User")
    $newPath = "$InstallPath;$currentPath"
    
    [Environment]::SetEnvironmentVariable("Path", $newPath, "User")
    
    Write-Host "✓ Added to user PATH" -ForegroundColor Green
    Write-Host ""
    Write-Host "⚠ Please restart your terminal for PATH changes to take effect" -ForegroundColor Yellow
    Write-Host ""
}

# Main execution
try {
    Test-Prerequisites
    
    # Create installation directory
    New-Item -ItemType Directory -Path $InstallPath -Force | Out-Null
    
    # Install CLI
    Install-Cli
    
    # Install client library if requested
    if ($InstallClientLibrary) {
        Install-ClientLibrary
    }
    
    # Configure MCP client if requested
    if ($ConfigureMcp) {
        Set-McpClient
    }
    
    # Create environment file
    New-EnvironmentFile
    
    # Create quick start guide
    New-QuickStartGuide
    
    # Add to PATH on Windows
    Add-ToPath
    
    Write-Host "========================================" -ForegroundColor Green
    Write-Host "Client installation completed!" -ForegroundColor Green
    Write-Host "========================================" -ForegroundColor Green
    Write-Host ""
    Write-Host "Installation summary:" -ForegroundColor Cyan
    Write-Host "  CLI: $InstallPath"
    Write-Host "  Server: $ServerUrl"
    Write-Host "  Quick start: $InstallPath\QUICKSTART.md"
    Write-Host ""
    Write-Host "Next steps:" -ForegroundColor Cyan
    Write-Host "1. Review QUICKSTART.md"
    Write-Host "2. Configure MCP client (if needed)"
    Write-Host "3. Index your documents"
    Write-Host "4. Start using the CLI or client library"
    Write-Host ""
    
} catch {
    Write-Host "========================================" -ForegroundColor Red
    Write-Host "Installation failed!" -ForegroundColor Red
    Write-Host "========================================" -ForegroundColor Red
    Write-Host ""
    Write-Host "Error: $_" -ForegroundColor Red
    Write-Host ""
    exit 1
}