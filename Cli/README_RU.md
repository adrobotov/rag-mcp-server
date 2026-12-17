# RAG MCP Server - CLI

Командностррочная утилита для управления RAG MCP Server.

## Обзор

CLI предоставляет удобный интерфейс командной строки для всех операций с RAG сервером.

## Установка

### Из исходников

```bash
dotnet publish Cli/RagServer.Cli.csproj -c Release
```

### Из релиза

Скачайте архив для вашей платформы с GitHub Releases и распакуйте.

## Использование

### Базовые команды

```bash
# Поиск
RagServer.Cli search "поисковый запрос"

# Индексация файла
RagServer.Cli index /path/to/document.md

# Индексация директории
RagServer.Cli index /path/to/documents

# Список документов
RagServer.Cli list

# Удаление документа
RagServer.Cli delete /path/to/document.md

# Проверка состояния
RagServer.Cli health

# Очистка отсутствующих документов
RagServer.Cli prune
```

### Интерактивный режим

```bash
RagServer.Cli
```

Доступные команды в интерактивном режиме:
- `search <query>` — поиск
- `index <path>` — индексация
- `list` — список документов
- `delete <path>` — удаление
- `health` — проверка состояния
- `prune` — очистка
- `help` — справка
- `exit` или `quit` — выход

## Конфигурация

CLI использует те же переменные окружения, что и сервер:

| Переменная | По умолчанию | Описание |
|------------|--------------|----------|
| `RAG_SERVER_URL` | `http://localhost:5000` | URL сервера |
| `PGHOST` | `localhost` | Хост PostgreSQL |
| `PGPORT` | `5432` | Порт PostgreSQL |
| `PGUSER` | `postgres` | Пользователь PostgreSQL |
| `PGPASSWORD` | — | Пароль PostgreSQL |
| `RAG_PG_DATABASE` | `vectors` | Имя базы данных |

## Примеры

### Поиск с фильтрацией

```bash
# Поиск с лимитом результатов
RagServer.Cli search "machine learning" --limit 20

# Поиск с фильтрами
RagServer.Cli search "query" --tag important --from 2024-01-01
```

### Пакетная индексация

```bash
# Индексация всей директории
RagServer.Cli index /path/to/documents --recursive

# Индексация с исключением
RagServer.Cli index /path/to/docs --exclude "*.tmp"
```

### Скрипты автоматизации

```bash
# Проверка состояния перед индексацией
RagServer.Cli health && RagServer.Cli index /path/to/docs

# Пакетная обработка
for file in *.md; do
  RAG Server.Cli index "$file"
done
```

## Развёртывание

### Как системная служба (Windows)

```powershell
# Используем скрипт развёртывания
.\scripts\install-client.ps1
```

### Как системная служба (Linux/macOS)

```bash
# Используем скрипт развёртывания
./scripts/install-client.sh
```

## Разработка

### Сборка

```bash
dotnet build Cli/RagServer.Cli.csproj
```

### Тестирование

```bash
dotnet test Tests/RagServer.Tests.csproj --filter "FullyQualifiedName~Cli"
```

## Лицензия

MIT License
