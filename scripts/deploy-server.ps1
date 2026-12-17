#Requires -Version 5.1
<#
.SYNOPSIS
    Deploys RAG MCP Server to a production server.
.DESCRIPTION
    This script deploys the RAG MCP Server application to a production server.
    It can deploy using Docker or as a standalone .NET application.
.PARAMETER Method
    Deployment method: Docker or Standalone
.PARAMETER Version
    Version tag for Docker image and deployment (e.g., v1.0.0, latest)
.PARAMETER InstallPath
    Installation directory (default: /opt/rag-server or C:\rag-server)
.PARAMETER ServiceName
    Service name for systemd/Windows service (default: rag-server)
.PARAMETER ConfigureService
    Configure as a system service
.PARAMETER StartService
    Start the service after deployment
.EXAMPLE
    .\deploy-server.ps1 -Method Docker -Version v1.0.0
    .\deploy-server.ps1 -Method Standalone -Version v1.0.0 -InstallPath "C:\rag-server" -ConfigureService
#>

[CmdletBinding()]
param(
    [ValidateSet("Docker", "Standalone")]
    [string]$Method = "Docker",
    
    [string]$Version = "latest",
    
    [string]$InstallPath,
    
    [string]$ServiceName = "rag-server",
    
    [switch]$ConfigureService,
    
    [switch]$StartService
)

$ErrorActionPreference = "Stop"

# Set default install path based on OS
if ([string]::IsNullOrWhiteSpace($InstallPath)) {
    if ($IsLinux -or $IsMacOS) {
        $InstallPath = "/opt/rag-server"
    } else {
        $InstallPath = "C:\rag-server"
    }
}

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "RAG MCP Server - Deployment Script" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Method: $Method"
Write-Host "Version: $Version"
Write-Host "Install Path: $InstallPath"
Write-Host ""

# Function to check prerequisites
function Test-Prerequisites {
    Write-Host "Checking prerequisites..." -ForegroundColor Yellow
    
    $missing = @()
    
    # Check .NET SDK
    try {
        $dotnetVersion = dotnet --version 2>$null
        if ($dotnetVersion) {
            Write-Host "✓ .NET SDK found: $dotnetVersion" -ForegroundColor Green
        } else {
            $missing += ".NET 10 SDK"
        }
    } catch {
        $missing += ".NET 10 SDK"
    }
    
    # Check Docker (if using Docker method)
    if ($Method -eq "Docker") {
        try {
            docker --version 2>$null | Out-Null
            if ($LASTEXITCODE -eq 0) {
                Write-Host "✓ Docker found" -ForegroundColor Green
            } else {
                $missing += "Docker"
            }
        } catch {
            $missing += "Docker"
        }
    }
    
    # Check PostgreSQL (for standalone)
    if ($Method -eq "Standalone") {
        try {
            $pgVersion = psql --version 2>$null
            if ($pgVersion) {
                Write-Host "✓ PostgreSQL client found" -ForegroundColor Green
            } else {
                Write-Warning "PostgreSQL client not found (needed for database setup)"
            }
        } catch {
            Write-Warning "PostgreSQL client not found (needed for database setup)"
        }
    }
    
    if ($missing.Count -gt 0) {
        Write-Host ""
        Write-Host "Missing prerequisites:" -ForegroundColor Red
        $missing | ForEach-Object { Write-Host "  - $_" -ForegroundColor Red }
        Write-Host ""
        Write-Host "Please install missing prerequisites and run again." -ForegroundColor Yellow
        exit 1
    }
    
    Write-Host "✓ All prerequisites satisfied" -ForegroundColor Green
    Write-Host ""
}

# Function to deploy using Docker
function Deploy-Docker {
    Write-Host "Deploying using Docker..." -ForegroundColor Yellow
    
    # Build image
    Write-Host "Building Docker image..." -ForegroundColor Cyan
    docker build -t "rag-mcp-server:$Version" -f Dockerfile .
    
    if ($LASTEXITCODE -ne 0) {
        Write-Host "✗ Docker build failed" -ForegroundColor Red
        exit 1
    }
    
    Write-Host "✓ Docker image built successfully" -ForegroundColor Green
    
    # Create deployment directory
    Write-Host "Creating deployment directory..." -ForegroundColor Cyan
    New-Item -ItemType Directory -Path $InstallPath -Force | Out-Null
    
    # Copy docker-compose file
    Copy-Item "docker-compose.prod.yml" "$InstallPath\" -Force
    Copy-Item ".env.example" "$InstallPath\.env.example" -Force
    
    # Create .env from example if it doesn't exist
    $envFile = Join-Path $InstallPath ".env"
    if (-not (Test-Path $envFile)) {
        Copy-Item ".env.example" $envFile
        Write-Host "⚠ Created .env file - please edit with your configuration" -ForegroundColor Yellow
    }
    
    Write-Host "✓ Docker deployment files created in $InstallPath" -ForegroundColor Green
    Write-Host ""
    Write-Host "To start the services:" -ForegroundColor Cyan
    Write-Host "  cd $InstallPath"
    Write-Host "  RAG_MCP_VERSION=$Version docker-compose -f docker-compose.prod.yml up -d"
    Write-Host ""
}

# Function to deploy as standalone
function Deploy-Standalone {
    Write-Host "Deploying as standalone application..." -ForegroundColor Yellow
    
    # Create installation directory
    Write-Host "Creating installation directory..." -ForegroundColor Cyan
    New-Item -ItemType Directory -Path $InstallPath -Force | Out-Null
    
    # Publish application
    Write-Host "Publishing application..." -ForegroundColor Cyan
    
    if ($IsLinux) {
        dotnet publish MCPserver.csproj -c Release -r linux-x64 --self-contained -o "$InstallPath"
    } elseif ($IsMacOS) {
        dotnet publish MCPserver.csproj -c Release -r osx-x64 --self-contained -o "$InstallPath"
    } else {
        dotnet publish MCPserver.csproj -c Release -r win-x64 --self-contained -o "$InstallPath"
    }
    
    if ($LASTEXITCODE -ne 0) {
        Write-Host "✗ Publication failed" -ForegroundColor Red
        exit 1
    }
    
    Write-Host "✓ Application published successfully" -ForegroundColor Green
    
    # Create configuration file
    $configPath = Join-Path $InstallPath "appsettings.json"
    if (-not (Test-Path $configPath)) {
        @{
            RagOptions = @{
                ConnectionString = "Host=localhost;Port=5432;Database=vectors;Username=postgres;Password=***"
                OllamaUrl = "http://localhost:11434"
                EmbeddingModel = "nomic-embed-text"
                ChunkSize = 1000
                ChunkOverlap = 150
            }
        } | ConvertTo-Json -Depth 10 | Set-Content $configPath
        
        Write-Host "⚠ Created appsettings.json - please edit with your configuration" -ForegroundColor Yellow
    }
    
    # Create environment file template
    $envTemplate = Join-Path $InstallPath "rag-server.env"
    if (-not (Test-Path $envTemplate)) {
        @"
# RAG MCP Server Environment Configuration
RAG_PG_CONNECTION=Host=localhost;Port=5432;Database=vectors;Username=postgres;Password=***
RAG_OLLAMA_URL=http://localhost:11434
RAG_EMBEDDING_MODEL=nomic-embed-text
RAG_CHUNK_SIZE=1000
RAG_CHUNK_OVERLAP=150
RAG_NAMESPACE=default
"@ | Set-Content $envTemplate
        
        Write-Host "⚠ Created rag-server.env - please edit with your configuration" -ForegroundColor Yellow
    }
    
    Write-Host "✓ Standalone deployment completed in $InstallPath" -ForegroundColor Green
    Write-Host ""
}

# Function to configure system service
function Set-SystemService {
    Write-Host "Configuring system service..." -ForegroundColor Yellow
    
    if ($IsLinux) {
        # Create systemd service file
        $serviceContent = @"
[Unit]
Description=RAG MCP Server
After=network.target postgresql.service

[Service]
Type=simple
User=rag
WorkingDirectory=$InstallPath
EnvironmentFile=$InstallPath/rag-server.env
ExecStart=$InstallPath/MCPserver
Restart=always
RestartSec=10
StandardOutput=journal
StandardError=journal

[Install]
WantedBy=multi-user.target
"@
        
        $serviceFile = "/etc/systemd/system/$ServiceName.service"
        $serviceContent | Set-Content $serviceFile -Force
        
        Write-Host "✓ Systemd service file created: $serviceFile" -ForegroundColor Green
        Write-Host ""
        Write-Host "To enable and start the service:" -ForegroundColor Cyan
        Write-Host "  sudo systemctl daemon-reload"
        Write-Host "  sudo systemctl enable $ServiceName"
        Write-Host "  sudo systemctl start $ServiceName"
        Write-Host ""
        
    } elseif ($IsWindows) {
        # Create Windows service using sc.exe
        $exePath = Join-Path $InstallPath "MCPserver.exe"
        
        Write-Host "Creating Windows service..." -ForegroundColor Cyan
        sc.exe create $ServiceName binPath= "`"$exePath`"" start= auto
        
        if ($LASTEXITCODE -eq 0) {
            Write-Host "✓ Windows service created: $ServiceName" -ForegroundColor Green
            Write-Host ""
            Write-Host "To start the service:" -ForegroundColor Cyan
            Write-Host "  Start-Service $ServiceName"
            Write-Host ""
        } else {
            Write-Host "✗ Failed to create Windows service" -ForegroundColor Red
        }
    }
}

# Function to start service
function Start-ServiceIfNeeded {
    if (-not $StartService) {
        return
    }
    
    Write-Host "Starting service..." -ForegroundColor Yellow
    
    if ($IsLinux) {
        sudo systemctl start $ServiceName
        if ($LASTEXITCODE -eq 0) {
            Write-Host "✓ Service started" -ForegroundColor Green
        }
    } elseif ($IsWindows) {
        Start-Service $ServiceName
        if ($?) {
            Write-Host "✓ Service started" -ForegroundColor Green
        }
    }
}

# Function to verify deployment
function Test-Deployment {
    Write-Host "Verifying deployment..." -ForegroundColor Yellow
    
    if ($Method -eq "Docker") {
        Write-Host "Checking Docker containers..." -ForegroundColor Cyan
        docker-compose -f "$InstallPath\docker-compose.prod.yml" ps
    } else {
        $exePath = Join-Path $InstallPath $(if ($IsWindows) { "MCPserver.exe" } else { "MCPserver" })
        
        if (Test-Path $exePath) {
            Write-Host "✓ Executable found: $exePath" -ForegroundColor Green
        } else {
            Write-Host "✗ Executable not found" -ForegroundColor Red
        }
    }
    
    Write-Host ""
    Write-Host "Deployment verification complete" -ForegroundColor Green
    Write-Host ""
}

# Main execution
try {
    Test-Prerequisites
    
    if ($Method -eq "Docker") {
        Deploy-Docker
    } else {
        Deploy-Standalone
        
        if ($ConfigureService) {
            Set-SystemService
        }
        
        Start-ServiceIfNeeded
    }
    
    Test-Deployment
    
    Write-Host "========================================" -ForegroundColor Green
    Write-Host "Deployment completed successfully!" -ForegroundColor Green
    Write-Host "========================================" -ForegroundColor Green
    Write-Host ""
    Write-Host "Next steps:" -ForegroundColor Cyan
    Write-Host "1. Review and edit configuration files"
    Write-Host "2. Set up PostgreSQL with pgvector"
    Write-Host "3. Set up Ollama with embedding model"
    Write-Host "4. Start the service"
    Write-Host "5. Index your documents"
    Write-Host ""
    
} catch {
    Write-Host "========================================" -ForegroundColor Red
    Write-Host "Deployment failed!" -ForegroundColor Red
    Write-Host "========================================" -ForegroundColor Red
    Write-Host ""
    Write-Host "Error: $_" -ForegroundColor Red
    Write-Host ""
    Write-Host "Please check the error message above and try again." -ForegroundColor Yellow
    exit 1
}