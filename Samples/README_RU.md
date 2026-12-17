# RAG MCP Server - Samples

Примеры использования RAG MCP Server.

## Обзор

Этот проект содержит примеры использования RAG MCP Server в различных сценариях.

## Примеры

### 1. Базовое использование Client Library

**Файл:** `BasicUsage.cs`

```csharp
using RagServer.Client;

// Создание клиента
using var client = new RagClient("http://localhost:5000");

// Индексация документа
await client.IndexAsync("document.md");

// Поиск
var results = await client.SearchAsync("поисковый запрос");
```

### 2. Пакетная индексация

**Файл:** `BatchIndexing.cs`

```csharp
// Индексация всей директории
var files = Directory.GetFiles("/path/to/docs", "*.md", SearchOption.AllDirectories);

foreach (var file in files)
{
    await client.IndexAsync(file);
}
```

### 3. Поиск с фильтрацией

**Файл:** `FilteredSearch.cs`

```csharp
var filter = new SearchFilter
{
    Tag = "important",
    DateFrom = new DateTime(2024, 1, 1),
    DateTo = new DateTime(2024, 12, 31)
};

var results = await client.SearchAsync("query", filter: filter);
```

### 4. Мультитенантность

**Файл:** `MultiTenant.cs`

```csharp
// Разные namespace для разных tenants
var tenant1Client = new RagClient("http://localhost:5000");
tenant1Client.Namespace = "tenant1";

var tenant2Client = new RagClient("http://localhost:5000");
tenant2Client.Namespace = "tenant2";
```

### 5. CLI использование

**Файл:** `CliUsage.md`

```bash
# Поиск
RagServer.Cli search "поисковый запрос"

# Индексация
RagServer.Cli index /path/to/document.md

# Список документов
RagServer.Cli list
```

## Запуск примеров

### Базовый пример

```bash
dotnet run --project Samples -- BasicUsage
```

### Все примеры

```bash
dotnet run --project Samples
```

## Требования

- .NET 10 SDK
- Запущенный RAG MCP Server
- PostgreSQL с pgvector
- Ollama с моделью эмбеддингов

## Настройка

Создайте файл `appsettings.json` в корне примеров:

```json
{
  "RagServer": {
    "ServerUrl": "http://localhost:5000",
    "Namespace": "default"
  }
}
```

Или используйте переменные окружения:

```bash
export RAG_SERVER_URL="http://localhost:5000"
export RAG_NAMESPACE="default"
```

## Лицензия

MIT License
