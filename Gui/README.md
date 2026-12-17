# RAG MCP Server - GUI Client

Cross-platform GUI клиент для RAG MCP Server, построенный на Avalonia 12.2.2.

## Обзор

GUI предоставляет графический интерфейс для взаимодействия с RAG MCP Server через Web API.

## Возможности

- **Подключение к серверу**: Настройка URL и подключение к серверу
- **Поиск**: Гибридный поиск с фильтрацией по тегу и префиксу пути
- **Управление документами**: Просмотр, индексация, удаление, очистка
- **Сохранение настроек**: Автоматическое сохранение между сессиями
- **Кроссплатформенность**: Работает на Windows, Linux, macOS (x64 и ARM64)

## Архитектура

```
Gui/
├── Program.cs                 # Точка входа
├── App.axaml                  # Определение приложения
├── App.axaml.cs               # Логика приложения
├── MainWindow.axaml           # Главное окно
├── MainWindow.axaml.cs        # Логика окна
├── ViewModels/
│   ├── MainViewModel.cs       # Главная ViewModel
│   └── ResultItems.cs         # Модели для отображения
├── Services/
│   └── SettingsStore.cs       # Хранилище настроек
└── RagServer.Gui.csproj       # Файл проекта
```

## Технологии

- **Avalonia 12.2.2** — cross-platform UI framework
- **CommunityToolkit.Mvvm 8.4.2** — MVVM библиотека
- **.NET 10** — runtime
- **RagServer.Client** — клиентская библиотека для подключения к серверу

## Сборка

### Все платформы

```powershell
.\test-and-build.ps1 -Version 0.1.3 -Action Build
```

### Отдельная платформа

```powershell
# Windows x64
dotnet publish Gui/RagServer.Gui.csproj -c Release -r win-x64 --self-contained

# Linux x64
dotnet publish Gui/RagServer.Gui.csproj -c Release -r linux-x64 --self-contained

# macOS ARM64
dotnet publish Gui/RagServer.Gui.csproj -c Release -r osx-arm64 --self-contained
```

## Использование

### Запуск

После сборки запустите исполняемый файл:

**Windows:**
```powershell
.\RagServer.Gui.exe
```

**Linux/macOS:**
```bash
./RagServer.Gui
```

### Подключение к серверу

1. Введите URL сервера (по умолчанию `http://localhost:5000`)
2. Нажмите "Connect"
3. Если подключение успешно, статус изменится на "Connected"

### Поиск

1. Введите поисковый запрос
2. Настройте лимит результатов (1-100)
3. Опционально укажите фильтры (tag, pathPrefix)
4. Нажмите "Search" или Enter

### Управление документами

- **Refresh**: Обновить список документов
- **Index Current Dir**: Проиндексировать текущую директорию
- **Delete Selected**: Удалить выбранный документ
- **Prune Missing**: Удалить записи о несуществующих файлах

## Настройки

Настройки сохраняются в:

**Windows:** `%LOCALAPPDATA%\RagServerGui\settings.json`
**Linux/macOS:** `~/.local/share/RagServerGui/settings.json`

Содержание:
```json
{
  "ServerUrl": "http://localhost:5000",
  "LastQuery": "поисковый запрос",
  "SearchLimit": 8
}
```

## Скриншоты

GUI состоит из трёх панелей:

1. **Левая панель**: Поиск (запрос, лимит, фильтры, результаты)
2. **Центральная панель**: Содержимое выбранного результата
3. **Правая панель**: Список документов и управление ими

Вверху — панель подключения к серверу.
Внизу — строка состояния.

## Разработка

### Структура MVVM

- **Model**: `RagServer.Client` (подключается к Web API)
- **ViewModel**: `MainViewModel` (ObservableObject из CommunityToolkit.Mvvm)
- **View**: `MainWindow.axaml` (Avalonia XAML)

### Команды

Используются `AsyncRelayCommand` и `RelayCommand` из CommunityToolkit.Mvvm:

- `ConnectCommand` — подключение к серверу
- `DisconnectCommand` — отключение
- `SearchCommand` — поиск
- `RefreshDocumentsCommand` — обновление списка
- `IndexPathCommand` — индексация
- `DeleteDocumentCommand` — удаление
- `PruneMissingCommand` — очистка
- `CancelCommand` — отмена

### Binding

Используются стандартные binding'и Avalonia:

```xml
<TextBox Text="{Binding SearchQuery}" />
<Button Command="{Binding SearchCommand}" />
<ListBox ItemsSource="{Binding SearchResults}" />
```

## Лицензия

MIT License
