#Requires -Version 5.1
<#
.SYNOPSIS
    Скрипт интерактивной настройки RAG MCP Server
.DESCRIPTION
    Создаёт файл конфигурации .env с настройками сервера
.EXAMPLE
    .\configure-server.ps1
#>

$ErrorActionPreference = "Stop"

Write-Host "=== Настройка RAG MCP Server ===" -ForegroundColor Cyan
Write-Host ""

# Функция для запроса значения с подсказкой
function Get-SettingValue {
    param(
        [string]$Prompt,
        [string]$Default,
        [switch]$IsSecret
    )
    
    Write-Host $Prompt -ForegroundColor Yellow
    Write-Host "  (по умолчанию: $Default)" -ForegroundColor Gray
    
    if ($IsSecret) {
        $secureString = Read-Host "  Введите значение" -AsSecureString
        $bstr = [System.Runtime.InteropServices.Marshal]::SecureStringToBSTR($secureString)
        $value = [System.Runtime.InteropServices.Marshal]::PtrToStringAuto($bstr)
        [System.Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr)
    } else {
        $value = Read-Host "  Введите значение"
    }
    
    if ([string]::IsNullOrWhiteSpace($value)) {
        return $Default
    }
    
    return $value
}

Write-Host "Настройка подключения к PostgreSQL:" -ForegroundColor Cyan
$pgHost = Get-SettingValue -Prompt "Хост PostgreSQL:" -Default "localhost"
$pgPort = Get-SettingValue -Prompt "Порт PostgreSQL:" -Default "5432"
$pgUser = Get-SettingValue -Prompt "Пользователь PostgreSQL:" -Default "postgres"
$pgPassword = Get-SettingValue -Prompt "Пароль PostgreSQL:" -Default "" -IsSecret
$pgDatabase = Get-SettingValue -Prompt "Имя базы данных:" -Default "vectors"

Write-Host ""
Write-Host "Настройка подключения к Ollama:" -ForegroundColor Cyan
$ollamaUrl = Get-SettingValue -Prompt "URL Ollama:" -Default "http://127.0.0.1:11434"
$embeddingModel = Get-SettingValue -Prompt "Модель эмбеддингов:" -Default "nomic-embed-text"

Write-Host ""
Write-Host "Настройка производительности:" -ForegroundColor Cyan
$maxPoolSize = Get-SettingValue -Prompt "Максимальный размер пула соединений:" -Default "100"
$chunkSize = Get-SettingValue -Prompt "Размер фрагмента (символов):" -Default "1000"
$chunkOverlap = Get-SettingValue -Prompt "Перекрытие фрагментов (символов):" -Default "150"

Write-Host ""
Write-Host "Настройка мультитенантности:" -ForegroundColor Cyan
$namespace = Get-SettingValue -Prompt "Namespace (по умолчанию):" -Default "default"

# Создание файла конфигурации
$config = @"
# Конфигурация RAG MCP Server
# Создано: $(Get-Date -Format "yyyy-MM-dd HH:mm:ss")

# PostgreSQL
PGHOST=$pgHost
PGPORT=$pgPort
PGUSER=$pgUser
PGPASSWORD=$pgPassword
RAG_PG_DATABASE=$pgDatabase

# Ollama
RAG_OLLAMA_URL=$ollamaUrl
RAG_EMBEDDING_MODEL=$embeddingModel

# Производительность
RAG_PG_MAX_POOL_SIZE=$maxPoolSize
RAG_CHUNK_SIZE=$chunkSize
RAG_CHUNK_OVERLAP=$chunkOverlap

# Мультитенантность
RAG_NAMESPACE=$namespace
"@

$configPath = ".env"
$config | Out-File -FilePath $configPath -Encoding utf8

Write-Host ""
Write-Host "✓ Конфигурация сохранена в $configPath" -ForegroundColor Green
Write-Host ""
Write-Host "Для применения конфигурации установите переменные окружения:" -ForegroundColor Yellow
Write-Host "  Windows: .\scripts\setup-environment.ps1" -ForegroundColor Cyan
Write-Host "  Linux/macOS: source .env" -ForegroundColor Cyan
