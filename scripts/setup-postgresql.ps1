#Requires -Version 5.1
<#
.SYNOPSIS
    Скрипт настройки PostgreSQL для RAG MCP Server
.DESCRIPTION
    Настраивает PostgreSQL: создаёт базу данных, включает расширение pgvector,
    создаёт пользователя и настраивает права доступа
.PARAMETER Host
    Хост PostgreSQL (по умолчанию localhost)
.PARAMETER Port
    Порт PostgreSQL (по умолчанию 5432)
.PARAMETER SuperUser
    Суперпользователь (по умолчанию postgres)
.PARAMETER SuperPassword
    Пароль суперпользователя
.PARAMETER DatabaseName
    Имя базы данных (по умолчанию vectors)
.PARAMETER AppUser
    Имя приложения пользователя (по умолчанию ragapp)
.PARAMETER AppPassword
    Пароль приложения пользователя
.EXAMPLE
    .\setup-postgresql.ps1 -SuperPassword "yourpass" -AppPassword "apppass"
#>

param(
    [Parameter(Mandatory=$false)]
    [string]$Host = "localhost",
    
    [Parameter(Mandatory=$false)]
    [int]$Port = 5432,
    
    [Parameter(Mandatory=$false)]
    [string]$SuperUser = "postgres",
    
    [Parameter(Mandatory=$false)]
    [string]$SuperPassword = "",
    
    [Parameter(Mandatory=$false)]
    [string]$DatabaseName = "vectors",
    
    [Parameter(Mandatory=$false)]
    [string]$AppUser = "ragapp",
    
    [Parameter(Mandatory=$false)]
    [string]$AppPassword = ""
)

$ErrorActionPreference = "Stop"

Write-Host "=== Настройка PostgreSQL для RAG MCP Server ===" -ForegroundColor Cyan
Write-Host "Хост: $Host" -ForegroundColor Yellow
Write-Host "Порт: $Port" -ForegroundColor Yellow
Write-Host "База данных: $DatabaseName" -ForegroundColor Yellow
Write-Host ""

# Генерация пароля, если не указан
if ([string]::IsNullOrWhiteSpace($AppPassword)) {
    $AppPassword = -join ((48..57) + (65..90) + (97..122) | Get-Random -Count 16 | ForEach-Object {[char]$_})
    Write-Host "Сгенерирован пароль для приложения: $AppPassword" -ForegroundColor Yellow
    Write-Host "  Сохраните его в Безопасном месте!" -ForegroundColor Yellow
}

# Проверка доступности PostgreSQL
Write-Host "Проверка подключения к PostgreSQL..." -ForegroundColor Yellow

$env:PGPASSWORD = $SuperPassword
$psqlAvailable = Get-Command psql -ErrorAction SilentlyContinue

if (-not $psqlAvailable) {
    Write-Host "✗ psql не найден в PATH" -ForegroundColor Red
    Write-Host "  Установите клиент PostgreSQL или добавьте в PATH" -ForegroundColor Yellow
    exit 1
}

# Проверка подключения
try {
    $result = & psql -h $Host -p $Port -U $SuperUser -d postgres -c "SELECT version();" 2>&1
    if ($LASTEXITCODE -eq 0) {
        Write-Host "✓ PostgreSQL доступен" -ForegroundColor Green
    } else {
        throw $result
    }
} catch {
    Write-Host "✗ Не удалось подключиться к PostgreSQL" -ForegroundColor Red
    Write-Host "  $_" -ForegroundColor Red
    exit 1
}

# Создание базы данных
Write-Host ""
Write-Host "Настройка базы данных '$DatabaseName'..." -ForegroundColor Yellow

$dbExists = & psql -h $Host -p $Port -U $SuperUser -d postgres -t -c "SELECT 1 FROM pg_database WHERE datname = '$DatabaseName';" 2>&1

if ($dbExists.ToString().Trim() -ne "1") {
    & psql -h $Host -p $Port -U $SuperUser -d postgres -c "CREATE DATABASE $DatabaseName;" | Out-Null
    Write-Host "✓ База данных создана: $DatabaseName" -ForegroundColor Green
} else {
    Write-Host "✓ База данных уже существует: $DatabaseName" -ForegroundColor Green
}

# Включение расширения pgvector
Write-Host ""
Write-Host "Включение расширения pgvector..." -ForegroundColor Yellow

try {
    & psql -h $Host -p $Port -U $SuperUser -d $DatabaseName -c "CREATE EXTENSION IF NOT EXISTS vector;" | Out-Null
    
    if ($LASTEXITCODE -eq 0) {
        Write-Host "✓ Расширение pgvector включено" -ForegroundColor Green
    } else {
        throw "Не удалось включить расширение"
    }
} catch {
    Write-Host "✗ Ошибка включения pgvector" -ForegroundColor Red
    Write-Host "  Убедитесь, что pgvector установлен в PostgreSQL" -ForegroundColor Yellow
    Write-Host "  Инструкции: https://github.com/pgvector/pgvector#installation" -ForegroundColor Yellow
    exit 1
}

# Создание пользователя приложения
Write-Host ""
Write-Host "Настройка пользователя приложения '$AppUser'..." -ForegroundColor Yellow

$userExists = & psql -h $Host -p $Port -U $SuperUser -d postgres -t -c "SELECT 1 FROM pg_roles WHERE rolname = '$AppUser';" 2>&1

if ($userExists.ToString().Trim() -ne "1") {
    & psql -h $Host -p $Port -U $SuperUser -d postgres -c "CREATE USER $AppUser WITH PASSWORD '$AppPassword';" | Out-Null
    Write-Host "✓ Пользователь создан: $AppUser" -ForegroundColor Green
} else {
    Write-Host "✓ Пользователь уже существует: $AppUser" -ForegroundColor Green
    & psql -h $Host -p $Port -U $SuperUser -d postgres -c "ALTER USER $AppUser WITH PASSWORD '$AppPassword';" | Out-Null
    Write-Host "✓ Пароль обновлён" -ForegroundColor Green
}

# Настройка прав доступа
Write-Host ""
Write-Host "Настройка прав доступа..." -ForegroundColor Yellow

$grantCommands = @(
    "GRANT ALL PRIVILEGES ON DATABASE $DatabaseName TO $AppUser;",
    "GRANT CREATE ON SCHEMA public TO $AppUser;",
    "ALTER DATABASE $DatabaseName OWNER TO $AppUser;"
)

foreach ($command in $grantCommands) {
    & psql -h $Host -p $Port -U $SuperUser -d postgres -c $command | Out-Null
}

Write-Host "✓ Права доступа настроены" -ForegroundColor Green

# Создание конфигурационного файла
Write-Host ""
Write-Host "Создание конфигурационного файла..." -ForegroundColor Yellow

$config = @"
# Конфигурация PostgreSQL для RAG MCP Server
# Создано: $(Get-Date -Format "yyyy-MM-dd HH:mm:ss")

PGHOST=$Host
PGPORT=$Port
PGUSER=$AppUser
PGPASSWORD=$AppPassword
RAG_PG_DATABASE=$DatabaseName

# Полная строка подключения
RAG_PG_CONNECTION=Host=$Host;Port=$Port;Database=$DatabaseName;Username=$AppUser;Password=$AppPassword
"@

$configPath = ".\postgresql-config.env"
$config | Out-File -FilePath $configPath -Encoding utf8
Write-Host "✓ Конфигурация сохранена: $configPath" -ForegroundColor Green

# Тестовое подключение
Write-Host ""
Write-Host "Тестовое подключение..." -ForegroundColor Yellow

try {
    $testResult = & psql "host=$Host port=$Port dbname=$DatabaseName user=$AppUser password=$AppPassword" -c "SELECT 1;" 2>&1
    
    if ($LASTEXITCODE -eq 0) {
        Write-Host "✓ Подключение работает" -ForegroundColor Green
    } else {
        throw $testResult
    }
} catch {
    Write-Host "⚠ Не удалось проверить подключение автоматически" -ForegroundColor Yellow
}

# Проверкаpgvector
Write-Host ""
Write-Host "Проверка pgvector..." -ForegroundColor Yellow

$vectorVersion = & psql "host=$Host port=$Port dbname=$DatabaseName user=$AppUser password=$AppPassword" -t -c "SELECT extversion FROM pg_extension WHERE extname = 'vector';" 2>&1

if ($LASTEXITCODE -eq 0 -and $vectorVersion.ToString().Trim()) {
    Write-Host "✓ pgvector установлен, версия: $($vectorVersion.ToString().Trim())" -ForegroundColor Green
} else {
    Write-Host "⚠ pgvector не найден" -ForegroundColor Yellow
}

# Итоговая сводка
Write-Host ""
Write-Host "=== Настройка завершена ===" -ForegroundColor Green
Write-Host ""
Write-Host "Параметры подключения:" -ForegroundColor Yellow
Write-Host "  Хост: $Host" -ForegroundColor Cyan
Write-Host "  Порт: $Port" -ForegroundColor Cyan
Write-Host "  База данных: $DatabaseName" -ForegroundColor Cyan
Write-Host "  Пользователь: $AppUser" -ForegroundColor Cyan
Write-Host "  Пароль: $AppPassword" -ForegroundColor Cyan
Write-Host ""
Write-Host "Строка подключения:" -ForegroundColor Yellow
Write-Host "  Host=$Host;Port=$Port;Database=$DatabaseName;Username=$AppUser;Password=$AppPassword" -ForegroundColor Cyan
Write-Host ""
Write-Host "Конфигурация сохранена в: $configPath" -ForegroundColor Green
Write-Host ""
Write-Host "Для применения конфигурации:" -ForegroundColor Yellow
Write-Host "  Windows: .\scripts\setup-environment.ps1" -ForegroundColor Cyan
Write-Host "  Linux/macOS: source $configPath" -ForegroundColor Cyan
