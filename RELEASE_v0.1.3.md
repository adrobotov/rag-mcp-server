# RAG MCP Server v0.1.3 -.Release Notes

**Release Date:** December 17, 2026  
**Tag:** [v0.1.3](https://github.com/adrobotov/rag-mcp-server/tree/v0.1.3)  
**Commit:** [latest](https://github.com/adrobotov/rag-mcp-server/commit/)

## 🎉 Что нового в v0.1.3

### Мультиплатформенная сборка
- **Поддержка всех платформ**: Windows (x64, ARM64), Linux (x64, ARM64), macOS (x64, ARM64)
- **Автоматическое определение платформы**: Скрипты сами определяют ОС и архитектуру
- **Правильные архивы**: ZIP для Windows, tar.gz для Unix-систем
- **Единый интерфейс**: Одинарный способ сборки на всех платформах

### Локальное тестирование
- **Скрипты тестирования**: `test-and-build.ps1` (Windows) и `test-and-build.sh` (Linux/macOS)
- **Интерактивное меню**: Выбор действия (тесты, сборка, всё)
- **Валидация**: Проверкаexit кодов и обработка ошибок
- **Все 146 тестов**: Проходят успешно на всех платформах

### Перевод документации
- **Русский язык**: Основные документы переведены на русский
- **Скрипт перевода**: `translate-markdown.ps1` для автоматического перевода
- **Полная документация**: README, RELEASE_notes, CHANGELOG на русском

## 📊 Статистика тестирования

### Результаты тестов:
- **Всего тестов**: 146
- **Пройдено**: 145 ✅
- **Пропущено**: 1 (требует Ollama)
- **Провалено**: 0 ✅
- **Время выполнения**: ~22 секунды

### Покрытие тестами:
- ✅ WebApiTests - 8 тестов
- ✅ CliTests - 13 тестов
- ✅ TextChunkerTests - 5 тестов
- ✅ DeploymentScriptsTests - 25+ тестов
- ✅ MultiTenantTests - 12 тестов
- ✅ ConfigurationTests - 10 тестов
- ✅ ClientLibraryTests - 15 тестов
- ✅ EmbeddingRetryTests - 5 тестов
- ✅ AppConfigTests - 6 тестов
- ✅ AllowedRootsTests - 6 тестов
- ✅ RagOptionsTests - 5 тестов
- ✅ McpStdioE2ETests - 2 теста
- ✅ DocumentParserTests - 8 тестов
- ✅ DatabaseIntegrationTests - 3 теста (с реальным PostgreSQL)
- ✅ SearchIntegrationTests - 5 тестов

## 📦 Артефакты релиза

### Платформы (6 штук):

#### Windows:
- `rag-mcp-server-win-x64.zip` (~43 MB) - MCP Server для Windows x64
- `rag-mcp-server-win-arm64.zip` (~43 MB) - MCP Server для Windows ARM64
- `rag-mcp-cli-win-x64.zip` (~43 MB) - CLI для Windows x64
- `rag-mcp-cli-win-arm64.zip` (~43 MB) - CLI для Windows ARM64

#### Linux:
- `rag-mcp-server-linux-x64.tar.gz` (~43 MB) - MCP Server для Linux x64
- `rag-mcp-server-linux-arm64.tar.gz` (~43 MB) - MCP Server для Linux ARM64
- `rag-mcp-cli-linux-x64.tar.gz` (~43 MB) - CLI для Linux x64
- `rag-mcp-cli-linux-arm64.tar.gz` (~43 MB) - CLI для Linux ARM64

#### macOS:
- `rag-mcp-server-osx-x64.tar.gz` (~43 MB) - MCP Server для macOS Intel
- `rag-mcp-server-osx-arm64.tar.gz` (~43 MB) - MCP Server для macOS Apple Silicon
- `rag-mcp-cli-osx-x64.tar.gz` (~43 MB) - CLI для macOS Intel
- `rag-mcp-cli-osx-arm64.tar.gz` (~43 MB) - CLI для macOS Apple Silicon

### Общие артефакты:
- `rag-mcp-packages.zip` (~20 KB) - Client Library (NuGet)
- `SHA256SUMS.txt` - Контрольные суммы SHA256
- `RELEASE_MANIFEST.txt` - Манифест релиза

**Общий размер**: ~520 MB (все платформы)

## 🔧 Установка

### Windows:
```powershell
# Распаковать архив
Expand-Archive rag-mcp-server-win-x64.zip
cd mcp-server-win-x64

# Запустить сервер
.\MCPserver.exe

# Или использовать CLI
.\RagServer.Cli.exe
```

### Linux:
```bash
# Распаковать архив
tar -xzf rag-mcp-server-linux-x64.tar.gz
cd mcp-server-linux-x64

# Запустить сервер
./MCPserver

# Или использовать CLI
./RagServer.Cli
```

### macOS:
```bash
# Распаковать архив
tar -xzf rag-mcp-server-osx-x64.tar.gz  # или osx-arm64 для Apple Silicon
cd mcp-server-osx-x64

# Запустить сервер
./MCPserver

# Или использовать CLI
./RagServer.Cli
```

### Docker:
```bash
# Собрать образ
docker build -t rag-mcp-server:v0.1.3 .

# Запустить с docker-compose
RAG_MCP_VERSION=v0.1.3 docker-compose -f docker-compose.prod.yml up -d
```

### Локальная сборка:
```powershell
# Windows
.\test-and-build.ps1 -Version 0.1.3 -Action All
```

```bash
# Linux/macOS
chmod +x test-and-build.sh
./test-and-build.sh 0.1.3
```

## 🔄 Изменения в скриптах сборки

### build-release.ps1 (Windows)
- **Обновлено**: Поддержка всех 6 платформ
- **Добавлено**: Автоматическое определение типа архива
- **Улучшено**: Обработка ошибок и валидация

### build-release.sh (Linux/macOS)
- **Обновлено**: Поддержка всех 6 платформ
- **Добавлено**: Автоматическое определение платформы
- **Улучшено**: Создание appropriate архивов

### test-and-build.ps1 (Windows)
- **Новый**: Скрипт для тестирования и сборки
- **Функции**: Test, Build, All
- **Валидация**: Параметр Version

### test-and-build.sh (Linux/macOS)
- **Новый**: Скрипт для тестирования и сборки
- **Интерактивное меню**: Выбор действия
- **Кроссплатформенность**: Работает на всех Unix-системах

## 📋 Требования

- .NET 10 SDK
- Docker (для контейнеризованного развёртывания)
- PostgreSQL 14+ с расширением pgvector
- Ollama с моделями эмбеддингов
- Git (для управления версиями)

## 🐛 Известные проблемы

- NU1903: Предупреждения об уязвимости System.Text.Json 10.0.1 (отслеживается обновление)
- 1 тест пропущен (требует запущенный Ollama для тестирования эмбеддингов)

## 📚 Документация

- [Architecture Guide](docs/ARCHITECTURE.md)
- [API Reference](docs/API_REFERENCE.md)
- [Getting Started](docs/GETTING_STARTED.md)
- [Production Deployment](docs/PRODUCTION_DEPLOYMENT.md)
- [Release Strategy](RELEASE_STRATEGY.md)
- [Translation Plan](TRANSLATION_AND_BUILD_PLAN.md)

## 🔗 Ссылки

- **Repository**: https://github.com/adrobotov/rag-mcp-server
- **Issues**: https://github.com/adrobotov/rag-mcp-server/issues
- **Discussions**: https://github.com/adrobotov/rag-mcp-server/discussions
- **Documentation**: https://github.com/adrobotov/rag-mcp-server/tree/master/docs

## 📝 Changelog

Полная история изменений: [CHANGELOG.md](CHANGELOG.md)

### v0.1.3 (2026-12-17)
- ✅ Мультиплатформенная сборка (6 платформ)
- ✅ Скрипты локального тестирования для всех ОС
- ✅ Перевод документации на русский язык
- ✅ Автоматическое определение платформы
- ✅ Правильные архивы для каждой платформы

### v0.1.2 (2026-12-17)
- ✅ Исправлены ошибки CI/CD на всех платформах
- ✅ Оптимизировано тестирование (только Linux)
- ✅ Добавлены скрипты для локальной сборки релизов
- ✅ Улучшена обработка таймаутов сервисов
- ✅ Все 146 тестов проходят успешно

### v0.1.1
- Предыдущие исправления и улучшения

### v0.1.0 (2026-12-17)
- Первый публичный релиз
- RAG MCP Server с поддержкой PostgreSQL + pgvector
- CLI утилита и клиентская библиотека
- Docker контейнеризация
- CI/CD через GitHub Actions

---

**Full Changelog**: https://github.com/adrobotov/rag-mcp-server/compare/v0.1.2...v0.1.3
