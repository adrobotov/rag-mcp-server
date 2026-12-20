# RAG MCP Server

[![CI](https://github.com/adrobotov/rag-mcp-server/actions/workflows/ci.yml/badge.svg)](https://github.com/adrobotov/rag-mcp-server/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
[![M8ven Score](https://m8ven.ai/badge/mcp/adrobotov-rag-mcp-server-3tgqf2?v=213f1a8b67f6ecfed42f8d509647d8b2)](https://m8ven.ai/mcp/adrobotov-rag-mcp-server-3tgqf2?s=readme)
MCP-сервер на C# (.NET 10) для локальной базы знаний из Markdown, PDF, DOCX, TXT и HTML.
Гибридный поиск: pgvector (HNSW) + полнотекстовый индекс PostgreSQL, объединение через
Reciprocal Rank Fusion. Эмбеддинги считает локальный Ollama, ничего не уходит в облако.

## Документация

- **[Получение начала работы](docs/GETTING_STARTED.md)** - Быстрый старт и установка
- **[Архитектура](docs/ARCHITECTURE.md)** - Архитектура системы и дизайн
- **[Справочник API](docs/API_REFERENCE.md)** - Полная документация API
- **[Production Deployment](docs/PRODUCTION_DEPLOYMENT.md)** - Развертывание в production
- **[Load Testing](docs/LOAD_TESTING.md)** - Тестирование производительности
- **[FAQ](docs/FAQ.md)** - Часто задаваемые вопросы
- **[Глоссарий](docs/GLOSSARY.md)** - Термины и определения
- **[Индекс документации](docs/README.md)** - Полный индекс документации

### Документация проектов

- **[Core Library](Core/README.md)** - Основные компоненты
- **[MCP Server](MCPserver/README.md)** - Основной сервер
- **[Web API](Web/README.md)** - REST API
- **[CLI](Cli/README.md)** - Командная строка
- **[Client Library](Client/README.md)** - .NET SDK
- **[Tests](Tests/README.md)** - Тестирование
- **[Benchmarks](Benchmarks/README.md)** - Бенчмарки
- **[Samples](Samples/README.md)** - Примеры использования

## Стек

| Задача | Пакет |
| --- | --- |
| MCP-протокол (stdio) | `ModelContextProtocol` |
| PostgreSQL | `Npgsql` |
| Векторы | `Pgvector` |
| Markdown | `Markdig` |
| PDF | `PdfPig` |
| DOCX | `DocumentFormat.OpenXml` |
| Эмбеддинги | `OllamaSharp` |

## Инструменты

- `search_knowledge_base(query, limit = 8, filter?)` — гибридный поиск, возвращает фрагменты с файлом и заголовком. Опциональный фильтр: tag, dateFrom, dateTo, pathPrefix
- `index_path(path)` — индексирует файл или папку (Markdown, PDF, DOCX, TXT, HTML), неизменённые файлы пропускаются по SHA256
- `list_documents()` — список документов с числом фрагментов
- `delete_document(path)` — удаляет документ и его фрагменты
- `prune_missing()` — удаляет из базы записи, чьи файлы пропали с диска (переименования,
  удаление вне сервера); фрагменты удаляются каскадно

## Настройка

Переменные окружения (все необязательные):

| Переменная | По умолчанию | Смысл |
| --- | --- | --- |
| `PGHOST` / `PGPORT` / `PGUSER` / `PGPASSWORD` | `localhost` / `5432` / `postgres` / — | Подключение к PostgreSQL |
| `RAG_PG_DATABASE` | `vectors` | Имя базы |
| `RAG_PG_CONNECTION` | — | Полная строка подключения, переопределяет PG-переменные |
| `RAG_PG_MAX_POOL_SIZE` | `100` | Максимальный размер пула соединений |
| `RAG_PG_MIN_POOL_SIZE` | `0` | Минимальный размер пула соединений |
| `RAG_PG_CONNECTION_IDLE_LIFETIME` | `300` | Время жизни неактивных соединений (сек) |
| `RAG_PG_COMMAND_TIMEOUT` | `30` | Таймаут команд к БД (сек) |
| `RAG_OLLAMA_URL` | `http://127.0.0.1:11434` | Адрес Ollama |
| `RAG_EMBEDDING_MODEL` | `nomic-embed-text` | Модель эмбеддингов |
| `RAG_CHUNK_SIZE` | `1000` | Размер фрагмента в символах |
| `RAG_CHUNK_OVERLAP` | `150` | Перекрытие фрагментов |
| `RAG_ALLOWED_ROOTS` | — | Разрешённые директории для индексации (через `;` или `,`) |
| `RAG_NAMESPACE` | `default` | Namespace для multi-tenant isolation |

Размерность вектора определяется у модели при первом запуске и создаёт таблицы под неё.
При смене модели на другую размерность сервер попросит переиндексировать базу.

Обращения к Ollama повторяются при сетевых сбоях (4 попытки, экспоненциальная задержка):
кратковременный простой Ollama не ломает ни индексацию, ни поиск.

### Производительность

Сервер включает несколько механизмов оптимизации:

- **Кэширование конфигурации** — JSON-файл конфигурации кэшируется с автоматической
  перезагрузкой при изменении через FileSystemWatcher
- **LRU-кэш эмбеддингов** — повторные запросы используют кэшированные векторы (1000 записей, 100MB по умолчанию)
- **Rate limiting** — ограничение параллельных запросов к Ollama (3 одновременно)
- **Пулы соединений** — настраиваемое количество соединений к PostgreSQL
- **Автоматическая переиндексация** — опциональный FileSystemWatcher для отслеживания изменений файлов

## Метаданные документов

При индексации сервер автоматически извлекает и сохраняет метаданные в поле `metadata` (JSONB):
- **path** — абсолютный путь к файлу
- **size** — размер файла в байтах
- **modified** — дата последнего изменения (UTC)
- **created** — дата создания (UTC)
- **extension** — расширение файла
- **docType** — тип документа (md, pdf, docx, txt, html)
- **frontmatter** — для Markdown файлов: YAML frontmatter если присутствует

Метаданные доступны для фильтрации при поиске через опциональный параметр `filter` в
`search_knowledge_base`. Поддерживаются фильтры:
- `tag` — поиск по тегу в frontmatter
- `dateFrom` / `dateTo` — диапазон дат индексации
- `pathPrefix` — фильтр по префиксу пути

## Multi-tenant Isolation

Сервер поддерживает namespace-based isolation для multi-tenant deployments. Каждый namespace
получает собственную schema в PostgreSQL:

```bash
# Namespace "default" использует public schema (backward compatible)
RAG_NAMESPACE=default

# Namespace "tenant1" создаст schema ns_tenant1
RAG_NAMESPACE=tenant1

# Namespace "tenant2" создаст schema ns_tenant2
RAG_NAMESPACE=tenant2
```

Каждый namespace имеет独立的:
- `documents` table
- `chunks` table  
- `rag_meta` table
- Индексы (HNSW, GIN, doc_id)

Это позволяет:
- Изолировать данные разных клиентов/organisations
- Использовать разные embedding models для разных namespace
- Эффективно масштабировать через partitioning

**Использование:**
```bash
# Для клиента A
RAG_NAMESPACE=clientA dotnet run -- --index "C:\docs\clientA"

# Для клиента B
RAG_NAMESPACE=clientB dotnet run -- --index "C:\docs\clientB"
```

## Требования к PostgreSQL

Нужно расширение [pgvector](https://github.com/pgvector/pgvector). Схема создаётся
автоматически: `vector`, таблицы `documents` / `chunks` / `rag_meta`, индексы
`chunks_hnsw` (HNSW, cosine) и `chunks_fts` (GIN).

Если расширения нет в системе, его можно собрать из исходников под свою версию PostgreSQL:

```
git clone --branch v0.8.7 https://github.com/pgvector/pgvector.git
cd pgvector
set PGROOT=C:\PostgreSQL\18
nmake /F Makefile.win
nmake /F Makefile.win install
```

Без прав администратора на `C:\PostgreSQL\18` можно положить `vector.dll` и
control-файл в отдельный каталог и указать PostgreSQL, где их искать — путь
дополняется подкаталогом `extension`:

```sql
ALTER SYSTEM SET extension_control_path = '$system;C:/pgvector_rag';
SELECT pg_reload_conf();
CREATE EXTENSION vector;
```

## Запуск

```bash
dotnet build
dotnet run -- --index "D:\docs"          # индексация
dotnet run -- --search "запрос" 5        # проверка поиска
dotnet run -- --list                     # список документов
dotnet run -- --delete "D:\docs\a.md"    # удалить документ из базы
dotnet run -- --prune                    # вычистить записи без файлов на диске
dotnet run -- --health                   # проверить подключение к PostgreSQL и Ollama
dotnet run                               # MCP-сервер по stdio
```

### Проверка состояния

Команда `--health` проверяет подключение к всем зависимостям:

```bash
dotnet run -- --health
# Checking PostgreSQL connection...
# ✓ PostgreSQL: OK
# Checking Ollama connection...
# ✓ Ollama: OK (model: nomic-embed-text, dimensions: 768)
# 
# All services healthy!
```

### Интеграционные тесты

Проект включает интеграционные тесты, требующие Docker для запуска Testcontainers:

```bash
# Запуск всех тестов (включая интеграционные)
dotnet test Tests/RagServer.Tests.csproj

# Запуск только unit-тестов
dotnet test Tests/RagServer.Tests.csproj --filter "FullyQualifiedName!~Integration&FullyQualifiedName!~Docker"

# Запуск только интеграционных тестов
dotnet test Tests/RagServer.Tests.csproj --filter "FullyQualifiedName~Integration"
```

Интеграционные тесты используют PostgreSQL с pgvector в Docker контейнерах и автоматически
останавливают контейнеры после завершения.

### Docker Compose для разработки

Для локальной разработки можно использовать готовую конфигурацию:

```bash
docker-compose up -d
```

Это запустит PostgreSQL с pgvector и Ollama с настроенными volumes для персистентности.

Подключение в конфиге MCP-клиента:

```json
{
  "mcpServers": {
    "rag": {
      "command": "dotnet",
      "args": ["run", "--project", "D:\\Projects\\AI\\MCPserver"],
      "env": {
        "PGPASSWORD": "***",
        "RAG_PG_DATABASE": "vectors"
      }
    }
  }
}
```

Логи пишутся только в stderr — stdout занят протоколом MCP.

### Docker Image

Для production можно использовать готовый Docker image:

```bash
# Собрать image
docker build -t rag-mcp-server:latest .

# Запустить с PostgreSQL и Ollama
docker run -d \
  --name rag-server \
  -e RAG_PG_CONNECTION="Host=host.docker.internal;Port=5432;Database=vectors;Username=postgres;Password=***" \
  -e RAG_OLLAMA_URL=http://host.docker.internal:11434 \
  rag-mcp-server:latest
```

Или используйте docker-compose (включает все зависимости):

```bash
docker-compose up -d
```

## Метрики

Сервер собирает метрики в формате OpenTelemetry, которые можно экспортировать в Prometheus:

- `rag_search_requests_total` — общее количество поисковых запросов
- `rag_search_duration_seconds` — длительность поисковых запросов (гистограмма)
- `rag_index_requests_total` — общее количество индексаций
- `rag_index_duration_seconds` — длительность индексации (гистограмма)
- `rag_cache_hits_total` — попадания в кэш эмбеддингов
- `rag_cache_misses_total` — промахи кэша эмбеддингов

Метрики доступны через `System.Diagnostics.Metrics` и могут быть собраны OpenTelemetry Collector
и экспортированы в Prometheus, Grafana или другие системы мониторинга.

### Docker Image

For production deployments, use the optimized Docker setup:

```bash
# Quick start with Docker Compose
cp .env.example .env
# Edit .env with your configuration
docker-compose -f docker-compose.prod.yml up -d
```

See [Production Deployment Guide](docs/PRODUCTION_DEPLOYMENT.md) for detailed instructions.

**Build custom image:**
```bash
docker build -t rag-mcp-server:latest .
docker tag rag-mcp-server:latest your-registry/rag-mcp-server:latest
docker push your-registry/rag-mcp-server:latest
```

The server exposes metrics via OpenTelemetry that can be scraped by Prometheus for monitoring.

## Ограничения

- Сервер не генерирует ответы, только возвращает фрагменты с источниками.
- Удалённые или переименованные с диска файлы остаются в базе, пока не вызовут
  `delete_document` или `prune_missing` (автоматической чистки при индексации нет).
- Полнотекстовый индекс использует словари `russian` и `english`; другие языки
  находятся только векторным поиском.

## Лицензия

[MIT](LICENSE)
