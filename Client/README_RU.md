# RAG MCP Server - Client Library

.NET клиентская библиотека для доступа к RAG MCP Server.

## Обзор

Эта библиотека предоставляет типобезопасный .NET клиент для доступа к RAG functionality.

## Установка

### Через NuGet

```bash
dotnet add package RagServer.Client
```

### Из исходников

```bash
dotnet pack Client/RagServer.Client.csproj -c Release
```

## Использование

### Базовое использование

```csharp
using RagServer.Client;

// Создание клиента
using var client = new RagClient("http://localhost:5000");

// Поиск
var results = await client.SearchAsync("поисковый запрос", limit: 10);
foreach (var result in results)
{
    Console.WriteLine($"{result.Path}: {result.Chunk}");
}

// Индексация
var summary = await client.IndexAsync("/path/to/document.md");
Console.WriteLine($"Indexed {summary.Chunks} chunks");

// Список документов
var documents = await client.ListDocumentsAsync();

// Удаление документа
await client.DeleteDocumentAsync("/path/to/document.md");
```

### Dependency Injection

```csharp
using Microsoft.Extensions.DependencyInjection;
using RagServer.Client;

var services = new ServiceCollection();

services.AddRagClient(options =>
{
    options.ServerUrl = "http://localhost:5000";
    options.Timeout = TimeSpan.FromSeconds(30);
});

var provider = services.BuildServiceProvider();
var client = provider.GetRequiredService<IRagClient>();
```

## API

### IRagClient

Основной интерфейс клиента.

```csharp
public interface IRagClient : IDisposable
{
    // Поиск
    Task<SearchResponse> SearchAsync(string query, int limit = 8, SearchFilter? filter = null);
    
    // Индексация
    Task<IndexResponse> IndexAsync(string path);
    
    // Список документов
    Task<ListDocumentsResponse> ListDocumentsAsync();
    
    // Удаление документа
    Task<bool> DeleteDocumentAsync(string path);
    
    // Очистка отсутствующих документов
    Task<PruneResponse> PruneMissingAsync();
    
    // Проверка состояния
    Task<HealthResponse> HealthAsync();
}
```

### Модели данных

#### SearchResult

```csharp
public record SearchResult
{
    public string Path { get; init; }
    public string Chunk { get; init; }
    public double Score { get; init; }
    public DocumentMetadata? Metadata { get; init; }
}
```

#### SearchFilter

```csharp
public record SearchFilter
{
    public string? Tag { get; init; }
    public DateTime? DateFrom { get; init; }
    public DateTime? DateTo { get; init; }
    public string? PathPrefix { get; init; }
}
```

#### IndexResponse

```csharp
public record IndexResponse
{
    public bool Success { get; init; }
    public int Chunks { get; init; }
    public string? Message { get; init; }
}
```

## Примеры

### Поиск с фильтрацией

```csharp
var filter = new SearchFilter
{
    Tag = "important",
    DateFrom = new DateTime(2024, 1, 1),
    DateTo = new DateTime(2024, 12, 31)
};

var results = await client.SearchAsync("query", limit: 20, filter: filter);
```

### Пакетная индексация

```csharp
var files = Directory.GetFiles("/path/to/docs", "*.md", SearchOption.AllDirectories);

foreach (var file in files)
{
    var response = await client.IndexAsync(file);
    Console.WriteLine($"{file}: {response.Chunks} chunks");
}
```

### Обработка ошибок

```csharp
try
{
    var results = await client.SearchAsync("query");
}
catch (RagClientException ex)
{
    Console.WriteLine($"RAG error: {ex.Message}");
}
catch (HttpRequestException ex)
{
    Console.WriteLine($"Network error: {ex.Message}");
}
```

## Конфигурация

### RagClientOptions

```csharp
public class RagClientOptions
{
    public string ServerUrl { get; set; } = "http://localhost:5000";
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(100);
    public int MaxRetryAttempts { get; set; } = 3;
    public TimeSpan RetryDelay { get; set; } = TimeSpan.FromSeconds(1);
}
```

## Тестирование

```bash
dotnet test Tests/RagServer.Tests.csproj --filter "FullyQualifiedName~Client"
```

## Лицензия

MIT License
