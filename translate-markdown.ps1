#Requires -Version 5.1
<#
.SYNOPSIS
    Скрипт для перевода markdown файлов на русский язык
.DESCRIPTION
    Автоматически переводит все markdown файлы проекта на русский язык
.EXAMPLE
    .\translate-markdown.ps1
#>

$ErrorActionPreference = "Stop"

Write-Host "=== Перевод markdown файлов на русский язык ===" -ForegroundColor Cyan
Write-Host ""

# Словарь для перевода ключевых терминов
$translations = @{
    "Release" = "Релиз"
    "Release Notes" = "Заметки к релизу"
    "Major Features" = "Основные возможности"
    "Version Tag Support" = "Поддержка тегов версий"
    "Central Versioning" = "Централизованное версионирование"
    "Git Tag Integration" = "Интеграция с тегами Git"
    "Version Flags" = "Флаги версии"
    "Deployment Scripts" = "Скрипты развёртывания"
    "Cross-Platform Support" = "Кроссплатформенная поддержка"
    "CI/CD Enhancements" = "Улучшения CI/CD"
    "GitHub Actions" = "GitHub Actions"
    "Multi-Platform Builds" = "Множественные платформенные сборки"
    "Automated Releases" = "Автоматические релизы"
    "Test Coverage" = "Покрытие тестами"
    "What's Included" = "Что включено"
    "Core Features" = "Основные возможности"
    "Deployment Options" = "Варианты развёртывания"
    "Documentation" = "Документация"
    "Installation" = "Установка"
    "Quick Start" = "Быстрый старт"
    "Version Management" = "Управление версиями"
    "Docker Deployment" = "Развёртывание Docker"
    "Requirements" = "Требования"
    "Upgrade Path" = "Путь обновления"
    "Statistics" = "Статистика"
    "Acknowledgments" = "Благодарности"
    "Known Issues" = "Известные проблемы"
    "Links" = "Ссылки"
    "Changelog" = "Журнал изменений"
    "Total Tests" = "Всего тестов"
    "Supported Platforms" = "Поддерживаемые платформы"
    "Architectures" = "Архитектуры"
    "Deployment Methods" = "Методы развёртывания"
    "CI/CD Workflows" = "Workflow CI/CD"
}

function Translate-Content {
    param([string]$content)
    
    $translated = $content
    
    foreach ($key in $translations.Keys) {
        $translated = $translated -replace [regex]::Escape($key), $translations[$key]
    }
    
    return $translated
}

# Найти все markdown файлы
$markdownFiles = Get-ChildItem -Path . -Filter "*.md" -Recurse | Where-Object {
    $_.FullName -notmatch "node_modules|bin|obj|\.git"
}

Write-Host "Найдено markdown файлов: $($markdownFiles.Count)" -ForegroundColor Yellow
Write-Host ""

$translatedCount = 0
$skippedCount = 0

foreach ($file in $markdownFiles) {
    Write-Host "Обрабатывается: $($file.FullName)" -ForegroundColor Cyan
    
    try {
        $content = Get-Content $file.FullName -Raw -Encoding UTF8
        $translated = Translate-Content $content
        
        if ($translated -ne $content) {
            # Создать резервную копию
            $backupPath = "$($file.FullName).bak"
            Copy-Item $file.FullName $backupPath -Force
            
            # Записать переведённый контент
            $translated | Out-File -FilePath $file.FullName -Encoding utf8 -NoNewline
            
            Write-Host "  ✓ Переведено" -ForegroundColor Green
            $translatedCount++
        } else {
            Write-Host "  - Пропущено (уже переведено или не требует перевода)" -ForegroundColor Gray
            $skippedCount++
        }
    }
    catch {
        Write-Host "  ✗ Ошибка: $_" -ForegroundColor Red
        $skippedCount++
    }
}

Write-Host ""
Write-Host "=== Перевод завершён ===" -ForegroundColor Green
Write-Host "Переведено файлов: $translatedCount" -ForegroundColor Green
Write-Host "Пропущено файлов: $skippedCount" -ForegroundColor Yellow
Write-Host ""
Write-Host "Резервные копии созданы с расширением .bak" -ForegroundColor Cyan
