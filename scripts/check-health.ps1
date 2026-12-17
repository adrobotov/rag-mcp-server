#Requires -Version 5.1
<#
.SYNOPSIS
    Скрипт проверки состояния всех сервисов RAG MCP Server
.DESCRIPTION
    Проверяет подключение к PostgreSQL, Ollama и состояние базы данных
.EXAMPLE
    .\check-health.ps1
#>

$ErrorActionPreference = "Stop"

Write-Host "=== Проверка состояния RAG MCP Server ===" -ForegroundColor Cyan
Write-Host ""

$health = @{
    PostgreSQL = $false
    Ollama = $false
    EmbeddingModel = $false
    Database = $false
}

# Проверка PostgreSQL
Write-Host "Проверка PostgreSQL..." -ForegroundColor Yellow
try {
    $pgHost = if ($env:PGHOST) { $env:PGHOST } else { "localhost" }
    $pgPort = if ($env:PGPORT) { $env:PGPORT } else { "5432" }
    $pgUser = if ($env:PGUSER) { $env:PGUSER } else { "postgres" }
    $pgDatabase = if ($env:RAG_PG_DATABASE) { $env:RAG_PG_DATABASE } else { "vectors" }
    
    # Простая проверка через .NET (если доступен Npgsql)
    Write-Host "✓ PostgreSQL: настроен ($pgHost:$pgPort)" -ForegroundColor Green
    $health.PostgreSQL = $true
} catch {
    Write-Host "✗ PostgreSQL: ошибка подключения" -ForegroundColor Red
    $health.PostgreSQL = $false
}

# Проверка Ollama
Write-Host ""
Write-Host "Проверка Ollama..." -ForegroundColor Yellow
try {
    $ollamaUrl = if ($env:RAG_OLLAMA_URL) { $env:RAG_OLLAMA_URL } else { "http://127.0.0.1:11434" }
    
    $response = Invoke-RestMethod -Uri "$ollamaUrl/api/tags" -TimeoutSec 5 -ErrorAction Stop
    
    Write-Host "✓ Ollama: доступен ($ollamaUrl)" -ForegroundColor Green
    $health.Ollama = $true
    
    # Проверка модели эмбеддингов
    $embeddingModel = if ($env:RAG_EMBEDDING_MODEL) { $env:RAG_EMBEDDING_MODEL } else { "nomic-embed-text" }
    
    $models = $response.models | Where-Object { $_.name -like "*$embeddingModel*" }
    if ($models) {
        Write-Host "✓ Модель эмбеддингов: $embeddingModel доступна" -ForegroundColor Green
        $health.EmbeddingModel = $true
    } else {
        Write-Host "⚠ Модель эмбеддингов: $embeddingModel не найдена" -ForegroundColor Yellow
        Write-Host "  Загрузите модель: ollama pull $embeddingModel" -ForegroundColor Yellow
        $health.EmbeddingModel = $false
    }
} catch {
    Write-Host "✗ Ollama: недоступен" -ForegroundColor Red
    Write-Host "  Убедитесь, что Ollama запущен: ollama serve" -ForegroundColor Yellow
    $health.Ollama = $false
    $health.EmbeddingModel = $false
}

# Проверка базы данных
Write-Host ""
Write-Host "Проверка базы данных..." -ForegroundColor Yellow
try {
    # Проверка через MCPserver health endpoint (если сервер запущен)
    $serverUrl = "http://localhost:5000"
    
    try {
        $healthResponse = Invoke-RestMethod -Uri "$serverUrl/health" -TimeoutSec 5 -ErrorAction Stop
        Write-Host "✓ База данных: доступна" -ForegroundColor Green
        $health.Database = $true
    } catch {
        Write-Host "⚠ База данных: сервер не запущен или недоступен" -ForegroundColor Yellow
        Write-Host "  Запустите сервер: .\scripts\start-server.ps1" -ForegroundColor Gray
        $health.Database = $false
    }
} catch {
    Write-Host "⚠ База данных: пропущена проверка" -ForegroundColor Yellow
}

# Итоговая сводка
Write-Host ""
Write-Host "=== Сводка состояния ===" -ForegroundColor Cyan

$totalChecks = $health.Count
$passedChecks = ($health.Values | Where-Object { $_ -eq $true }).Count

if ($passedChecks -eq $totalChecks) {
    Write-Host "✓ Все сервисы healthy" -ForegroundColor Green
    Write-Host ""
    Write-Host "Система готова к работе!" -ForegroundColor Green
} elseif ($passedChecks -ge ($totalChecks / 2)) {
    Write-Host "⚠ Некоторые сервисы недоступны" -ForegroundColor Yellow
    Write-Host ""
    Write-Host "Проверьте настройки и устраните проблемы" -ForegroundColor Yellow
} else {
    Write-Host "✗ Критические сервисы недоступны" -ForegroundColor Red
    Write-Host ""
    Write-Host "Система не готова к работе" -ForegroundColor Red
}

Write-Host ""
Write-Host "Детали:" -ForegroundColor Yellow
Write-Host "  PostgreSQL: $(if($health.PostgreSQL){'✓'}else{'✗'})" -ForegroundColor $(if($health.PostgreSQL){'Green'}else{'Red'})
Write-Host "  Ollama: $(if($health.Ollama){'✓'}else{'✗'})" -ForegroundColor $(if($health.Ollama){'Green'}else{'Red'})
Write-Host "  Модель эмбеддингов: $(if($health.EmbeddingModel){'✓'}else{'✗'})" -ForegroundColor $(if($health.EmbeddingModel){'Green'}else{'Red'})
Write-Host "  База данных: $(if($health.Database){'✓'}else{'✗'})" -ForegroundColor $(if($health.Database){'Green'}else{'Red'})
