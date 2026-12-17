# RAG MCP Server - Core Library

Основная библиотека предоставляет фундаментальные компоненты для RAG (Retrieval Augmented Generation) MCP сервера.

## Обзор

Эта библиотека содержит основную бизнес-логику, доступ к данным и реализации сервисов, используемые всеми остальными проектами в решении.

## Архитектура

```
Core/
├── Configuration/
│   ├── AppConfig.cs          # Управление конфигурацией
│   └── RagOptions.cs         # Опции RAG
├── Data/
│   └── RagDatabase.cs        # Доступ к данным PostgreSQL + pgvector
├── Services/
│   ├── EmbeddingService.cs   # Сервис эмбеддингов Ollama
│   ├── IndexerService.cs     # Логика индексации документов
│   ├── SearchService.cs      # Реализация гибридного поиска
│   ├── TextChunker.cs        # Стратегии разделения текста
│   ├── DocumentParser.cs     # Парсинг документов разных форматов
│   ├── EmbeddingCache.cs     # LRU кэш для эмбеддингов
│   ├── FileWatcherService.cs # Мониторинг файловой системы
│   ├── MetricsService.cs     # Метрики Prometheus
│   └── RagSchemaInitializer.cs # Управление схемой БД
└── Tools/
    └── RagTools.cs           # Определения инструментов MCP
```

## Основные компоненты

### Конфигурация

**AppConfig**: Статический менеджер конфигурации, читающий из переменных окружения и JSON файлов.

```csharp
var value = AppConfig.Get("RAG_EMBEDDING_MODEL");
var intValue = AppConfig.GetInt("RAG_CHUNK_SIZE", defaultValue: 1000);
```

**RagOptions**: Строго типизированный объект конфигурации для настроек RAG сервера.

```csharp
var options = RagOptions.FromEnvironment();
// Доступ к options.ConnectionString, options.OllamaUrl и т.д.
```

### Доступ к данным

**RagDatabase**: Основной класс для работы с PostgreSQL и pgvector.

```csharp
await database.EnsureSchemaAsync();
await database.IndexDocumentAsync(document);
var results = await database.SearchAsync(query, limit: 10);
```

### Сервисы

**EmbeddingService**: Генерация эмбеддингов через Ollama.

```csharp
var embedding = await embeddingService.GenerateAsync(text);
```

**SearchService**: Гибридный поиск (pgvector + полнотекстовый поиск).

```csharp
var results = await searchService.SearchAsync(query, limit: 10);
```

**IndexerService**: Индексация документов разных форматов.

```csharp
await indexerService.IndexFileAsync(filePath);
await indexerService.IndexDirectoryAsync(directoryPath);
```

## Использование

### Базовое использование

```csharp
using RagServer.Core.Configuration;
using RagServer.Core.Data;
using RagServer.Core.Services;

// Настройка
var options = RagOptions.FromEnvironment();

// Инициализация
var database = new RagDatabase(options);
await database.EnsureSchemaAsync();

// Индексация
var indexer = new IndexerService(database, embeddingService, options);
await indexer.IndexFileAsync("document.md");

// Поиск
var searchService = new SearchService(database, embeddingService, options);
var results = await searchService.SearchAsync("query text", limit: 10);
```

## Зависимости

- **Npgsql** — .NET драйвер для PostgreSQL
- **Pgvector** — поддержка векторных типов PostgreSQL
- **OllamaSharp** — клиент для Ollama
- **Markdig** — парсинг Markdown
- **PdfPig** — извлечение текста из PDF
- **DocumentFormat.OpenXml** — работа с DOCX

## Тестирование

```bash
# Модульные тесты
dotnet test Core/Tests

# Интеграционные тесты (требуется PostgreSQL)
dotnet test Core/Tests --filter "FullyQualifiedName~Integration"
```

## Лицензия

MIT License
