# RAG MCP Server - Tests

Модульные и интеграционные тесты для RAG MCP Server.

## Обзор

Этот проект содержит все тесты для проверки корректности работы RAG MCP Server.

## Типы тестов

### Модульные тесты

Модульные тесты проверяют отдельные компоненты без внешних зависимостей:

- **ConfigurationTests** — тестирование конфигурации
- **RagOptionsTests** — тестирование опций RAG
- **TextChunkerTests** — тестирование разделения текста
- **DocumentParserTests** — тестирование парсинга документов
- **ClientLibraryTests** — тестирование клиентской библиотеки
- **CliTests** — тестирование CLI
- **WebApiTests** — тестирование Web API
- **EmbeddingRetryTests** — тестирование повторных попыток эмбеддингов
- **AppConfigTests** — тестирование AppConfig
- **AllowedRootsTests** — тестирование разрешённых корней
- **MultiTenantTests** — тестирование мультитенантности
- **DeploymentScriptsTests** — тестирование скриптов развёртывания

### Интеграционные тесты

Интеграционные тесты проверяют работу с реальными зависимостями:

- **DatabaseIntegrationTests** — тестирование с PostgreSQL + pgvector
- **SearchIntegrationTests** — тестирование поиска
- **DockerConnectivityTests** — тестирование Docker контейнеров
- **McpStdioE2ETests** — end-to-end тестирование MCP протокола

## Запуск тестов

### Все тесты

```bash
dotnet test RagServer.slnx
```

### Только модульные тесты

```bash
dotnet test RagServer.slnx --filter "FullyQualifiedName!~Integration&FullyQualifiedName!~Docker"
```

### Только интеграционные тесты

```bash
# Требуется Docker
dotnet test RagServer.slnx --filter "FullyQualifiedName~Integration"
```

### Конкретный тест

```bash
dotnet test RagServer.slnx --filter "FullyQualifiedName~DatabaseIntegrationTests"
```

## Требования

### Для модульных тестов

- .NET 10 SDK
- Никаких внешних зависимостей

### Для интеграционных тестов

- .NET 10 SDK
- Docker (для Testcontainers)
- PostgreSQL с pgvector (или через Testcontainers)
- Ollama (для некоторых тестов)

## Структура тестов

```
Tests/
├── ConfigurationTests.cs
├── RagOptionsTests.cs
├── TextChunkerTests.cs
├── DocumentParserTests.cs
├── ClientLibraryTests.cs
├── CliTests.cs
├── WebApiTests.cs
├── EmbeddingRetryTests.cs
├── AppConfigTests.cs
├── AllowedRootsTests.cs
├── MultiTenantTests.cs
├── DeploymentScriptsTests.cs
├── DatabaseIntegrationTests.cs
├── SearchIntegrationTests.cs
├── DockerConnectivityTests.cs
├── McpStdioE2ETests.cs
└── Fixtures/
    ├── sample.md
    ├── sample.pdf
    └── sample.docx
```

## Тестовые фикстуры

Директория `Fixtures/` содержит тестовые документы:

- **sample.md** — пример Markdown документа
- **sample.pdf** — пример PDF документа
- **sample.docx** — пример Word документа

Эти файлы используются интеграционными тестами для проверки парсинга разных форматов.

## Покрытие тестами

### Измерение покрытия

```bash
dotnet test /p:CollectCoverage=true /p:CoverletOutputFormat=opencover
```

### Отчёт о покрытии

Покрытие можно посмотреть в Output窗口 после запуска тестов с coverage.

## CI/CD

Тесты запускаются автоматически в GitHub Actions:

- **Модульные тесты** — на всех платформах
- **Интеграционные тесты** — только на Linux (для стабильности)

## Разработка тестов

### Соглашения об именовании

- Тестовые классы: `{Component}Tests`
- Тестовые методы: `{MethodName}_{Scenario}_{ExpectedBehavior}`
- Пример: `SearchAsync_WithEmptyQuery_ReturnsEmptyResults`

### Организация тестов

- Используйте `[Collection]` для группировки тестов
- Используйте `[Trait]` для категоризации тестов
- Используйте `[Fact]` для простых тестов
- Используйте `[Theory]` для параметризованных тестов

### Моки и заглушки

Для модульных тестов используйте моки через:

- **Moq** — для интерфейсов
- **NSubstitute** — альтернатива Moq
- **FakeItEasy** — ещё одна альтернатива

## Отладка тестов

### Запуск с подробным выводом

```bash
dotnet test --logger "console;verbosity=detailed"
```

### Запуск конкретного теста

```bash
dotnet test --filter "FullyQualifiedName~ExactTestName"
```

### Отладка в IDE

Запустите тест из IDE (Visual Studio, Rider, VS Code) с точкой останова.

## Лицензия

MIT License
