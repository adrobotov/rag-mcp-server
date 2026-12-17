#Requires -Version 5.1
<#
.SYNOPSIS
    Скрипт публикации NuGet пакета на nuget.org
.DESCRIPTION
    Публикует RagServer.Client NuGet пакет на nuget.org
.PARAMETER ApiKey
    API ключ для nuget.org
.PARAMETER Source
    Источник для публикации (по умолчанию nuget.org)
.PARAMETER PackagePath
    Путь к NuGet пакету
.EXAMPLE
    .\publish-nuget.ps1 -ApiKey "your-api-key"
#>

param(
    [Parameter(Mandatory=$true)]
    [string]$ApiKey,
    
    [Parameter(Mandatory=$false)]
    [string]$Source = "https://api.nuget.org/v3/index.json",
    
    [Parameter(Mandatory=$false)]
    [string]$PackagePath = ".\releases"
)

$ErrorActionPreference = "Stop"

Write-Host "=== Публикация NuGet пакета ===" -ForegroundColor Cyan
Write-Host ""

# Поиск всех NuGet пакетов
$versionDirs = Get-ChildItem $PackagePath -Directory | Where-Object { $_.Name -like "v*" }

if ($versionDirs.Count -eq 0) {
    Write-Host "✗ Не найдены директории с версиями" -ForegroundColor Red
    exit 1
}

Write-Host "Найдены версии: $($versionDirs.Name -join ', ')" -ForegroundColor Yellow
Write-Host ""

foreach ($versionDir in $versionDirs) {
    $version = $versionDir.Name.TrimStart('v')
    Write-Host "Обработка версии $version..." -ForegroundColor Cyan
    
    # Поиск NuGet пакета
    $packagesDir = Join-Path $versionDir.FullName "packages"
    if (-not (Test-Path $packagesDir)) {
        Write-Host "  ⚠ Директория packages не найдена, пропускаю" -ForegroundColor Yellow
        continue
    }
    
    $nupkgFiles = Get-ChildItem $packagesDir -Filter "*.nupkg" | Where-Object { $_.Name -notlike "*.snupkg" }
    
    if ($nupkgFiles.Count -eq 0) {
        Write-Host "  ⚠ NuGet пакеты не найдены, пропускаю" -ForegroundColor Yellow
        continue
    }
    
    foreach ($nupkg in $nupkgFiles) {
        Write-Host "  Публикация: $($nupkg.Name)" -ForegroundColor Yellow
        
        try {
            # Публикация пакета
            $result = & dotnet nuget push $nupkg.FullName `
                --api-key $ApiKey `
                --source $Source `
                --skip-duplicate 2>&1
            
            if ($LASTEXITCODE -eq 0) {
                Write-Host "  ✓ Успешно опубликовано: $($nupkg.Name)" -ForegroundColor Green
            } else {
                Write-Host "  ✗ Ошибка публикации: $result" -ForegroundColor Red
            }
        }
        catch {
            Write-Host "  ✗ Ошибка: $_" -ForegroundColor Red
        }
    }
    
    # Публикация symbol пакета
    $snupkgFiles = Get-ChildItem $packagesDir -Filter "*.snupkg"
    
    foreach ($snupkg in $snupkgFiles) {
        Write-Host "  Публикация symbols: $($snupkg.Name)" -ForegroundColor Yellow
        
        try {
            $result = & dotnet nuget push $snupkg.FullName `
                --api-key $ApiKey `
                --source $Source `
                --skip-duplicate 2>&1
            
            if ($LASTEXITCODE -eq 0) {
                Write-Host "  ✓ Успешно опубликовано: $($snupkg.Name)" -ForegroundColor Green
            } else {
                Write-Host "  ✗ Ошибка публикации: $result" -ForegroundColor Red
            }
        }
        catch {
            Write-Host "  ✗ Ошибка: $_" -ForegroundColor Red
        }
    }
}

Write-Host ""
Write-Host "=== Публикация завершена ===" -ForegroundColor Green
