#Requires -Version 5.1
<#
.SYNOPSIS
    Скрипт удаления RAG MCP Client
.DESCRIPTION
    Удаляет CLI клиент иassociated файлы
.EXAMPLE
    .\uninstall-client.ps1
#>

$ErrorActionPreference = "Stop"

Write-Host "=== Удаление RAG MCP Client ===" -ForegroundColor Cyan
Write-Host ""

$InstallPath = "$env:LOCALAPPDATA\RagServer"

# Подтверждение удаления
$confirm = Read-Host "Удалить RAG MCP Client из $InstallPath? (y/N)"
if ($confirm -ne "y" -and $confirm -ne "Y") {
    Write-Host "Удаление отменено" -ForegroundColor Yellow
    exit 0
}

# Удаление директории установки
if (Test-Path $InstallPath) {
    Remove-Item -Path $InstallPath -Recurse -Force
    Write-Host "✓ Удалена директория: $InstallPath" -ForegroundColor Green
}

# Удаление из PATH
$currentPath = [Environment]::GetEnvironmentVariable("PATH", "User")
if ($currentPath -like "*$InstallPath*") {
    $newPath = $currentPath -replace [regex]::Escape(";$InstallPath"), ""
    [Environment]::SetEnvironmentVariable("PATH", $newPath, "User")
    Write-Host "✓ Удалено из PATH" -ForegroundColor Green
}

# Удаление ярлыка меню Пуск
$shortcutPath = "$env:APPDATA\Microsoft\Windows\Start Menu\Programs\RAG MCP Client.lnk"
if (Test-Path $shortcutPath) {
    Remove-Item $shortcutPath -Force
    Write-Host "✓ Удалён ярлык из меню Пуск" -ForegroundColor Green
}

Write-Host ""
Write-Host "=== Удаление завершено ===" -ForegroundColor Green
