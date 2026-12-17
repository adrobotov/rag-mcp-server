# CI Services: PostgreSQL + Ollama

## Обзор

CI workflow теперь запускает **PostgreSQL (pgvector)** и **Ollama** как сервисы для интеграционных тестов.

## Что добавлено

### 1. PostgreSQL с pgvector

**Сервис:** `pgvector/pgvector:pg16`

**Конфигурация:**
```yaml
services:
  postgres:
    image: pgvector/pgvector:pg16
    env:
      POSTGRES_DB: vectors
      POSTGRES_USER: postgres
      POSTGRES_PASSWORD: ***
    ports:
      - 5432:5432
    options: >-
      --health-cmd pg_isready
      --health-interval 10s
      --health-timeout 5s
      --health-retries 5
```

**Переменные окружения:**
- `RAG_PG_CONNECTION`: `Host=localhost;Port=5432;Database=vectors;Username=postgres;Password=***`

### 2. Ollama

**Установка:**
- **Linux/macOS:** через официальный install script
- **Windows:** через OllamaSetup.exe (silent install)

**Модель:** `nomic-embed-text` (embedding model)

**Переменные окружения:**
- `RAG_OLLAMA_URL`: `http://localhost:11434`
- `RAG_EMBEDDING_MODEL`: `nomic-embed-text`

## Как это работает

### 1. Запуск сервисов

GitHub Actions автоматически запускает PostgreSQL как service container. Ollama устанавливается и запускается на каждом runner.

### 2. Проверка готовности

Workflow проверяет готовность сервисов перед запуском тестов:

```powershell
# PostgreSQL
for ($i = 0; $i -lt 10; $i++) {
  try {
    $result = dotnet run --project Tests\RagServer.Tests.csproj --health
    if ($result -match "PostgreSQL: OK") { break }
  } catch {
    Start-Sleep -Seconds 2
  }
}

# Ollama
for ($i = 0; $i -lt 10; $i++) {
  try {
    Invoke-RestMethod -Uri "http://localhost:11434/api/tags"
    break
  } catch {
    Start-Sleep -Seconds 2
  }
}
```

### 3. Запуск тестов

Тесты запускаются с переменными окружения, указывающими на сервисы:

```yaml
- name: Test
  env:
    RAG_PG_CONNECTION: ${{ env.RAG_PG_CONNECTION }}
    RAG_OLLAMA_URL: ${{ env.RAG_OLLAMA_URL }}
    RAG_EMBEDDING_MODEL: ${{ env.RAG_EMBEDDING_MODEL }}
```

## Преимущества

### [OK] Что теперь работает в CI:

1. **Интеграционные тесты** - могут использовать реальную БД
2. **E2E тесты** - сервер может подключиться к PostgreSQL и Ollama
3. **Embedding тесты** - можно тестировать генерацию эмбеддингов
4. **Производительность** - можно замерять реальную скорость индексации/поиска

### [WARN] Ограничения:

1. **Время выполнения** - установка Ollama и загрузка модели занимает 1-2 минуты
2. **Ресурсы** - macOS runners могут быть медленнее
3. **Capacity** - macOS runners могут ожидать доступности

## Использование

### Для разработчиков:

Тесты автоматически используют сервисы в CI. Локально можно запустить так же:

```powershell
# Локально с реальными сервисами
$env:RAG_PG_CONNECTION = "Host=localhost;Port=5432;Database=vectors;Username=postgres;Password=***"
$env:RAG_OLLAMA_URL = "http://localhost:11434"
$env:RAG_EMBEDDING_MODEL = "nomic-embed-text"

dotnet test --filter "FullyQualifiedName~Integration"
```

### Для тестов:

Тесты могут использовать переменные окружения:

```csharp
var connectionString = Environment.GetEnvironmentVariable("RAG_PG_CONNECTION");
var ollamaUrl = Environment.GetEnvironmentVariable("RAG_OLLAMA_URL");
var model = Environment.GetEnvironmentVariable("RAG_EMBEDDING_MODEL");
```

## Мониторинг

### Проверка статуса сервисов:

Workflow выводит статус в логах:

```
Checking PostgreSQL...
✓ PostgreSQL is ready
Checking Ollama...
✓ Ollama is ready
```

Если сервисы не готовы, тесты продолжат выполняться (многие тесты skips gracefully).

## Стоимость

### Время выполнения:

- **Без сервисов:** ~2-3 минуты
- **С сервисами:** ~4-5 минут (установка Ollama + загрузка модели)

### Ресурсы:

- **PostgreSQL:** ~100 MB RAM
- **Ollama:** ~500 MB RAM (во время загрузки модели)
- **Итого:** ~600 MB RAM на runner

## Альтернативы

### Если нужно ускорить CI:

1. **Использовать кэш для модели Ollama:**
   ```yaml
   - uses: actions/cache@v4
     with:
       path: ~/.ollama
       key: ${{ runner.os }}-ollama-${{ hashFiles('**/ModelName') }}
   ```

2. **Запускать интеграционные тесты отдельно:**
   ```yaml
   jobs:
     unit-tests:
       # Без сервисов - быстро
     integration-tests:
       # С сервисами - медленно
   ```

3. **Использовать self-hosted runners:**
   - Постоянно запущенные сервисы
   - Нет задержки на установку

## Статус

- [OK] **PostgreSQL (pgvector)** - запускается как service container
- [OK] **Ollama** - устанавливается и запускается на всех платформах
- [OK] **Переменные окружения** - настроены для тестов
- [OK] **Проверка готовности** - перед запуском тестов
- [OK] **Graceful degradation** - тесты skips, если сервисы недоступны

## Ссылки

- [CI Workflow](https://github.com/adrobotov/rag-mcp-server/actions/workflows/ci.yml)
- [pgvector Docker Image](https://hub.docker.com/r/pgvector/pgvector)
- [Ollama Installation](https://ollama.ai/download)
- [GitHub Actions Services](https://docs.github.com/en/actions/using-containerized-services/about-service-containers)

---

**Дата:** 17.12.2026  
**Статус:** [OK] Реализовано