#Requires -Version 5.1
<#
.SYNOPSIS
    Скрипт проверки настройки PostgreSQL для RAG MCP Server
.DESCRIPTION
    Проверяает подключение, расширение pgvector, таблицы и индексы
.PARAMETER ConnectionString
    Строка подключения к PostgreSQL
.EXAMPLE
    .\check-postgresql.ps1
#>

param(
    [Parameter(Mandatory=$false)]
    [string]$ConnectionString = ""
)

$ErrorActionPreference = "Stop"

Write-Host "=== Проверка PostgreSQL для RAG MCP Server ===" -ForegroundColor Cyan
Write-Host ""

# Использование переменных окружения, если строка подключения не указана
if ([string]::IsNullOrWhiteSpace($ConnectionString)) {
    $pgHost = if ($env:PGHOST) { $env:PGHOST } else { "localhost" }
    $pgPort = if ($env:PGPORT) { $env:PGPORT } else { "5432" }
    $pgUser = if ($env:PGUSER) { $env:PGUSER } else { "postgres" }
    $pgPassword = if ($env:PGPASSWORD) { $env:PGPASSWORD } else { "" }
    $pgDatabase = if ($env:RAG_PG_DATABASE) { $env:RAG_PG_DATABASE } else { "vectors" }
    
    $ConnectionString = "Host=$pgHost;Port=$pgPort;Database=$pgDatabase;Username=$pgUser;Password=$pgPassword"
}

Write-Host "Строка подключения: $ConnectionString" -ForegroundColor Yellow
Write-Host ""

$checks = @{
    Connection = $false
    PgVector = $false
    Tables = $false
    Indexes = $false
    Data = $false
}

# Проверка подключения
Write-Host "Проверка подключения..." -ForegroundColor Yellow
try {
    $result = & psql $ConnectionString -c "SELECT version();" 2>&1
    
    if ($LASTEXITCODE -eq 0) {
        Write-Host "✓ Подключение успешно" -ForegroundColor Green
        $checks.Connection = $true
    } else {
        throw $result
    }
} catch {
    Write-Host "✗ Ошибка подключения" -ForegroundColor Red
    Write-Host "  $_" -ForegroundColor Red
}

# Проверка pgvector
Write-Host ""
Write-Host "Проверка расширения pgvector..." -ForegroundColor Yellow
try {
    $vectorCheck = & psql $ConnectionString -t -c "SELECT extversion FROM pg_extension WHERE extname = 'vector';" 2>&1
    
    if ($LASTEXITCODE -eq 0 -and $vectorCheck.ToString().Trim()) {
        $version = $vectorCheck.ToString().Trim()
        Write-Host "✓ pgvector установлен, версия: $version" -ForegroundColor Green
        $checks.PgVector = $true
    } else {
        throw "pgvector не найден"
    }
} catch {
    Write-Host "✗ pgvector не найден" -ForegroundColor Red
    Write-Host "  Выполните: CREATE EXTENSION vector;" -ForegroundColor Yellow
}

# Проверка таблиц
Write-Host ""
Write-Host "Проверка таблиц..." -ForegroundColor Yellow
try {
    $tables = & psql $ConnectionString -t -c "SELECT tablename FROM pg_tables WHERE schemaname = 'public' ORDER BY tablename;" 2>&1
    
    if ($LASTEXITCODE -eq 0) {
        $tableList = $tables.ToString().Trim() -split "`n" | Where-Object { $_.Trim() }
        
        $expectedTables = @("documents", "chunks", "rag_meta")
        $foundTables = @()
        
        foreach ($table in $tableList) {
            $tableName = $table.Trim()
            if ($expectedTables -contains $tableName) {
                $foundTables += $tableName
            }
        }
        
        if ($foundTables.Count -gt 0) {
            Write-Host "✓ Найдены таблицы: $($foundTables -join ', ')" -ForegroundColor Green
            $checks.Tables = $true
        } else {
            Write-Host "⚠ Таблицы не найдены (возможно, база пуста)" -ForegroundColor Yellow
        }
    }
} catch {
    Write-Host "⚠ Не удалось проверить таблицы" -ForegroundColor Yellow
}

# Проверка индексов
Write-Host ""
Write-Host "Проверка индексов..." -ForegroundColor Yellow
try {
    $indexes = & psql $ConnectionString -t -c "SELECT indexname FROM pg_indexes WHERE schemaname = 'public' ORDER BY indexname;" 2>&1
    
    if ($LASTEXITCODE -eq 0) {
        $indexList = $indexes.ToString().Trim() -split "`n" | Where-Object { $_.Trim() }
        
        if ($indexList.Count -gt 0) {
            Write-Host "✓ Найдены индексы: $($indexList.Count) шт." -ForegroundColor Green
            
            # Проверка конкретных индексов
            $hnswIndex = $indexList | Where-Object { $_ -like "*hnsw*" }
            $ginIndex = $indexList | Where-Object { $_ -like "*gin*" -or $_ -like "*fts*" }
            
            if ($hnswIndex) {
                Write-Host "  ✓ HNSW индекс найден" -ForegroundColor Green
            }
            
            if ($ginIndex) {
                Write-Host "  ✓ GIN индекс найден" -ForegroundColor Green
            }
            
            $checks.Indexes = $true
        } else {
            Write-Host "⚠ Индексы не найдены" -ForegroundColor Yellow
        }
    }
} catch {
    Write-Host "⚠ Не удалось проверить индексы" -ForegroundColor Yellow
}

# Проверка данных
Write-Host ""
Write-Host "Проверка данных..." -ForegroundColor Yellow
try {
    $docCount = & psql $ConnectionString -t -c "SELECT COUNT(*) FROM documents;" 2>&1
    $chunkCount = & psql $ConnectionString -t -c "SELECT COUNT(*) FROM chunks;" 2>&1
    
    if ($LASTEXITCODE -eq 0) {
        $docs = $docCount.ToString().Trim()
        $chunks = $chunkCount.ToString().Trim()
        
        Write-Host "✓ Documents: $docs" -ForegroundColor Green
        Write-Host "✓ Chunks: $chunks" -ForegroundColor Green
        
        if ([int]$docs -gt 0 -or [int]$chunks -gt 0) {
            $checks.Data = $true
        }
    }
} catch {
    Write-Host "⚠ База данных пуста или таблицы не существуют" -ForegroundColor Yellow
}

# Итоговая сводка
Write-Host ""
Write-Host "=== Сводка проверки ===" -ForegroundColor Cyan

$totalChecks = $checks.Count
$passedChecks = ($checks.Values | Where-Object { $_ -eq $true }).Count

if ($passedChecks -eq $totalChecks) {
    Write-Host "✓ Все проверки пройдены" -ForegroundColor Green
} elseif ($passedChecks -ge ($totalChecks / 2)) {
    Write-Host "⚠ Некоторые проверки не пройдены" -ForegroundColor Yellow
} else {
    Write-Host "✗ Критические проверки не пройдены" -ForegroundColor Red
}

Write-Host ""
Write-Host "Детали:" -ForegroundColor Yellow
Write-Host "  Подключение: $(if($checks.Connection){'✓'}else{'✗'})" -ForegroundColor $(if($checks.Connection){'Green'}else{'Red'})
Write-Host "  pgvector: $(if($checks.PgVector){'✓'}else{'✗'})" -ForegroundColor $(if($checks.PgVector){'Green'}else{'Red'})
Write-Host "  Таблицы: $(if($checks.Tables){'✓'}else{'⚠'})" -ForegroundColor $(if($checks.Tables){'Green'}else{'Yellow'})
Write-Host "  Индексы: $(if($checks.Indexes){'✓'}else{'⚠'})" -ForegroundColor $(if($checks.Indexes){'Green'}else{'Yellow'})
Write-Host "  Данные: $(if($checks.Data){'✓'}else{'⚠'})" -ForegroundColor $(if($checks.Data){'Green'}else{'Yellow'})
