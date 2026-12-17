#Requires -Version 5.1
<#
.SYNOPSIS
    Скрипт запуска RAG MCP Server
.DESCRIPTION
    Запускает RAG MCP Server в консольном режиме
.PARAMETER Port
    Порт для запуска (по умолчанию 5000)
.PARAMETER Environment
    Окружение (Development/Production)
.PARAMETER DetailedLogging
    Подробный вывод логов
.EXAMPLE
    .\start-server.ps1 -Port 5000 -Environment Production
#>

param(
    [Parameter(Mandatory=$false)]
    [int]$Port = 5000,
    
    [Parameter(Mandatory=$false)]
    [ValidateSet("Development", "Production")]
    [string]$Environment = "Development",
    
    [Parameter(Mandatory=$false)]
    [switch]$DetailedLogging
)

$ErrorActionPreference = "Stop"

Write-Host "=== Запуск RAG MCP Server ===" -ForegroundColor Cyan
Write-Host "Порт: $Port" -ForegroundColor Yellow
Write-Host "Окружение: $Environment" -ForegroundColor Yellow
Write-Host ""

# Установка переменных окружения
$env:ASPNETCORE_ENVIRONMENT = $Environment
$env:ASPNETCORE_URLS = "http://localhost:$Port"

# Проверка зависимостей
Write-Host "Проверка зависимостей..." -ForegroundColor Yellow

# Проверка PostgreSQL
try {
    $pgConnection = $env:RAG_PG_CONNECTION
    if (-not $pgConnection) {
        $pgHost = if ($env:PGHOST) { $env:PGHOST } else { "localhost" }
        $pgPort = if ($env:PGPORT) { $env:PGPORT } else { "5432" }
        $pgUser = if ($env:PGUSER) { $env:PGUSER } else { "postgres" }
        $pgDatabase = if ($env:RAG_PG_DATABASE) { $env:RAG_PG_DATABASE } else { "vectors" }
        
        $env:RAG_PG_CONNECTION = "Host=$pgHost;Port=$pgPort;Database=$pgDatabase;Username=$pgUser;Password=$(if($env:PGPASSWORD){$env:PGPASSWORD}else{''})"
    }
    Write-Host "✓ PostgreSQL: настроен" -ForegroundColor Green
} catch {
    Write-Host "✗ PostgreSQL: ошибка подключения" -ForegroundColor Red
    exit 1
}

# Проверка Ollama
try {
    $ollamaUrl = if ($env:RAG_OLLAMA_URL) { $env:RAG_OLLAMA_URL } else { "http://127.0.0.1:11434" }
    $env:RAG_OLLAMA_URL = $ollamaUrl
    
    $response = Invoke-RestMethod -Uri "$ollamaUrl/api/tags" -TimeoutSec 5 -ErrorAction Stop
    Write-Host "✓ Ollama: доступен" -ForegroundColor Green
} catch {
    Write-Host "✗ Ollama: недоступен" -ForegroundColor Red
    Write-Host "  Убедитесь, что Ollama запущен: ollama serve" -ForegroundColor Yellow
}

# Запуск сервера
Write-Host ""
Write-Host "Запуск сервера на порту $Port..." -ForegroundColor Cyan
Write-Host ""

if ($DetailedLogging) {
    $verboseFlag = "--verbosity detailed"
} else {
    $verboseFlag = "--verbosity normal"
}

# Запуск через dotnet run
$projectRoot = Split-Path $PSScriptRoot -Parent
$projectFile = "$projectRoot/MCPserver.csproj"

# Собираем и запускаем только MCPserver (не solution)
Push-Location $projectRoot
try {
    dotnet build $projectFile -c Release --no-restore
    if ($LASTEXITCODE -eq 0) {
        dotnet run --project $projectFile --no-build -c Release -- $verboseFlag
    }
} finally {
    Pop-Location
}

Write-Host ""
Write-Host "Сервер остановлен" -ForegroundColor Yellow
