# RAG MCP Server - MCP Server

MCP (Model Context Protocol) сервер для работы через stdio транспорт.

## Обзор

Этот проект представляет собой основной MCP сервер, который предоставляет RAG functionality через стандартный ввод/вывод.

## Архитектура

```
MCPserver/
├── Program.cs                 # Точка входа
├── McpServer.cs              # Основная логика MCP сервера
├── Tools/                    # Определения инструментов MCP
│   ├── SearchTool.cs
│   ├── IndexTool.cs
│   └── ListTool.cs
└── appsettings.json          # Конфигурация
```

## Использование

### Запуск сервера

```bash
# Прямой запуск
dotnet run --project MCPserver

# Или после сборки
./MCPserver/bin/Release/net10.0/MCPserver
```

### Подключение через MCP клиент

Сервер работает через stdio транспорт. Подключитесь стандартным способом:

```json
{
  "servers": {
    "rag": {
      "command": "MCPserver",
      "args": []
    }
  }
}
```

## Доступные инструменты

### search_knowledge_base

Поиск по базе знаний.

**Параметры:**
- `query` (string) — поисковый запрос
- `limit` (number) — максимальное количество результатов (по умолчанию 8)
- `filter` (object) — фильтры (tag, dateFrom, dateTo, pathPrefix)

**Пример:**
```json
{
  "name": "search_knowledge_base",
  "arguments": {
    "query": "как настроить поиск",
    "limit": 10
  }
}
```

### index_path

Индексация файла или директории.

**Параметры:**
- `path` (string) — путь к файлу или директории

**Пример:**
```json
{
  "name": "index_path",
  "arguments": {
    "path": "/path/to/documents"
  }
}
```

### list_documents

Список проиндексированных документов.

**Параметры:** нет

**Пример:**
```json
{
  "name": "list_documents",
  "arguments": {}
}
```

### delete_document

Удаление документа из базы.

**Параметры:**
- `path` (string) — путь к документу

**Пример:**
```json
{
  "name": "delete_document",
  "arguments": {
    "path": "/path/to/document.md"
  }
}
```

### prune_missing

Удаление записей о файлах, которые больше не существуют на диске.

**Параметры:** нет

**Пример:**
```json
{
  "name": "prune_missing",
  "arguments": {}
}
```

## Конфигурация

Переменные окружения:

| Переменная | По умолчанию | Описание |
|------------|--------------|----------|
| `PGHOST` | `localhost` | Хост PostgreSQL |
| `PGPORT` | `5432` | Порт PostgreSQL |
| `PGUSER` | `postgres` | Пользователь PostgreSQL |
| `PGPASSWORD` | — | Пароль PostgreSQL |
| `RAG_PG_DATABASE` | `vectors` | Имя базы данных |
| `RAG_OLLAMA_URL` | `http://127.0.0.1:11434` | URL Ollama |
| `RAG_EMBEDDING_MODEL` | `nomic-embed-text` | Модель эмбеддингов |

## Разработка

### Сборка

```bash
dotnet build MCPserver/MCPserver.csproj
```

### Тестирование

```bash
dotnet test Tests/RagServer.Tests.csproj --filter "FullyQualifiedName~McpStdio"
```

## Лицензия

MIT License
