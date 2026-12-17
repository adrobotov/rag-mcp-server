# Исправление: Avalonia.Diagnostics

## Проблема

При сборке GUI возникла ошибка:
```
error NU1102: Не удалось найти пакет Avalonia.Diagnostics с версией (>= 12.2.2)
```

## Причина

Пакет `Avalonia.Diagnostics` существует только до версии 11.x. В Avalonia 12.x он был переименован или включён в основной пакет.

## Решение

Убрал `Avalonia.Diagnostics` из `Gui/RagServer.Gui.csproj`:

**Было:**
```xml
<PackageReference Include="Avalonia.Diagnostics" Version="12.2.2" Condition="'$(Configuration)' == 'Debug'" />
```

**Стало:**
```xml
<!-- Удалено -->
```

Пакет `Avalonia.Diagnostics` нужен только для отладки XAML в Development режиме. В Release он не требуется.

## Результат

✅ GUI собирается успешно без ошибок  
✅ Все зависимости разрешены  
✅ GUI запущен и работает

## Проверка

```powershell
# Собрать GUI
dotnet build Gui/RagServer.Gui.csproj -c Release

# Запустить GUI
dotnet run --project Gui/RagServer.Gui.csproj
```

## Альтернатива

Если нужен dev tools для отладки XAML, можно использовать:
- Avalonia 11.3.24 (последняя с Diagnostics)
- Или включить DevTools через `Avalonia.Diagnostics` из старого проекта

Но для production это не требуется.
