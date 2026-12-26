# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added
- Интеграционные тесты для Web API (WebApiIntegrationTests.cs) с использованием WebApplicationFactory
- Интеграционные тесты для мультиарендности (MultiTenantIntegrationTests.cs) с Testcontainers
- Измерение длительности запросов в MetricsService (Stopwatch в SearchService и IndexerService)
- GitHub Actions CI/CD workflows (.github/workflows/ci.yml, release.yml)
- Инкрементальная индексация в IndexerService (только изменённые чанки)
- Автоматическое определение смены модели эмбеддингов в RagDatabase
- Аналитика поисковых запросов (SearchAnalytics.cs)
- Стриминг результатов поиска (StreamSearchAsync в SearchService)
- Документация: BENCHMARK_RESULTS.md, EXPLAIN_PLAN_ANALYSIS.md, PERFORMANCE_OPTIMIZATION.md, PROMETHEUS_GRAFANA.md

### Changed
- Версия в Directory.Build.props выровнена с CHANGELOG (0.1.2 → 0.1.3)
- ROADMAP.md обновлён: P3 отмечен как завершённый, добавлены фазы P4-P7
- Tests/RagServer.Tests.csproj: добавлены ссылки на Web проект и Microsoft.AspNetCore.Mvc.Testing
- GUI: все надписи переведены на русский язык
- GUI: поле Limit увеличено (Width 80 → 120)
- GUI: заголовки и кнопки переведены на русский язык

## [0.1.3] - 2026-12-17

### Added
- Мультиплатформенная сборка: поддержка 6 платформ (Windows x64/ARM64, Linux x64/ARM64, macOS x64/ARM64)
- Скрипт `test-and-build.ps1` для Windows - тестирование и сборка релиза
- Скрипт `test-and-build.sh` для Linux/macOS - тестирование и сборка релиза
- Скрипт `translate-markdown.ps1` для автоматического перевода документации
- Автоматическое определение платформы в скриптах сборки
- Правильные архивы для каждой платформы (ZIP для Windows, tar.gz для Unix)
- Документация на русском языке

### Changed
- `build-release.ps1` - обновлён для поддержки всех 6 платформ
- `build-release.sh` - обновлён для поддержки всех 6 платформ
- Улучшена обработка ошибок и валидация в скриптах сборки

### Technical Details
- Все 146 тестов проходят успешно (145 пройдено, 1 пропущен)
- SHA256 контрольные суммы для всех артефактов
- Манифест релиза включён
- Client Library (NuGet package) для всех платформ

## [0.1.2] - 2026-12-17

### Fixed
- Исправлены ошибки CI/CD на Windows/macOS runners ("Container operations are only supported on Linux runners")
- Исправлены ошибки "exit code 127" на Ubuntu runners
- Улучшена обработка таймаутов при запуске сервисов (PostgreSQL, Ollama)
- Все 146 тестов проходят успешно (145 пройдено, 1 пропущен)

### Changed
- CI тестирование оптимизировано: выполняется только на Linux runners (ubuntu-latest)
- Workflow release.yml собран только для linux-x64 (другие платформы закомментированы)
- Упрощена стратегия тестирования для повышения надёжности

### Added
- Скрипт `build-release.sh` для локальной сборки релизов на Linux/macOS
- Скрипт `build-release.ps1` для локальной сборки релизов на Windows
- Скрипт `test-in-linux.sh` для тестирования в Linux контейнере
- Документация стратегии релизов (`RELEASE_STRATEGY.md`)
- Документация исправлений CI (`GITHUB_ACTIONS_FIX_SUMMARY.md`, `CI_FIXES_APPLIED.md`)

### Technical Details
- PostgreSQL pgvector контейнер для тестирования
- Все интеграционные тесты с реальным PostgreSQL проходят
- Контрольные суммы SHA256 для всех артефактов
- Манифест релиза включён

## [0.1.1] - 2026-12-17

### Fixed
- Проблемы с рендерингом кириллического текста в PDF
- Заменены emoji на текстовые эквиваленты для совместимости с PDF

### Changed
- Улучшена генерация PDF документации

## [0.1.0] - 2026-12-17

### Added
- Первый публичный релиз RAG MCP Server
- RAG (Retrieval-Augmented Generation) MCP server
- PostgreSQL + pgvector backend для векторного хранения
- Интеграция с Ollama для эмбеддингов
- Multi-tenant поддержка с schema-per-namespace
- Hybrid search (семантический + ключевые слова)
- Извлечение метаданных документов (JSONB)
- Фильтрация поиска по тегам, диапазону дат и префиксу пути
- Prometheus-style метрики (OpenTelemetry)
- CLI утилита для управления
- Клиентская библиотека (.NET)
- Docker контейнеризация
- CI/CD через GitHub Actions
- Скрипты развёртывания для Windows (PowerShell) и Linux/macOS (Bash)
- Полная документация (Architecture, API, Getting Started, Production)
- Тестирование: 118+ тестов

### Features
- Версионирование через git tags
- Central versioning через Directory.Build.props
- Кроссплатформенная поддержка (Windows, Linux, macOS)
- Архитектуры: x64, ARM64
- Методы развёртывания: Docker, Standalone, System Services

### Documentation
- README.md с примерами
- Архитектура системы
- API Reference
- Guides по развёртыванию
- Load testing документация
- Troubleshooting guides
- FAQ и Glossary

---

[Unreleased]: https://github.com/adrobotov/rag-mcp-server/compare/v0.1.3...HEAD
[0.1.3]: https://github.com/adrobotov/rag-mcp-server/compare/v0.1.2...v0.1.3
[0.1.2]: https://github.com/adrobotov/rag-mcp-server/compare/v0.1.1...v0.1.2
[0.1.1]: https://github.com/adrobotov/rag-mcp-server/compare/v0.1.0...v0.1.1
[0.1.0]: https://github.com/adrobotov/rag-mcp-server/releases/tag/v0.1.0
