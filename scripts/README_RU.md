# RAG MCP Server - Scripts

Скрипты для развёртывания и управления RAG MCP Server.

## Обзор

Эт каталог содержит скрипты для развёртывания, управления и тестирования RAG MCP Server на различных платформах.

## Скрипты развёртывания

### Windows (PowerShell)

#### deploy-server.ps1

Развёртывание RAG MCP Server как системной службы:

```powershell
.\scripts\deploy-server.ps1 -Version 0.1.3
```

**Параметры:**
- `-Version` — версия для развёртывания
- `-InstallPath` — путь установки (по умолчанию `C:\RagServer`)
- `-ServiceName` — имя службы (по умолчанию `RagServer`)
- `-Method` — метод установки (`service`, `console`, `docker`)

#### install-client.ps1

Установка CLI клиента:

```powershell
.\scripts\install-client.ps1 -ServerUrl http://localhost:5000
```

**Параметры:**
- `-ServerUrl` — URL сервера
- `-InstallPath` — путь установки

#### get-version.ps1

Получение версии из git тегов:

```powershell
.\scripts\get-version.ps1
```

### Linux/macOS (Bash)

#### deploy-server.sh

Развёртывание RAG MCP Server как системной службы:

```bash
./scripts/deploy-server.sh --version 0.1.3
```

**Параметры:**
- `--version` — версия для развёртывания
- `--install-path` — путь установки
- `--service-name` — имя службы
- `--method` — метод установки (`systemd`, `console`, `docker`)

#### install-client.sh

Установка CLI клиента:

```bash
./scripts/install-client.sh --server-url http://localhost:5000
```

**Параметры:**
- `--server-url` — URL сервера
- `--install-path` — путь установки

#### get-version.sh

Получение версии из git тегов:

```bash
./scripts/get-version.sh
```

## Скрипты тестирования

### test-in-linux.sh

Тестирование в Linux контейнере:

```bash
./scripts/test-in-linux.sh
```

### load-test.ps1

Тестирование производительности (Windows):

```powershell
.\scripts\load-test.ps1
```

### index-throughput-test.ps1

Тестирование пропускной способности индексации:

```powershell
.\scripts\index-throughput-test.ps1
```

## Скрипты генерации документации

### md-to-pdf.ps1

Генерация PDF из Markdown (Windows):

```powershell
.\scripts\md-to-pdf.ps1 -InputFile README.md -OutputFile README.pdf
```

### md-to-pdf.sh

Генерация PDF из Markdown (Linux/macOS):

```bash
./scripts/md-to-pdf.sh README.md README.pdf
```

## Скрипты тестовых данных

### setup.md

Инструкции по настройке тестовых данных.

### faq.md

Часто задаваемые вопросы.

## Использование

### Развёртывание сервера

#### Windows

```powershell
# Развёртывание как службы
.\scripts\deploy-server.ps1 -Version 0.1.3 -Method service

# Развёртывание в консольном режиме
.\scripts\deploy-server.ps1 -Version 0.1.3 -Method console

# Развёртывание в Docker
.\scripts\deploy-server.ps1 -Version 0.1.3 -Method docker
```

#### Linux/macOS

```bash
# Развёртывание как systemd службы
./scripts/deploy-server.sh --version 0.1.3 --method systemd

# Развёртывание в консольном режиме
./scripts/deploy-server.sh --version 0.1.3 --method console

# Развёртывание в Docker
./scripts/deploy-server.sh --version 0.1.3 --method docker
```

### Установка клиента

#### Windows

```powershell
.\scripts\install-client.ps1 -ServerUrl http://localhost:5000
```

#### Linux/macOS

```bash
./scripts/install-client.sh --server-url http://localhost:5000
```

## Требования

### Windows

- PowerShell 5.1 или выше
- .NET 10 SDK (для сборки из исходников)
- Docker (для контейнеризованного развёртывания)

### Linux/macOS

- Bash
- .NET 10 SDK (для сборки из исходников)
- Docker (для контейнеризованного развёртывания)

## Лицензия

MIT License
