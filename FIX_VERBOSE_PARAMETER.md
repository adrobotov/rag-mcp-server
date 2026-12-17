# Исправление: Дублирование параметра Verbose в start-server.ps1

## Проблема

При запуске скрипта `start-server.ps1` возникла ошибка:
```
Параметр "Verbose" был определен для команды несколько раз.
```

## Причина

В PowerShell `Verbose` — это **стандартный通用ный параметр** (common parameter), который автоматически добавляется ко всем cmdlet и скриптам. Когда я пытался добавить свой параметр с таким же именем, возник конфликт.

## Решение

Переименовал параметр из `$Verbose` в `$DetailedLogging`:

**Было:**
```powershell
param(
    [Parameter(Mandatory=$false)]
    [switch]$Verbose
)
```

**Стало:**
```powershell
param(
    [Parameter(Mandatory=$false)]
    [switch]$DetailedLogging
)
```

Также обновил:
- Документацию в comment block
- Использования переменной в коде скрипта

## Использование

### Было (не работало):
```powershell
.\scripts\start-server.ps1 -Verbose
```

### Стало (работает):
```powershell
.\scripts\start-server.ps1 -DetailedLogging
```

Или просто:
```powershell
.\scripts\start-server.ps1
```

## Проверка

```powershell
# Без подробного логирования
.\scripts\start-server.ps1

# С подробным логированием
.\scripts\start-server.ps1 -DetailedLogging

# С указанием порта
.\scripts\start-server.ps1 -Port 5001 -DetailedLogging
```

## Альтернативные решения (не использовались)

1. **Использовать `[CmdletBinding()]`** — но это изменило бы поведение скрипта
2. **Использовать другое имя** — выбрано `$DetailedLogging` для ясности
3. **Убрать параметр вообще** — menos гибко

Выбрано переименование как наиболее простое и понятное решение.

## Связанные файлы

- `scripts/start-server.ps1` — исправлен
- `scripts/start-server.sh` — не затронут (Bash не имеет такой проблемы)
