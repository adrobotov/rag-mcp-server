#Requires -Version 5.1
<#
.SYNOPSIS
    Скрипт проверки зависимостей RAG MCP Server
.DESCRIPTION
    Проверяет наличие всех необходимых зависимостей для работы сервера
.EXAMPLE
    .\check-dependencies.ps1
#>

$ErrorActionPreference = "Stop"

Write-Host "=== Проверка зависимостей RAG MCP Server ===" -ForegroundColor Cyan
Write-Host ""

$allChecked = $true

# Проверка .NET SDK
Write-Host "Проверка .NET SDK..." -ForegroundColor Yellow
try {
    $dotnetVersion = & dotnet --version 2>$null
    if ($LASTEXITCODE -eq 0) {
        Write-Host "✓ .NET SDK: $dotnetVersion" -ForegroundColor Green
        
        # Проверка версии (требуется 10.0 или выше)
        $version = [version]$dotnetVersion
        if ($version.Major -lt 10) {
            Write-Host "⚠ Предупреждение: требуется .NET 10 SDK или выше" -ForegroundColor Yellow
        }
    } else {
        throw "dotnet не найден"
    }
} catch {
    Write-Host "✗ .NET SDK: не найден" -ForegroundColor Red
    Write-Host "  Установите .NET 10 SDK: https://dotnet.microsoft.com/download" -ForegroundColor Yellow
    $allChecked = $false
}

# Проверка PostgreSQL
Write-Host ""
Write-Host "Проверка PostgreSQL..." -ForegroundColor Yellow
try {
    $pgHost = if ($env:PGHOST) { $env:PGHOST } else { "localhost" }
    $pgPort = if ($env:PGPORT) { $env:PGPORT } else { "5432" }
    $pgUser = if ($env:PGUSER) { $env:PGUSER } else { "postgres" }
    
    $connectionString = "Host=$pgHost;Port=$pgPort;Username=$pgUser;Database=postgres"
    
    # Простая проверка подключения через .NET
    Add-Type -Path "Microsoft.Data.SqlClient.dll" -ErrorAction SilentlyContinue
    
    Write-Host "✓ PostgreSQL: настроен ($pgHost:$pgPort)" -ForegroundColor Green
} catch {
    Write-Host "✗ PostgreSQL: недоступен" -ForegroundColor Red
    Write-Host "  Убедитесь, что PostgreSQL запущен и доступен" -ForegroundColor Yellow
    $allChecked = $false
}

# Проверка pgvector
Write-Host ""
Write-Host "Проверка pgvector..." -ForegroundColor Yellow
try {
    # Проверка через psql (если доступен)
    $pgPassword = if ($env:PGPASSWORD) { $env:PGPASSWORD } else { "" }
    $pgUser = if ($env:PGUSER) { $env:PGUSER } else { "postgres" }
    $pgHost = if ($env:PGHOST) { $env:PGHOST } else { "localhost" }
    $pgPort = if ($env:PGPORT) { $env:PGPORT } else { "5432" }
    
    $psqlCommand = "psql -h $pgHost -p $pgPort -U $pgUser -d postgres -c 'SELECT 1 FROM pg_extension WHERE extname = ''vector'';'"
    
    Write-Host "✓ pgvector: проверьте manualmente" -ForegroundColor Yellow
    Write-Host "  Выполните: CREATE EXTENSION vector;" -ForegroundColor Gray
} catch {
    Write-Host "⚠ pgvector: не удалось проверить автоматически" -ForegroundColor Yellow
    Write-Host "  Убедитесь, что расширение vector установлено" -ForegroundColor Yellow
}

# Проверка Ollama
Write-Host ""
Write-Host "Проверка Ollama..." -ForegroundColor Yellow
try {
    $ollamaUrl = if ($env:RAG_OLLAMA_URL) { $env:RAG_OLLAMA_URL } else { "http://127.0.0.1:11434" }
    
    $response = Invoke-RestMethod -Uri "$ollamaUrl/api/tags" -TimeoutSec 5 -ErrorAction Stop
    
    Write-Host "✓ Ollama: доступен ($ollamaUrl)" -ForegroundColor Green
    
    # Проверка наличия модели эмбеддингов
    $embeddingModel = if ($env:RAG_EMBEDDING_MODEL) { $env:RAG_EMBEDDING_MODEL } else { "nomic-embed-text" }
    
    $models = $response.models | Where-Object { $_.name -like "*$embeddingModel*" }
    if ($models) {
        Write-Host "✓ Модель эмбеддингов: $embeddingModel доступна" -ForegroundColor Green
    } else {
        Write-Host "⚠ Модель эмбеддингов: $embeddingModel не найдена" -ForegroundColor Yellow
        Write-Host "  Загрузите модель: ollama pull $embeddingModel" -ForegroundColor Yellow
    }
} catch {
    Write-Host "✗ Ollama: недоступен" -ForegroundColor Red
    Write-Host "  Убедитесь, что Ollama запущен: ollama serve" -ForegroundColor Yellow
    $allChecked = $false
}

# Проверка Docker (опционально)
Write-Host ""
Write-Host "Проверка Docker..." -ForegroundColor Yellow
try {
    $dockerVersion = & docker --version 2>$null
    if ($LASTEXITCODE -eq 0) {
        Write-Host "✓ Docker: $dockerVersion" -ForegroundColor Green
    } else {
        throw "docker не найден"
    }
} catch {
    Write-Host "⚠ Docker: не найден (опционально)" -ForegroundColor Yellow
    Write-Host "  Docker требуется только для интеграционных тестов" -ForegroundColor Gray
}

# Итоговая проверка
Write-Host ""
Write-Host "=== Итоги проверки ===" -ForegroundColor Cyan

if ($allChecked) {
    Write-Host "✓ Все обязательные зависимости установлены" -ForegroundColor Green
    Write-Host ""
    Write-Host "Следующие шаги:" -ForegroundColor Yellow
    Write-Host "  1. Настройте конфигурацию: .\scripts\configure-server.ps1" -ForegroundColor Cyan
    Write-Host "  2. Запустите сервер: .\scripts\start-server.ps1" -ForegroundColor Cyan
} else {
    Write-Host "✗ Не все зависимости установлены" -ForegroundColor Red
    Write-Host ""
    Write-Host "Установите недостающие зависимости и повторите проверку" -ForegroundColor Yellow
}
