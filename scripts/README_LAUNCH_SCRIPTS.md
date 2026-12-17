# Скрипты для запуска и настройки RAG MCP Server

## Обзор

Этот каталог содержит скрипты для быстрого запуска и настройки RAG MCP Server на различных платформах.

## Скрипты запуска

### start-server.ps1 (Windows)

Запуск сервера как консольного приложения:

```powershell
.\scripts\start-server.ps1
```

**Параметры:**
- `-Port` — порт для запуска (по умолчанию 5000)
- `-Environment` — окружение (Development/Production)
- `-Verbose` — подробный вывод логов

### start-server.sh (Linux/macOS)

Запуск сервера как консольного приложения:

```bash
./scripts/start-server.sh
```

**Параметры:**
- `--port` — порт для запуска (по умолчанию 5000)
- `--environment` — окружение (Development/Production)
- `--verbose` — подробный вывод логов

### start-server-background.ps1 (Windows)

Запуск сервера в фоновом режиме:

```powershell
.\scripts\start-server-background.ps1
```

### start-server-background.sh (Linux/macOS)

Запуск сервера в фоновом режиме:

```bash
./scripts/start-server-background.sh
```

## Скрипты настройки

### configure-server.ps1 (Windows)

Интерактивная настройка сервера:

```powershell
.\scripts\configure-server.ps1
```

Создаёт файл конфигурации `.env` с настройками:
- Подключение к PostgreSQL
- Подключение к Ollama
- Настройки производительности
- Настройки мультитенантности

### configure-server.sh (Linux/macOS)

Интерактивная настройка сервера:

```bash
./scripts/configure-server.sh
```

### setup-environment.ps1 (Windows)

Автоматическая настройка окружения:

```powershell
.\scripts\setup-environment.ps1
```

Устанавливает:
- Переменные окружения
- Проверяет зависимости
- Настраивает PostgreSQL
- Настраивает Ollama

### setup-environment.sh (Linux/macOS)

Автоматическая настройка окружения:

```bash
./scripts/setup-environment.sh
```

## Скрипты проверки

### check-health.ps1 (Windows)

Проверка состояния всех сервисов:

```powershell
.\scripts\check-health.ps1
```

Проверяет:
- Подключение к PostgreSQL
- Подключение к Ollama
- Доступность модели эмбеддингов
- Состояние базы данных

### check-health.sh (Linux/macOS)

Проверка состояния всех сервисов:

```bash
./scripts/check-health.sh
```

### check-dependencies.ps1 (Windows)

Проверка наличия всех зависимостей:

```powershell
.\scripts\check-dependencies.ps1
```

Проверяет:
- .NET SDK
- PostgreSQL
- Ollama
- Docker (опционально)

### check-dependencies.sh (Linux/macOS)

Проверка наличия всех зависимостей:

```bash
./scripts/check-dependencies.sh
```

## Скрипты установки

### install-service.ps1 (Windows)

Установка сервера как системной службы Windows:

```powershell
.\scripts\install-service.ps1
```

### install-service.sh (Linux/macOS)

Установка сервера как системной службы (systemd/launchd):

```bash
./scripts/install-service.sh
```

### uninstall-service.ps1 (Windows)

Удаление системной службы:

```powershell
.\scripts\uninstall-service.ps1
```

### uninstall-service.sh (Linux/macOS)

Удаление системной службы:

```bash
./scripts/uninstall-service.sh
```

## Скрипты управления

### stop-server.ps1 (Windows)

Остановка сервера:

```powershell
.\scripts\stop-server.ps1
```

### stop-server.sh (Linux/macOS)

Остановка сервера:

```bash
./scripts/stop-server.sh
```

### restart-server.ps1 (Windows)

Перезапуск сервера:

```powershell
.\scripts\restart-server.ps1
```

### restart-server.sh (Linux/macOS)

Перезапуск сервера:

```bash
./scripts/restart-server.sh
```

## Скрипты логов

### view-logs.ps1 (Windows)

Просмотр логов сервера:

```powershell
.\scripts\view-logs.ps1
```

### view-logs.sh (Linux/macOS)

Просмотр логов сервера:

```bash
./scripts/view-logs.sh
```

### tail-logs.ps1 (Windows)

Просмотр логов в реальном времени:

```powershell
.\scripts\tail-logs.ps1
```

### tail-logs.sh (Linux/macOS)

Просмотр логов в реальном времени:

```bash
./scripts/tail-logs.sh
```

## Скрипты тестирования

### test-connection.ps1 (Windows)

Тестирование подключения к сервисам:

```powershell
.\scripts\test-connection.ps1
```

### test-connection.sh (Linux/macOS)

Тестирование подключения к сервисам:

```bash
./scripts/test-connection.sh
```

### benchmark-search.ps1 (Windows)

Бенчмаркирование поиска:

```powershell
.\scripts\benchmark-search.ps1
```

### benchmark-search.sh (Linux/macOS)

Бенчмаркирование поиска:

```bash
./scripts/benchmark-search.sh
```

## Скрипты Docker

### docker-start.ps1 (Windows)

Запуск в Docker контейнерах:

```powershell
.\scripts\docker-start.ps1
```

### docker-start.sh (Linux/macOS)

Запуск в Docker контейнерах:

```bash
./scripts/docker-start.sh
```

### docker-stop.ps1 (Windows)

Остановка Docker контейнеров:

```powershell
.\scripts\docker-stop.ps1
```

### docker-stop.sh (Linux/macOS)

Остановка Docker контейнеров:

```bash
./scripts/docker-stop.sh
```

## Скрипты миграции

### migrate-database.ps1 (Windows)

Миграция базы данных:

```powershell
.\scripts\migrate-database.ps1
```

### migrate-database.sh (Linux/macOS)

Миграция базы данных:

```bash
./scripts/migrate-database.sh
```

## Скрипты резервного копирования

### backup-database.ps1 (Windows)

Создание резервной копии базы данных:

```powershell
.\scripts\backup-database.ps1
```

### backup-database.sh (Linux/macOS)

Создание резервной копии базы данных:

```bash
./scripts/backup-database.sh
```

### restore-database.ps1 (Windows)

Восстановление базы данных из резервной копии:

```powershell
.\scripts\restore-database.ps1
```

### restore-database.sh (Linux/macOS)

Восстановление базы данных из резервной копии:

```bash
./scripts/restore-database.sh
```

## Использование

### Быстрый старт

1. **Настройка окружения:**
   ```powershell
   # Windows
   .\scripts\setup-environment.ps1
   
   # Linux/macOS
   ./scripts/setup-environment.sh
   ```

2. **Проверка зависимостей:**
   ```powershell
   # Windows
   .\scripts\check-dependencies.ps1
   
   # Linux/macOS
   ./scripts/check-dependencies.sh
   ```

3. **Запуск сервера:**
   ```powershell
   # Windows
   .\scripts\start-server.ps1
   
   # Linux/macOS
   ./scripts/start-server.sh
   ```

### Production deployment

1. **Настройка:**
   ```powershell
   .\scripts\configure-server.ps1
   ```

2. **Установка как службы:**
   ```powershell
   # Windows
   .\scripts\install-service.ps1
   
   # Linux/macOS
   ./scripts/install-service.sh
   ```

3. **Проверка состояния:**
   ```powershell
   .\scripts\check-health.ps1
   ```

## Требования

- .NET 10 SDK
- PostgreSQL 14+ с pgvector
- Ollama с моделью эмбеддингов
- PowerShell 5.1+ (Windows)
- Bash (Linux/macOS)

## Лицензия

MIT License
