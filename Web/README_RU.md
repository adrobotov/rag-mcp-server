# RAG MCP Server - Web API

REST API интерфейс для RAG MCP Server.

## Обзор

Этот проект предоставляет REST API для доступа к функциональности RAG через HTTP.

## Архитектура

```
Web/
├── Program.cs                 # Точка входа (ASP.NET Core)
├── Controllers/
│   ├── SearchController.cs    # Контроллер поиска
│   └── IndexController.cs     # Контроллер индексации
├── Models/
│   ├── SearchRequest.cs
│   ├── SearchResponse.cs
│   └── IndexRequest.cs
└── appsettings.json
```

## API Endpoints

### POST /api/search

Поиск по базе знаний.

**Запрос:**
```json
{
  "query": "поисковый запрос",
  "limit": 10,
  "filter": {
    "tag": "important",
    "dateFrom": "2024-01-01",
    "dateTo": "2024-12-31"
  }
}
```

**Ответ:**
```json
{
  "results": [
    {
      "path": "/path/to/document.md",
      "chunk": "текст фрагмента",
      "score": 0.95,
      "metadata": {
        "title": "Заголовок документа",
        "tags": ["tag1", "tag2"]
      }
    }
  ],
  "total": 10
}
```

### POST /api/index

Индексация документа.

**Запрос:**
```json
{
  "path": "/path/to/document.md"
}
```

**Ответ:**
```json
{
  "success": true,
  "chunks": 42,
  "message": "Document indexed successfully"
}
```

### GET /api/documents

Список проиндексированных документов.

**Ответ:**
```json
{
  "documents": [
    {
      "path": "/path/to/document.md",
      "chunks": 42,
      "size": 10240,
      "modified": "2024-01-15T10:30:00Z"
    }
  ],
  "total": 1
}
```

### DELETE /api/documents/{path}

Удаление документа.

**Параметры:**
- `path` (query) — путь к документу (URL-encoded)

**Ответ:**
```json
{
  "success": true,
  "message": "Document deleted successfully"
}
```

### POST /api/search/prune

Удаление записей о несуществующих файлах.

**Ответ:**
```json
{
  "success": true,
  "removed": 5,
  "message": "Pruned 5 missing documents"
}
```

## Запуск

### Development

```bash
dotnet run --project Web
```

### Production

```bash
dotnet publish Web -c Release
./Web/bin/Release/net10.0/publish/Web
```

## Конфигурация

Использует те же переменные окружения, что и MCP Server:

- `PGHOST`, `PGPORT`, `PGUSER`, `PGPASSWORD`
- `RAG_PG_DATABASE`
- `RAG_OLLAMA_URL`
- `RAG_EMBEDDING_MODEL`

## Тестирование

```bash
dotnet test Tests/RagServer.Tests.csproj --filter "FullyQualifiedName~WebApi"
```

## Лицензия

MIT License
