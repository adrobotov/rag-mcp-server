# Getting Started Guide

This guide will help you get started with the RAG MCP Server quickly.

## Prerequisites

1. **.NET 10 SDK** - [Download](https://dotnet.microsoft.com/download)
2. **PostgreSQL** with pgvector extension
3. **Ollama** with an embedding model
4. **Docker** (optional, for containerized deployment)

## Quick Start

### 1. Install Prerequisites

#### PostgreSQL with pgvector

**Using Docker (recommended):**
```bash
docker run -d \
  --name pgvector \
  -e POSTGRES_DB=vectors \
  -e POSTGRES_USER=postgres \
  -e POSTGRES_PASSWORD=*** \
  -p 5432:5432 \
  pgvector/pgvector:pg18
```

**Manual installation:**
```bash
# Ubuntu/Debian
sudo apt-get update
sudo apt-get install postgresql postgresql-contrib

# Install pgvector
git clone --branch v0.8.7 https://github.com/pgvector/pgvector.git
cd pgvector
make
sudo make install
```

#### Ollama

```bash
# Install Ollama
curl -https://ollama.ai/install.sh | sh

# Pull embedding model
ollama pull nomic-embed-text
```

### 2. Clone and Build

```bash
git clone https://github.com/adrobotov/rag-mcp-server.git
cd rag-mcp-server
dotnet build
```

### 3. Configure

Set environment variables:

```bash
# PostgreSQL
export PGHOST=localhost
export PGPORT=5432
export PGUSER=postgres
export PGPASSWORD=postgres
export RAG_PG_DATABASE=vectors

# Ollama
export RAG_OLLAMA_URL=http://localhost:11434
export RAG_EMBEDDING_MODEL=nomic-embed-text

# Optional: Namespace for isolation
export RAG_NAMESPACE=default
```

Or create a `.env` file:

```env
PGHOST=localhost
PGPORT=5432
PGUSER=postgres
PGPASSWORD=your-password
RAG_PG_DATABASE=vectors
RAG_OLLAMA_URL=http://localhost:11434
RAG_EMBEDDING_MODEL=nomic-embed-text
```

### 4. Index Documents

```bash
# Index a directory
dotnet run -- --index /path/to/documents

# Or use the CLI
dotnet run --project Cli/RagServer.Cli.csproj -- --index /path/to/documents
```

### 5. Search

```bash
# Command line
dotnet run -- --search "your query" 10

# Interactive CLI
dotnet run --project Cli/RagServer.Cli.csproj
rag> search "your query" 10
```

### 6. Use with MCP Client

Configure your MCP client (e.g., Claude Desktop):

```json
{
  "mcpServers": {
    "rag": {
      "command": "dotnet",
      "args": ["run", "--project", "path/to/MCPserver.csproj"],
      "env": {
        "PGHOST": "localhost",
        "PGUSER": "postgres",
        "PGPASSWORD": "your-password",
        "RAG_OLLAMA_URL": "http://localhost:11434"
      }
    }
  }
}
```

## Usage Examples

### Using the CLI

#### Interactive Mode

```bash
dotnet run --project Cli/RagServer.Cli.csproj
```

```
rag> search "machine learning" 5
rag> index /docs
rag> list
rag> health
```

#### Command-Line Mode

```bash
# Search
dotnet run --project Cli/RagServer.Cli.csproj -- --search "query" 10

# Index
dotnet run --project Cli/RagServer.Cli.csproj -- --index /docs

# List documents
dotnet run --project Cli/RagServer.Cli.csproj -- --list
```

### Using the Web API

Start the Web API:

```bash
dotnet run --project Web/RagServer.Web.csproj
```

Search:

```bash
curl "http://localhost:5000/api/search?query=test&limit=5"
```

Index:

```bash
curl -X POST "http://localhost:5000/api/index?path=/docs"
```

### Using the .NET Client

```csharp
using RagServer.Client;

using var client = new RagClient("http://localhost:5000");

// Search
var results = await client.SearchAsync("your query", limit: 10);
foreach (var result in results.Results)
{
    Console.WriteLine($"{result.Path}: {result.Content}");
}

// Index
var indexResult = await client.IndexAsync("/path/to/docs");
Console.WriteLine($"Indexed: {indexResult.Indexed}");
```

## Docker Deployment

### Quick Start with Docker Compose

```bash
# Copy and configure environment
cp .env.example .env
# Edit .env with your settings

# Start all services
docker-compose -f docker-compose.prod.yml up -d

# Check status
docker-compose -f docker-compose.prod.yml ps
```

### Access Services

- **Web API**: http://localhost:5000
- **PostgreSQL**: localhost:5432
- **Ollama**: localhost:11434

## Configuration

### Environment Variables

See [Core Configuration](../Core/README.md#configuration) for all available options.

Key settings:

- `RAG_PG_CONNECTION` - Full PostgreSQL connection string
- `RAG_OLLAMA_URL` - Ollama service URL
- `RAG_EMBEDDING_MODEL` - Embedding model name
- `RAG_CHUNK_SIZE` - Text chunk size (default: 1000)
- `RAG_CHUNK_OVERLAP` - Chunk overlap (default: 150)
- `RAG_ALLOWED_ROOTS` - Allowed directories for indexing
- `RAG_NAMESPACE` - Namespace for multi-tenant isolation

### Configuration File

Create `appsettings.json`:

```json
{
  "RagOptions": {
    "ConnectionString": "Host=localhost;...",
    "OllamaUrl": "http://localhost:11434",
    "EmbeddingModel": "nomic-embed-text",
    "ChunkSize": 1000,
    "ChunkOverlap": 150
  }
}
```

## Troubleshooting

### PostgreSQL Connection Issues

```bash
# Check PostgreSQL is running
pg_isready

# Check pgvector extension
psql -c "SELECT * FROM pg_extension WHERE extname = 'vector';"

# Test connection
psql -h localhost -U postgres -d vectors
```

### Ollama Connection Issues

```bash
# Check Ollama is running
curl http://localhost:11434/api/tags

# List available models
ollama list

# Test embedding
ollama embed "test" nomic-embed-text
```

### Search Returns No Results

1. Verify documents were indexed:
   ```bash
   dotnet run -- --list
   ```

2. Check indexing report for errors

3. Verify search query matches content

4. Check PostgreSQL indexes:
   ```sql
   SELECT * FROM pg_indexes WHERE tablename = 'chunks';
   ```

### Performance Issues

1. Increase connection pool size:
   ```bash
   export RAG_PG_MAX_POOL_SIZE=200
   ```

2. Adjust chunk size:
   ```bash
   export RAG_CHUNK_SIZE=2000
   ```

3. Monitor metrics:
   - Check Prometheus metrics
   - Review query performance
   - Monitor cache hit rates

## Next Steps

- Read the [Architecture Guide](ARCHITECTURE.md)
- Explore the [API Reference](API_REFERENCE.md)
- Review [Production Deployment](PRODUCTION_DEPLOYMENT.md)
- Check [Load Testing](LOAD_TESTING.md)
- See [Samples](../Samples/README.md) for examples

## Getting Help

- 📖 [Documentation](../README.md)
- 🐛 [Issue Tracker](https://github.com/adrobotov/rag-mcp-server/issues)
- 💬 [Discussions](https://github.com/adrobotov/rag-mcp-server/discussions)

## See Also

- [Main README](../README.md) - Project overview
- [Architecture](ARCHITECTURE.md) - System architecture
- [API Reference](API_REFERENCE.md) - Complete API docs
- [Production Deployment](PRODUCTION_DEPLOYMENT.md) - Deployment guide
## Проверка индексации и поиска

Из корня репозитория запустите PostgreSQL с pgvector и Ollama:

```sh
docker compose up -d postgres ollama
docker compose exec ollama ollama pull nomic-embed-text
dotnet build RagServer.slnx -c Release
dotnet test RagServer.slnx -c Release --no-build --filter "FullyQualifiedName~IndexAndSearch_ReflectsUpdatedDocument"
```

Тест поднимает собственную временную базу через Testcontainers и использует
Ollama по адресу http://localhost:11434. При уже запущенном Ollama достаточно
загрузить модель командой `ollama pull nomic-embed-text` и запустить сборку и тест.
Адрес и модель можно задать через `RAG_OLLAMA_URL` и `RAG_EMBEDDING_MODEL`.

Для ручной проверки HTTP задайте `RAG_PG_CONNECTION` для БД из Compose
(хост localhost, порт 5432, база vectors, пользователь postgres, пароль из
`docker-compose.yml`) и запустите `dotnet run --project Web/RagServer.Web.csproj`.
Откройте Swagger по адресу, указанному сервером при запуске, добавив `/swagger`
при запуске в режиме Development. Вызовите `POST /api/index` с абсолютным
путём к Markdown-файлу, затем `GET /api/search` с запросом по его тексту.

Чтобы проверить MCP и HTTP вместе, после сборки запустите
`pwsh -NoProfile -File scripts/smoke-rag.ps1`. Укажите в
`RAG_PG_CONNECTION` одноразовую тестовую базу: сценарий создаёт в ней отдельную
схему. Он индексирует Markdown через MCP, находит его через HTTP,
обновляет через HTTP и проверяет новый текст через MCP.

## Сетевой пилот Web API

Без ключа Web API принимает обращения с loopback. Для пилота за HTTPS-прокси
задайте секрет через `RAG_HTTP_API_KEY` и передавайте его в заголовке
`X-Rag-Api-Key` для HTTP-запросов, включая проверки состояния. Настройте
`RAG_HTTP_ALLOWED_ORIGINS` как список точных адресов браузерных клиентов через
запятую, например `https://rag.example.test`. При пустом списке браузерные
запросы с других источников не получают разрешение CORS.

`GET /health/live` подтверждает, что HTTP-сервер отвечает.
`GET /health/ready` проверяет доступ к PostgreSQL и получение размерности
эмбеддингов. При сбое проверки возвращается HTTP 503.

Пилотная конфигурация предполагает один доверенный контур пользователей на
экземпляр Web API. Общий ключ предоставляет доступ ко всем операциям и
коллекции экземпляра. Ограничение HTTP-операций с каталогами и проверка
восстановления базы ещё входят в план пилота.

For authenticated HTTP access, configure both `RAG_HTTP_API_KEY` and
`RAG_ALLOWED_ROOTS`. Index and delete requests outside those roots are rejected.
The recursive indexer skips reparse points when roots are restricted. Global
pruning is disabled in that mode because it cannot safely distinguish documents
outside the configured roots. Use document-level deletion instead.