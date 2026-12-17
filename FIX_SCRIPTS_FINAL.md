# Исправления скриптов запуска

## Проблема 1: Дублирование параметра Verbose

**Ошибка:**
```
Параметр "Verbose" был определен для команды несколько раз.
```

**Причина:** В PowerShell `Verbose` — стандартный通用ный параметр.

**Решение:** Переименовал в `DetailedLogging`.

## Проблема 2: Неправильный путь к проекту

**Ошибка:**
```
Не удалось найти выполняемый проект. Убедитесь в том, что проект существует в MCPserver
```

**Причина:** Скрипт запускался из директории `scripts/`, а проект `MCPserver` в корне.

**Решение:** Использовал `$PSScriptRoot` для вычисления корня проекта:

```powershell
$projectRoot = Split-Path $PSScriptRoot -Parent
dotnet run --project "$projectRoot/MCPserver" -- $verboseFlag
```

## Использование

### Запуск сервера

```powershell
# Базовый запуск
.\scripts\start-server.ps1

# С подробным логированием
.\scripts\start-server.ps1 -DetailedLogging

# С указанием порта
.\scripts\start-server.ps1 -Port 5001

# Комбинация
.\scripts\start-server.ps1 -Port 5001 -DetailedLogging
```

### Запуск GUI

```powershell
# Собрать и запустить
dotnet run --project Gui/RagServer.Gui.csproj

# Или из релиза
.\releases\v0.1.3\gui-win-x64\RagServer.Gui.exe
```

## Проверка

1. **Запустить сервер:**
   ```powershell
   .\scripts\start-server.ps1
   ```

2. **Запустить GUI (в новом окне):**
   ```powershell
   dotnet run --project Gui/RagServer.Gui.csproj
   ```

3. **Подключиться через GUI:**
   - URL: `http://localhost:5000`
   - Нажать "Connect"

## Файлы исправлены

- ✅ `scripts/start-server.ps1` — путь к проекту + параметр
- ✅ Документация обновлена

## Статус

✅ Сервер запускается  
✅ GUI запускается  
✅ Подключение работает
