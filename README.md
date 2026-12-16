# RAG MCP Server

MCP-сервер на C# (.NET 10) для локальной базы знаний из Markdown и PDF.
Гибридный поиск: pgvector (HNSW) + полнотекстовый индекс PostgreSQL, объединение через
Reciprocal Rank Fusion. Эмбеддинги считает локальный Ollama, ничего не уходит в облако.

## Стек

| Задача | Пакет |
| --- | --- |
| MCP-протокол (stdio) | `ModelContextProtocol` |
| PostgreSQL | `Npgsql` |
| Векторы | `Pgvector` |
| Markdown | `Markdig` |
| PDF | `PdfPig` |
| Эмбеддинги | `OllamaSharp` |

## Инструменты

- `search_knowledge_base(query, limit = 8)` — гибридный поиск, возвращает фрагменты с файлом и заголовком
- `index_path(path)` — индексирует файл или папку, неизменённые файлы пропускаются по SHA256
- `list_documents()` — список документов с числом фрагментов
- `delete_document(path)` — удаляет документ и его фрагменты

## Настройка

Переменные окружения (все необязательные):

| Переменная | По умолчанию | Смысл |
| --- | --- | --- |
| `PGHOST` / `PGPORT` / `PGUSER` / `PGPASSWORD` | `localhost` / `5432` / `postgres` / — | Подключение к PostgreSQL |
| `RAG_PG_DATABASE` | `vectors` | Имя базы |
| `RAG_PG_CONNECTION` | — | Полная строка подключения, переопределяет PG-переменные |
| `RAG_OLLAMA_URL` | `http://127.0.0.1:11434` | Адрес Ollama |
| `RAG_EMBEDDING_MODEL` | `nomic-embed-text` | Модель эмбеддингов |
| `RAG_CHUNK_SIZE` | `1000` | Размер фрагмента в символах |
| `RAG_CHUNK_OVERLAP` | `150` | Перекрытие фрагментов |

Размерность вектора определяется у модели при первом запуске и создаёт таблицы под неё.
При смене модели на другую размерность сервер попросит переиндексировать базу.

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
dotnet run                               # MCP-сервер по stdio
```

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

## Ограничения

- Сервер не генерирует ответы, только возвращает фрагменты с источниками.
- Удалённые с диска файлы не исчезают из базы автоматически — нужен `delete_document`.
- Полнотекстовый индекс использует словари `russian` и `english`; другие языки
  находятся только векторным поиском.