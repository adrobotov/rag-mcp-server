#Requires -Version 5.1
<#
.SYNOPSIS
    Скрипт установки NuGet пакета RagServer.Client
.DESCRIPTION
    Устанавливает NuGet пакет в указанный проект
.PARAMETER ProjectPath
    Путь к проекту (.csproj или .sln)
.PARAMETER Version
    Версия пакета (по умолчанию последняя)
.PARAMETER Source
    Источник пакетов (по умолчанию nuget.org)
.EXAMPLE
    .\install-nuget-package.ps1 -ProjectPath .\MyApp\MyApp.csproj
#>

param(
    [Parameter(Mandatory=$true)]
    [string]$ProjectPath,
    
    [Parameter(Mandatory=$false)]
    [string]$Version = "latest",
    
    [Parameter(Mandatory=$false)]
    [string]$Source = "https://api.nuget.org/v3/index.json"
)

$ErrorActionPreference = "Stop"

Write-Host "=== Установка NuGet пакета RagServer.Client ===" -ForegroundColor Cyan
Write-Host "Проект: $ProjectPath" -ForegroundColor Yellow
Write-Host "Версия: $Version" -ForegroundColor Yellow
Write-Host ""

# Проверка существования проекта
if (-not (Test-Path $ProjectPath)) {
    Write-Host "✗ Проект не найден: $ProjectPath" -ForegroundColor Red
    exit 1
}

# Определение типа проекта
if ($ProjectPath -like "*.sln") {
    Write-Host "Обнаружен solution файл, добавление пакета ко всем проектам..." -ForegroundColor Yellow
    
    # Получение всех проектов в solution
    $projects = & dotnet sln $ProjectPath list 2>&1 | Select-Object -Skip 1
    
    foreach ($project in $projects) {
        if ($project -and $project.Trim()) {
            Write-Host "  Добавление пакета в: $project" -ForegroundColor Gray
            
            $packageSpec = if ($Version -eq "latest") {
                "RagServer.Client"
            } else {
                "RagServer.Client --version $Version"
            }
            
            & dotnet add $project package $packageSpec.Split(' ') | Out-Null
            
            if ($LASTEXITCODE -eq 0) {
                Write-Host "  ✓ Успешно добавлено" -ForegroundColor Green
            } else {
                Write-Host "  ✗ Ошибка добавления" -ForegroundColor Red
            }
        }
    }
} else {
    Write-Host "Добавление пакета в проект..." -ForegroundColor Yellow
    
    $packageSpec = if ($Version -eq "latest") {
        "RagServer.Client"
    } else {
        "RagServer.Client --version $Version"
    }
    
    & dotnet add $ProjectPath package $packageSpec.Split(' ') | Out-Null
    
    if ($LASTEXITCODE -eq 0) {
        Write-Host "✓ Пакет успешно добавлен" -ForegroundColor Green
    } else {
        Write-Host "✗ Ошибка добавления пакета" -ForegroundColor Red
        exit 1
    }
}

# Восстановление пакетов
Write-Host ""
Write-Host "Восстановление пакетов..." -ForegroundColor Yellow

& dotnet restore $ProjectPath | Out-Null

if ($LASTEXITCODE -eq 0) {
    Write-Host "✓ Пакеты восстановлены" -ForegroundColor Green
} else {
    Write-Host "✗ Ошибка восстановления пакетов" -ForegroundColor Red
    exit 1
}

Write-Host ""
Write-Host "=== Установка завершена ===" -ForegroundColor Green
Write-Host ""
Write-Host "Использование в коде:" -ForegroundColor Yellow
Write-Host @"
using RagServer.Client;

var client = new RagClient("http://localhost:5000");
var results = await client.SearchAsync("query");
"@ -ForegroundColor Cyan
