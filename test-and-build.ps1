#Requires -Version 5.1
<#
.SYNOPSIS
    Скрипт локального тестирования и сборки релиза для Windows
.DESCRIPTION
    Запускает тесты и собирает релиз для всех поддерживаемых платформ
.PARAMETER Version
    Версия релиза (по умолчанию 0.1.2)
.PARAMETER Action
    Действие: Test, Build, All
.EXAMPLE
    .\test-and-build.ps1 -Version 0.1.2 -Action All
#>

param(
    [Parameter(Mandatory=$false)]
    [string]$Version = "0.1.2",
    
    [Parameter(Mandatory=$false)]
    [ValidateSet("Test", "Build", "All")]
    [string]$Action = "All"
)

$ErrorActionPreference = "Stop"

Write-Host "==========================================" -ForegroundColor Cyan
Write-Host "Локальное тестирование и сборка RAG MCP Server" -ForegroundColor Cyan
Write-Host "Версия: $Version" -ForegroundColor Cyan
Write-Host "Действие: $Action" -ForegroundColor Cyan
Write-Host "==========================================" -ForegroundColor Cyan
Write-Host ""

# Все поддерживаемые платформы
$RIDs = @(
    @{ RID = "win-x64"; Platform = "Windows x64"; ArchiveType = "zip" },
    @{ RID = "win-arm64"; Platform = "Windows ARM64"; ArchiveType = "zip" },
    @{ RID = "linux-x64"; Platform = "Linux x64"; ArchiveType = "tar.gz" },
    @{ RID = "linux-arm64"; Platform = "Linux ARM64"; ArchiveType = "tar.gz" },
    @{ RID = "osx-x64"; Platform = "macOS x64"; ArchiveType = "tar.gz" },
    @{ RID = "osx-arm64"; Platform = "macOS ARM64"; ArchiveType = "tar.gz" }
)

function Run-Tests {
    Write-Host "=== Запуск тестов ===" -ForegroundColor Yellow
    
    # Восстановление зависимостей
    Write-Host "Восстановление зависимостей..." -ForegroundColor Gray
    dotnet restore RagServer.slnx --property WarningLevel=0 --property NoWarn=NU1903
    
    if ($LASTEXITCODE -ne 0) {
        throw "Ошибка восстановления зависимостей"
    }
    
    # Сборка
    Write-Host "Сборка проекта..." -ForegroundColor Gray
    dotnet build RagServer.slnx --configuration Release --no-restore --property WarningLevel=0 --property NoWarn=NU1903
    
    if ($LASTEXITCODE -ne 0) {
        throw "Ошибка сборки"
    }
    
    # Тестирование
    Write-Host "Запуск тестов..." -ForegroundColor Gray
    dotnet test RagServer.slnx `
        --configuration Release `
        --no-build `
        --filter "FullyQualifiedName!~Docker" `
        --property WarningLevel=0 `
        --property NoWarn=NU1903
    
    if ($LASTEXITCODE -ne 0) {
        throw "Ошибка тестирования"
    }
    
    Write-Host "✓ Тестирование завершено успешно" -ForegroundColor Green
}

function Build-Release {
    Write-Host "=== Сборка релиза ===" -ForegroundColor Yellow
    
    $outputDir = ".\releases\v$Version"
    
    # Очистка предыдущих сборок
    if (Test-Path $outputDir) {
        Remove-Item -Path $outputDir -Recurse -Force
    }
    New-Item -ItemType Directory -Path $outputDir -Force | Out-Null
    
    foreach ($config in $RIDs) {
        Write-Host "Сборка для $($config.Platform) ($($config.RID))..." -ForegroundColor Yellow
        
        # Сборка MCP Server
        Write-Host "  - MCP Server..." -ForegroundColor Gray
        dotnet publish MCPserver.csproj `
            -c Release `
            -r $config.RID `
            --self-contained `
            -p:Version=$Version `
            -o "$outputDir\mcp-server-$($config.RID)" `
            /p:PublishSingleFile=false `
            /p:DebugType=embedded
        
        if ($LASTEXITCODE -ne 0) {
            throw "Ошибка сборки MCP Server для $($config.RID)"
        }
        
        # Сборка CLI
        Write-Host "  - CLI..." -ForegroundColor Gray
        dotnet publish Cli/RagServer.Cli.csproj `
            -c Release `
            -r $config.RID `
            --self-contained `
            -p:Version=$Version `
            -o "$outputDir\cli-$($config.RID)" `
            /p:PublishSingleFile=false `
            /p:DebugType=embedded
        
        if ($LASTEXITCODE -ne 0) {
            throw "Ошибка сборки CLI для $($config.RID)"
        }
    }
    
    # Упаковка клиентской библиотеки
    Write-Host "Упаковка клиентской библиотеки..." -ForegroundColor Yellow
    dotnet pack Client/RagServer.Client.csproj `
        -c Release `
        -p:Version=$Version `
        -o "$outputDir\packages"
    
    if ($LASTEXITCODE -ne 0) {
        throw "Ошибка упаковки клиентской библиотеки"
    }
    
    # Создание архивов
    Write-Host "Создание архивов..." -ForegroundColor Yellow
    
    Push-Location $outputDir
    
    foreach ($config in $RIDs) {
        if ($config.ArchiveType -eq "zip") {
            Compress-Archive -Path "mcp-server-$($config.RID)\*" -DestinationPath "rag-mcp-server-$($config.RID).zip" -Force
            Compress-Archive -Path "cli-$($config.RID)\*" -DestinationPath "rag-mcp-cli-$($config.RID).zip" -Force
            
            Write-Host "  ✓ rag-mcp-server-$($config.RID).zip" -ForegroundColor Green
            Write-Host "  ✓ rag-mcp-cli-$($config.RID).zip" -ForegroundColor Green
        } else {
            tar -czf "rag-mcp-server-$($config.RID).tar.gz" "mcp-server-$($config.RID)"
            tar -czf "rag-mcp-cli-$($config.RID).tar.gz" "cli-$($config.RID)"
            
            Write-Host "  ✓ rag-mcp-server-$($config.RID).tar.gz" -ForegroundColor Green
            Write-Host "  ✓ rag-mcp-cli-$($config.RID).tar.gz" -ForegroundColor Green
        }
    }
    
    Compress-Archive -Path "packages\*" -DestinationPath "rag-mcp-packages.zip" -Force
    Write-Host "  ✓ rag-mcp-packages.zip" -ForegroundColor Green
    
    # Очистка распакованных директорий
    Remove-Item -Path "mcp-server-*" -Recurse -Force
    Remove-Item -Path "cli-*" -Recurse -Force
    Remove-Item -Path "packages" -Recurse -Force
    
    Pop-Location
    
    # Генерация контрольных сумм
    Write-Host "Генерация контрольных сумм SHA256..." -ForegroundColor Yellow
    Push-Location $outputDir
    $checksums = Get-ChildItem -File | Where-Object { $_.Name -ne "SHA256SUMS.txt" } | Get-FileHash -Algorithm SHA256 | 
        ForEach-Object { "$($_.Hash) $(Split-Path $_.Path -Leaf)" }
    $checksums | Out-File -FilePath "SHA256SUMS.txt" -Encoding utf8
    Pop-Location
    
    Write-Host "✓ Релиз собран: $outputDir" -ForegroundColor Green
}

# Выполнение действий
try {
    switch ($Action) {
        "Test" {
            Run-Tests
        }
        "Build" {
            Build-Release
        }
        "All" {
            Run-Tests
            Write-Host ""
            Build-Release
        }
    }
    
    Write-Host ""
    Write-Host "==========================================" -ForegroundColor Green
    Write-Host "Готово!" -ForegroundColor Green
    Write-Host "==========================================" -ForegroundColor Green
    
} catch {
    Write-Host ""
    Write-Host "ОШИБКА: $_" -ForegroundColor Red
    exit 1
}
