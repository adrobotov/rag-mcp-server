#Requires -Version 5.1
<#
.SYNOPSIS
    Скрипт локальной установки NuGet пакета
.DESCRIPTION
    Устанавливает NuGet пакет из локальной директории в локальный NuGet source
.PARAMETER PackagePath
    Путь к директории с NuGet пакетом
.PARAMETER SourcePath
    Путь к локальному NuGet source (по умолчанию .\packages)
.EXAMPLE
    .\install-nuget-package-locally.ps1 -PackagePath .\releases\v0.1.3\packages
#>

param(
    [Parameter(Mandatory=$true)]
    [string]$PackagePath,
    
    [Parameter(Mandatory=$false)]
    [string]$SourcePath = ".\packages"
)

$ErrorActionPreference = "Stop"

Write-Host "=== Локальная установка NuGet пакета ===" -ForegroundColor Cyan
Write-Host "Пакет: $PackagePath" -ForegroundColor Yellow
Write-Host "Source: $SourcePath" -ForegroundColor Yellow
Write-Host ""

# Проверка существования директории с пакетами
if (-not (Test-Path $PackagePath)) {
    Write-Host "✗ Директория с пакетами не найдена: $PackagePath" -ForegroundColor Red
    exit 1
}

# Создание локального source
if (-not (Test-Path $SourcePath)) {
    New-Item -ItemType Directory -Path $SourcePath -Force | Out-Null
    Write-Host "✓ Создан локальный NuGet source: $SourcePath" -ForegroundColor Green
}

# Копирование пакетов
$packages = Get-ChildItem $PackagePath -Filter "*.nupkg"
$snupkgs = Get-ChildItem $PackagePath -Filter "*.snupkg"

if ($packages.Count -eq 0) {
    Write-Host "✗ NuGet пакеты не найдены" -ForegroundColor Red
    exit 1
}

Write-Host "Копирование пакетов..." -ForegroundColor Yellow

foreach ($package in $packages) {
    Copy-Item $package.FullName $SourcePath -Force
    Write-Host "  ✓ $($package.Name)" -ForegroundColor Green
}

foreach ($snupkg in $snupkgs) {
    Copy-Item $snupkg.FullName $SourcePath -Force
    Write-Host "  ✓ $($snupkg.Name)" -ForegroundColor Green
}

# Регистрация локального source
Write-Host ""
Write-Host "Регистрация локального NuGet source..." -ForegroundColor Yellow

$existingSources = & dotnet nuget list source 2>&1
$sourceName = "LocalPackages"

if ($existingSources -notlike "*$sourceName*") {
    & dotnet nuget add source (Resolve-Path $SourcePath).Path --name $sourceName | Out-Null
    
    if ($LASTEXITCODE -eq 0) {
        Write-Host "✓ Локальный source добавлен: $sourceName" -ForegroundColor Green
    } else {
        Write-Host "⚠ Не удалось добавить source (возможно, уже существует)" -ForegroundColor Yellow
    }
} else {
    Write-Host "✓ Source уже зарегистрирован: $sourceName" -ForegroundColor Green
}

# Очистка кэша NuGet
Write-Host ""
Write-Host "Очистка кэша NuGet..." -ForegroundColor Yellow

& dotnet nuget locals all --clear | Out-Null

if ($LASTEXITCODE -eq 0) {
    Write-Host "✓ Кэш NuGet очищен" -ForegroundColor Green
} else {
    Write-Host "⚠ Не удалось очистить кэш" -ForegroundColor Yellow
}

Write-Host ""
Write-Host "=== Установка завершена ===" -ForegroundColor Green
Write-Host ""
Write-Host "Использование:" -ForegroundColor Yellow
Write-Host "  dotnet add package RagServer.Client --source $sourceName" -ForegroundColor Cyan
Write-Host ""
Write-Host "Или в .csproj:" -ForegroundColor Yellow
Write-Host "  <PackageReference Include=`"RagServer.Client`" Version=`"0.1.3`" />" -ForegroundColor Cyan
