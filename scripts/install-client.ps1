#Requires -Version 5.1
<#
.SYNOPSIS
    Скрипт установки и настройки RAG MCP Client
.DESCRIPTION
    Устанавливает CLI клиент и настраивает подключение к серверу
.PARAMETER ServerUrl
    URL сервера (по умолчанию http://localhost:5000)
.PARAMETER InstallPath
    Путь установки (по умолчанию $env:LOCALAPPDATA\RagServer)
.EXAMPLE
    .\install-client.ps1 -ServerUrl http://localhost:5000
#>

[CmdletBinding()]
param(
    [Parameter(Mandatory=$false)]
    [string]$ServerUrl = "http://localhost:5000",
    
    [Parameter(Mandatory=$false)]
    [string]$InstallPath = "$env:LOCALAPPDATA\RagServer"
)

$ErrorActionPreference = "Stop"

Write-Host "=== Установка RAG MCP Client ===" -ForegroundColor Cyan
Write-Host "URL сервера: $ServerUrl" -ForegroundColor Yellow
Write-Host "Путь установки: $InstallPath" -ForegroundColor Yellow
Write-Host ""

# Создание директории установки
if (-not (Test-Path $InstallPath)) {
    New-Item -ItemType Directory -Path $InstallPath -Force | Out-Null
    Write-Host "✓ Создана директория установки: $InstallPath" -ForegroundColor Green
}

# Копирование CLI файла
$cliSource = "Cli\bin\Release\net10.0\win-x64\RagServer.Cli.exe"
$cliDestination = "$InstallPath\RagServer.Cli.exe"

if (Test-Path $cliSource) {
    Copy-Item $cliSource $cliDestination -Force
    Write-Host "✓ CLI скопирован: $cliDestination" -ForegroundColor Green
} else {
    Write-Host "✗ CLI файл не найден: $cliSource" -ForegroundColor Red
    Write-Host "  Соберите проект: dotnet build Cli/RagServer.Cli.csproj" -ForegroundColor Yellow
    exit 1
}

# Создание конфигурационного файла
$config = @{
    ServerUrl = $ServerUrl
    Timeout = 100
    MaxRetryAttempts = 3
    RetryDelay = 1
} | ConvertTo-Json -Depth 10

$configPath = "$InstallPath\client-config.json"
$config | Out-File -FilePath $configPath -Encoding utf8
Write-Host "✓ Конфигурация создана: $configPath" -ForegroundColor Green

# Добавление в PATH (опционально)
$currentPath = [Environment]::GetEnvironmentVariable("PATH", "User")
if ($currentPath -notlike "*$InstallPath*") {
    $newPath = "$currentPath;$InstallPath"
    [Environment]::SetEnvironmentVariable("PATH", $newPath, "User")
    Write-Host "✓ Добавлено в PATH: $InstallPath" -ForegroundColor Green
    Write-Host "  Перезапустите командную строку для применения изменений" -ForegroundColor Yellow
}

# Создание ярлыка меню Пуск (опционально)
$shortcutPath = "$env:APPDATA\Microsoft\Windows\Start Menu\Programs\RAG MCP Client.lnk"
if (Test-Path $cliDestination) {
    $WshShell = New-Object -ComObject WScript.Shell
    $Shortcut = $WshShell.CreateShortcut($shortcutPath)
    $Shortcut.TargetPath = $cliDestination
    $Shortcut.WorkingDirectory = $InstallPath
    $Shortcut.Description = "RAG MCP Client - CLI для поиска и индексации"
    $Shortcut.Save()
    Write-Host "✓ Создан ярлык в меню Пуск" -ForegroundColor Green
}

# Тестовый запуск
Write-Host ""
Write-Host "Проверка установки..." -ForegroundColor Yellow
try {
    $testResult = & $cliDestination --help 2>&1
    if ($LASTEXITCODE -eq 0) {
        Write-Host "✓ CLI установлен корректно" -ForegroundColor Green
    }
} catch {
    Write-Host "⚠ Не удалось проверить CLI автоматически" -ForegroundColor Yellow
}

Write-Host ""
Write-Host "=== Установка завершена ===" -ForegroundColor Green
Write-Host ""
Write-Host "Использование:" -ForegroundColor Yellow
Write-Host "  RagServer.Cli search `"поисковый запрос`"" -ForegroundColor Cyan
Write-Host "  RagServer.Cli index /path/to/document.md" -ForegroundColor Cyan
Write-Host "  RagServer.Cli list" -ForegroundColor Cyan
Write-Host "  RagServer.Cli health" -ForegroundColor Cyan
