# Скрипты для работы с NuGet пакетами

## Обзор

Этот каталог содержит скрипты для публикации, установки и управления NuGet пакетами RagServer.Client.

## Скрипты публикации

### publish-nuget.ps1

Публикация NuGet пакета на nuget.org:

```powershell
.\scripts\publish-nuget.ps1 -ApiKey "your-api-key"
```

**Параметры:**
- `-ApiKey` — API ключ для nuget.org (обязательный)
- `-Source` — источник для публикации (по умолчанию nuget.org)
- `-PackagePath` — путь к директории с пакетами (по умолчанию .\releases)

**Что делает:**
- Находит все NuGet пакеты в директории releases
- Публикует пакеты на nuget.org
- Публикует symbol пакеты (.snupkg)
- Пропускает дубликаты

### Установка NuGet пакета

#### install-nuget-package.ps1

Установка пакета из nuget.org:

```powershell
.\scripts\install-nuget-package.ps1 -ProjectPath .\MyApp\MyApp.csproj
```

**Параметры:**
- `-ProjectPath` — путь к проекту (.csproj или .sln)
- `-Version` — версия пакета (по умолчанию latest)
- `-Source` — источник пакетов (по умолчанию nuget.org)

**Что делает:**
- Добавляет PackageReference в проект
- Восстанавливает пакеты
- Проверяет корректность установки

#### install-nuget-package-locally.ps1

Локальная установка пакета:

```powershell
.\scripts\install-nuget-package-locally.ps1 -PackagePath .\releases\v0.1.3\packages
```

**Параметры:**
- `-PackagePath` — путь к директории с пакетами
- `-SourcePath` — путь к локальному source (по умолчанию .\packages)

**Что делает:**
- Копирует пакеты в локальный source
- Регистрирует локальный source
- Очищает кэш NuGet

## Использование

### Публикация на nuget.org

1. **Получите API ключ:**
   - Зайдите на https://www.nuget.org/account/apikeys
   - Создайте новый ключ с правами на публикацию

2. **Опубликуйте пакет:**
   ```powershell
   .\scripts\publish-nuget.ps1 -ApiKey "your-api-key"
   ```

3. **Проверьте публикацию:**
   - Пойдите на https://www.nuget.org/packages/RagServer.Client
   - Убедитесь, что версия появилась

### Установка из nuget.org

```powershell
# Установка в проект
.\scripts\install-nuget-package.ps1 -ProjectPath .\MyApp\MyApp.csproj

# Установка конкретной версии
.\scripts\install-nuget-package.ps1 -ProjectPath .\MyApp\MyApp.csproj -Version 0.1.3
```

### Локальная установка

```powershell
# Установка локальных пакетов
.\scripts\install-nuget-package-locally.ps1 -PackagePath .\releases\v0.1.3\packages

# Использование в проекте
dotnet add package RagServer.Client --source LocalPackages
```

## Структура NuGet пакета

Пакет RagServer.Client включает:

- **RagServer.Client.dll** — основная библиотека
- **RagServer.Client.xml** — XML документация
- **RagServer.Client.pdb** — символы отладки (в .snupkg)

## Зависимости

Пакет зависит от:
- **System.Text.Json** — для JSON сериализации
- **.NET Standard 2.0** — для максимальной совместимости

## Совместимость

- **.NET Standard 2.0** — .NET Core 2.0+, .NET Framework 4.6.1+, Xamarin, Unity
- **.NET 10** — полная поддержка

## Примеры использования

### Базовое использование

```csharp
using RagServer.Client;

// Создание клиента
using var client = new RagClient("http://localhost:5000");

// Поиск
var results = await client.SearchAsync("query");

// Индексация
await client.IndexAsync("/path/to/document.md");
```

### Dependency Injection

```csharp
services.AddRagClient(options =>
{
    options.ServerUrl = "http://localhost:5000";
});
```

## Troubleshooting

### Пакет не найден

```powershell
# Очистите кэш NuGet
dotnet nuget locals all --clear

# Восстановите пакеты
dotnet restore
```

### Ошибка аутентификации

```powershell
# Проверьте API ключ
# Убедитесь, что ключ имеет права на публикацию
```

### Конфликт версий

```powershell
# Проверьте установленные версии
dotnet list package

# Обновите пакет
dotnet add package RagServer.Client --version 0.1.3
```

## Лицензия

MIT License
