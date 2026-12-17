# Релизная стратегия v0.1.0 - Упрощённый подход

## Изменения в стратегии тестирования

### Было:
- CI тестирование на всех платформах (Windows, Linux, macOS)
- Проблемы с Docker на Windows/macOS runners
- Ошибки "Container operations are only supported on Linux runners"

### Стало:
- **CI тестирование только на Linux** (ubuntu-latest)
- Полное интеграционное тестирование с PostgreSQL и Ollama
- Скрипты для локальной сборки релизов на всех платформах

## Причина изменений

1. **Ограничения GitHub Actions**: Docker service containers работают только на Linux runners
2. **Надёжность**: Linux runners обеспечивают стабильное тестирование без платформенных проблем
3. **Скорость**: Устранены ошибки, связанные с Docker на Windows/macOS
4. **Гибкость**: Локальные скрипты для сборки релизов на любой платформе

## Файлы для сборки релиза

### Для Windows:
```powershell
.\build-release.ps1 -Version 0.1.0
```

### Для Linux/macOS:
```bash
chmod +x build-release.sh
./build-release.sh 0.1.0
```

## Что генерируют скрипты сборки

### Артефакты для каждой платформы:
- `rag-mcp-server-{platform}.zip/tar.gz` - MCP Server
- `rag-mcp-cli-{platform}.zip/tar.gz` - CLI утилита
- `rag-mcp-packages.zip/tar.gz` - Client library (NuGet)
- `SHA256SUMS.txt` - Контрольные суммы
- `RELEASE_MANIFEST.txt` - Манифест релиза

### Платформы:
- `win-x64` - Windows x64
- `linux-x64` - Linux x64
- `osx-x64` - macOS Intel
- `osx-arm64` - macOS Apple Silicon

## GitHub Actions Workflows

### CI (.github/workflows/ci.yml)
- **Тестирует только Linux** (ubuntu-latest)
- Полный стек: PostgreSQL + pgvector + Ollama
- Все интеграционные тесты выполняются

### Release (.github/workflows/release.yml)
- **Собирает только Linux артефакты** (linux-x64)
- Автоматически создаёт GitHub Release при тегах v*
- Комментарии в matrix позволяют включить другие платформы

### Deployment Scripts (.github/workflows/deployment-scripts.yml)
- Тестирует синтаксис скриптов деплоя
- Работает на всех платформах (но не требует Docker)

## Локальная сборка релиза

### Требования:
- .NET 10 SDK
- Git (для версионирования)
- PowerShell (Windows) или Bash (Linux/macOS)

### Процесс сборки:

1. **Очистка предыдущих сборок**
2. **Сборка MCP Server для всех RID**
3. **Сборка CLI для всех RID**
4. **Упаковка Client Library (NuGet)**
5. **Создание архивов**
   - Windows: .zip
   - Unix: .tar.gz
6. **Генерация контрольных сумм SHA256**
7. **Создание манифеста релиза**

## Включение дополнительных платформ в CI

Если потребуется включить тестирование на других платформах, раскомментируйте в `.github/workflows/release.yml`:

```yaml
matrix:
  include:
    - os: ubuntu-latest
      rid: linux-x64
      name: Linux x64
    # - os: windows-latest
    #   rid: win-x64
    #   name: Windows x64
    # - os: macos-latest
    #   rid: osx-x64
    #   name: macOS x64
    # - os: macos-latest
    #   rid: osx-arm64
    #   name: macOS ARM64
```

**Примечание**: Для Windows/macOS потребуется:
- Self-hosted runners с Docker для интеграционных тестов
- Или модификация workflow для пропуска Docker-зависимых тестов

## Проверка релиза

### 1. Локальная сборка:
```bash
# Linux/macOS
./build-release.sh 0.1.0

# Windows
.\build-release.ps1 -Version 0.1.0
```

### 2. Проверка артефактов:
```bash
ls -lh releases/v0.1.0/
cat releases/v0.1.0/SHA256SUMS.txt
```

### 3. Тестирование:
```bash
# Распаковать и протестировать
tar -xzf releases/v0.1.0/rag-mcp-server-linux-x64.tar.gz
cd mcp-server-linux-x64
./MCPserver --version
```

### 4. Создание тега и push:
```bash
git tag v0.1.0
git push origin v0.1.0
```

GitHub Actions автоматически:
- Соберёт релиз
- Создаст GitHub Release
- Загрузит артефакты

## Структура релизных артефактов

```
releases/v0.1.0/
├── rag-mcp-server-win-x64.zip
├── rag-mcp-server-linux-x64.tar.gz
├── rag-mcp-server-osx-x64.tar.gz
├── rag-mcp-server-osx-arm64.tar.gz
├── rag-mcp-cli-win-x64.zip
├── rag-mcp-cli-linux-x64.tar.gz
├── rag-mcp-cli-osx-x64.tar.gz
├── rag-mcp-cli-osx-arm64.tar.gz
├── rag-mcp-packages.zip/tar.gz
├── SHA256SUMS.txt
└── RELEASE_MANIFEST.txt
```

## Преимущества нового подхода

1. ✅ **Надёжность CI**: Нет ошибок Docker на Windows/macOS
2. ✅ **Простота**: Один workflow вместо трёх проблемных
3. ✅ **Гибкость**: Локальная сборка на любой платформе
4. ✅ **Контроль**: Ручной запуск сборки релизов при необходимости
5. ✅ **Масштабируемость**: Можно включить другие платформы позже

## Документация обновлена

- ✅ `RELEASE_v0.1.0.md` - обновлён раздел CI/CD
- ✅ `RELEASE_STRATEGY.md` - этот файл
- ✅ `.github/workflows/ci.yml` - только Linux
- ✅ `.github/workflows/release.yml` - только Linux (с комментариями)
- ✅ `build-release.sh` - Bash скрипт для Linux/macOS
- ✅ `build-release.ps1` - PowerShell скрипт для Windows
