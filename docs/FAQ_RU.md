# Часто задаваемые вопросы (FAQ)

## Общие вопросы

### Что такое RAG MCP Server?

RAG MCP Server — это сервер для создания локальной базы знаний с использованием технологии RAG (Retrieval Augmented Generation). Он позволяет индексировать документы разных форматов и performing гибридный поиск (векторный + полнотекстовый).

### Какие форматы документов поддерживаются?

- Markdown (.md)
- PDF (.pdf)
- Word (.docx)
- Текстовые файлы (.txt)
- HTML (.html, .htm)

### Нужен ли интернет?

Нет, все компоненты работают локально:
- PostgreSQL для хранения
- Ollama для генерации эмбеддингов
- Никакие данные не отправляются в облако

## Установка и настройка

### Как установить?

1. Установите .NET 10 SDK
2. Установите PostgreSQL с расширением pgvector
3. Установите Ollama и модель эмбеддингов
4. Склонируйте репозиторий и соберите проект

### Какие системные требования?

- **ОС**: Windows, Linux, macOS
- **Архитектура**: x64, ARM64
- **.NET**: 10 SDK
- **PostgreSQL**: 14+ с pgvector
- **Ollama**: любая версия с поддержкой эмбеддингов
- **RAM**: минимум 4GB (рекомендуется 8GB+)
- **Диск**: зависит от размера базы знаний

### Как настроить подключение к PostgreSQL?

Используйте переменные окружения:

```bash
export PGHOST=localhost
export PGPORT=5432
export PGUSER=postgres
export PGPASSWORD=yourpassword
export RAG_PG_DATABASE=vectors
```

Или полную строку подключения:

```bash
export RAG_PG_CONNECTION="Host=localhost;Port=5432;Database=vectors;Username=postgres;Password=yourpassword"
```

### Как настроить Ollama?

1. Установите Ollama: https://ollama.ai
2. Загрузите модель эмбеддингов:
   ```bash
   ollama pull nomic-embed-text
   ```
3. Убедитесь, что сервер запущен:
   ```bash
   ollama serve
   ```

## Использование

### Как индексировать документы?

#### Через CLI

```bash
RagServer.Cli index /path/to/document.md
RagServer.Cli index /path/to/directory
```

#### Через MCP клиент

```json
{
  "name": "index_path",
  "arguments": {
    "path": "/path/to/document.md"
  }
}
```

#### Через REST API

```bash
curl -X POST http://localhost:5000/api/index \
  -H "Content-Type: application/json" \
  -d '{"path": "/path/to/document.md"}'
```

### Как выполнять поиск?

#### Через CLI

```bash
RagServer.Cli search "поисковый запрос"
RagServer.Cli search "query" --limit 20
```

#### Через MCP клиент

```json
{
  "name": "search_knowledge_base",
  "arguments": {
    "query": "поисковый запрос",
    "limit": 10
  }
}
```

#### Через REST API

```bash
curl -X POST http://localhost:5000/api/search \
  -H "Content-Type: application/json" \
  -d '{"query": "поисковый запрос", "limit": 10}'
```

### Как удалить документ?

#### Через CLI

```bash
RagServer.Cli delete /path/to/document.md
```

#### Через MCP клиент

```json
{
  "name": "delete_document",
  "arguments": {
    "path": "/path/to/document.md"
  }
}
```

## Производительность

### Какие настройки производительности доступны?

- **Размер пула соединений**: `RAG_PG_MAX_POOL_SIZE`
- **Размер кэша эмбеддингов**: настраивается в EmbeddingCache
- **Размер фрагмента**: `RAG_CHUNK_SIZE`
- **Перекрытие фрагментов**: `RAG_CHUNK_OVERLAP`
- **Ограничение параллельных запросов**: rate limiting в EmbeddingService

### Как оптимизировать производительность?

1. Увеличьте размер пула соединений PostgreSQL
2. Используйте SSD для хранения БД
3. Настройте размер фрагментации под ваши документы
4. Включите кэширование эмбеддингов
5. Используйте индексы PostgreSQL для быстрого поиска

### Какие метрики доступны?

Сервер экспортирует метрики в формате Prometheus:

- `rag_search_requests_total` — всего запросов поиска
- `rag_search_duration_seconds` — длительность поиска
- `rag_index_requests_total` — всего операций индексации
- `rag_index_duration_seconds` — длительность индексации
- `rag_cache_hits_total` — попадания в кэш
- `rag_cache_misses_total` — промахи кэша

## Устранение неполадок

### Ошибка подключения к PostgreSQL

**Проблема**: `Cannot connect to PostgreSQL`

**Решение**:
1. Проверьте, что PostgreSQL запущен
2. Убедитесь, что pgvector установлен
3. Проверьте переменные окружения подключения
4. Проверьте防火墙 settings

### Ошибка подключения к Ollama

**Проблема**: `Cannot connect to Ollama`

**Решение**:
1. Убедитесь, что Ollama запущен: `ollama serve`
2. Проверьте URL: `RAG_OLLAMA_URL`
3. Убедитесь, что модель загружена: `ollama list`

### Медленный поиск

**Проблема**: Поиск выполняется медленно

**Решение**:
1. Увеличьте размер пула соединений
2. Проверьте индексы PostgreSQL
3. Уменьшите размер фрагментации
4. Используйте SSD для хранения БД

### Ошибка "Dimension mismatch"

**Проблема**: `Dimension mismatch` при индексации

**Решение**:
1. Убедитесь, что используете одну модель эмбеддингов
2. Переиндексируйте базу при смене модели
3. Проверьте размерность векторов в БД

## Разработка

### Как contribute?

1. Форknite репозиторий
2. Создайте ветку для изменений
3. Внесите изменения и тесты
4. Создайте Pull Request

### Как запустить тесты?

```bash
# Все тесты
dotnet test RagServer.slnx

# Только модульные тесты
dotnet test RagServer.slnx --filter "FullyQualifiedName!~Integration&FullyQualifiedName!~Docker"
```

### Как собрать для production?

```bash
dotnet publish MCPserver -c Release -r win-x64 --self-contained
```

## Лицензия

MIT License
