# Docker Compose для RAG-сервера

## Структура проекта

Проект использует Docker Compose для запуска трёх сервисов:
1. PostgreSQL с pgvector — хранение векторов и документов
2. Ollama — генерация эмбеддингов
3. RagServer — основной сервер

## Базовая конфигурация

Файл `docker-compose.yml` определяет:

```yaml
services:
  postgres:
    image: pgvector/pgvector:pg16
    environment:
      POSTGRES_DB: vectors
      POSTGRES_USER: postgres
      POSTGRES_PASSWORD: postgres
    ports:
      - "5432:5432"
    volumes:
      - pgdata:/var/lib/postgresql/data

  ollama:
    image: ollama/ollama
    ports:
      - "11434:11434"
    volumes:
      - ollama_data:/root/.ollama

  rag-server:
    build: .
    environment:
      RAG_PG_CONNECTION: "Host=postgres;Port=5432;Database=vectors..."
      RAG_OLLAMA_URL: "http://ollama:11434"
    ports:
      - "8080:8080"
    depends_on:
      - postgres
      - ollama
```

## Production deployment

Для продакшена используйте `docker-compose.prod.yml` с ограничениями ресурсов:
- PostgreSQL: 2 ГБ RAM
- Ollama: 4 ГБ RAM
- RagServer: 1 ГБ RAM

## Монтирование данных

Для индексации файлов используйте volume mounts:

```yaml
volumes:
  - ./data:/app/data:ro
```
