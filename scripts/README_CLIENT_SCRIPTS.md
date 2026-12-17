# Скрипты для установки и удаления клиента

## Обзор

Этот каталог содержит скрипты для установки и удаления RAG MCP Client на различных платформах.

## Скрипты установки

### install-client.ps1 (Windows)

Установка CLI клиента:

```powershell
.\scripts\install-client.ps1 -ServerUrl http://localhost:5000
```

**Параметры:**
- `-ServerUrl` — URL сервера (по умолчанию http://localhost:5000)
- `-InstallPath` — путь установки (по умолчанию $env:LOCALAPPDATA\RagServer)

**Что делает:**
- Копирует CLI файл в директорию установки
- Создаёт конфигурационный файл
- Добавляет в PATH (опционально)
- Создаёт ярлык в меню Пуск (опционально)
- Проверяет корректность установки

### install-client.sh (Linux/macOS)

Установка CLI клиента:

```bash
./scripts/install-client.sh --server-url http://localhost:5000
```

**Параметры:**
- `--server-url` — URL сервера (по умолчанию http://localhost:5000)
- `--install-path` — путь установки (по умолчанию ~/.local/share/ragserver)

**Что делает:**
- Копирует CLI файл в директорию установки
- Создаёт конфигурационный файл
- Добавляет в PATH (опционально)
- Создаёт desktop файл (опционально)
- Проверяет корректность установки

## Скрипты удаления

### uninstall-client.ps1 (Windows)

Удаление CLI клиента:

```powershell
.\scripts\uninstall-client.ps1
```

**Что делает:**
- Удаляет директорию установки
- Удаляет из PATH
- Удаляет ярлык из меню Пуск

### uninstall-client.sh (Linux/macOS)

Удаление CLI клиента:

```bash
./scripts/uninstall-client.sh
```

**Что делает:**
- Удаляет директорию установки
- Удаляет из PATH
- Удаляет desktop файл

## Использование

### Установка клиента

#### Windows

```powershell
# Установка по умолчанию
.\scripts\install-client.ps1

# Установка с указанным URL сервера
.\scripts\install-client.ps1 -ServerUrl http://server:5000

# Установка в自定义 директорию
.\scripts\install-client.ps1 -InstallPath "C:\Tools\RagServer"
```

#### Linux/macOS

```bash
# Установка по умолчанию
./scripts/install-client.sh

# Установка с указанным URL сервера
./scripts/install-client.sh --server-url http://server:5000

# Установка в自定义 директорию
./scripts/install-client.sh --install-path /opt/ragserver
```

### Удаление клиента

#### Windows

```powershell
.\scripts\uninstall-client.ps1
```

#### Linux/macOS

```bash
./scripts/uninstall-client.sh
```

##使用后 использование

После установки клиента можно использовать команды:

```bash
# Поиск
RagServer.Cli search "поисковый запрос"

# Индексация
RagServer.Cli index /path/to/document.md

# Список документов
RagServer.Cli list

# Удаление документа
RagServer.Cli delete /path/to/document.md

# Проверка состояния
RagServer.Cli health
```

## Конфигурация

Конфигурационный файл создаётся автоматически при установке:

**Windows:** `%LOCALAPPDATA%\RagServer\client-config.json`
**Linux/macOS:** `~/.local/share/ragserver/client-config.json`

Содержание:
```json
{
  "ServerUrl": "http://localhost:5000",
  "Timeout": 100,
  "MaxRetryAttempts": 3,
  "RetryDelay": 1
}
```

## Требования

- .NET 10 SDK (для сборки из исходников)
- PowerShell 5.1+ (Windows)
- Bash (Linux/macOS)

## Лицензия

MIT License
