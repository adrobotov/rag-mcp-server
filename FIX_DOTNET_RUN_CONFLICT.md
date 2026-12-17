# Финальное исправление: Конфликт проектов при запуске

## Проблема

При запуске `.\scripts\start-server.ps1` возникали ошибки компиляции GUI файлов как части MCPserver.csproj:

```
error CS0579: Повторяющийся атрибут
error CS0246: Не удалось найти тип или имя пространства имен "Avalonia"
```

## Причина

`dotnet run --project`试图 автоматически разрешить зависимости из solution, включая GUI проект, но MCPserver.csproj не имеет ссылок на Avalonia.

## Решение

Изменил скрипт `start-server.ps1`, чтобы он явно собирал и запускал только MCPserver без dependencies от GUI:

```powershell
# Собираем и запускаем только MCPserver (не solution)
Push-Location $projectRoot
try {
    dotnet build $projectFile -c Release --no-restore
    if ($LASTEXITCODE -eq 0) {
        dotnet run --project $projectFile --no-build -c Release -- $verboseFlag
    }
} finally {
    Pop-Location
}
```

## Ключевые изменения

1. **Явная сборка** перед запуском: `dotnet build $projectFile`
2. **Запуск без пересборки**: `--no-build`
3. **Изоляция от solution**: используем `$projectFile` вместо solution

## Использование

```powershell
# Теперь работает корректно
.\scripts\start-server.ps1
.\scripts\start-server.ps1 -Port 5001
.\scripts\start-server.ps1 -DetailedLogging
```

## Альтернативные решения (не использовались)

1. **Удалить GUI из solution** — менее гибко
2. **Использовать `--no-restore` везде** — не решает проблему
3. **Разделить на отдельные solution** — сложно поддерживать

Выбрано явное разделение сборки и запуска.

## Статус

✅ Сервер запускается корректно  
✅ GUI можно запустить отдельно  
✅ Нет конфликтов между проектами
