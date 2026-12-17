# Вклад в развитие RAG MCP Server

## Начало работы

### Требования
- .NET 10 SDK
- Docker (для интеграционных тестов)
- PostgreSQL с расширением pgvector (или используйте Docker Compose)
- Ollama с моделью эмбеддингов (например, `nomic-embed-text`)

### Настройка

```bash
git clone https://github.com/adrobotov/rag-mcp-server.git
cd rag-mcp-server
dotnet restore
dotnet build
```

### Запуск тестов

```bash
# Все тесты (требуется Docker для интеграционных тестов)
dotnet test RagServer.slnx

# Только модульные тесты (Docker не требуется)
dotnet test RagServer.slnx --filter "FullyQualifiedName!~Integration&FullyQualifiedName!~Docker"
```

### Среда разработки

```bash
# Запустить PostgreSQL + pgvector + Ollama
docker compose up -d

# Запустить сервер
dotnet run

# Проверить состояние
dotnet run -- --health
```

## Стиль кода

- Включены nullable reference types — избегайте подавления через `!` где возможно
- Используйте `sealed` классы по умолчанию, если не нужно наследование
- Предпочитайте `record` типы для объектов передачи данных
- Асинхронный код везде — не используйте `.Result` или `.Wait()`
- Имена переменных окружения: префикс `RAG_*` для настроек приложения, стандартные `PG*` для PostgreSQL

## Архитектура

### Основные компоненты

- **Core** — основная библиотека с логикой RAG
- **MCPserver** — MCP сервер для работы через stdio
- **Web** — REST API интерфейс
- **Cli** — командная строка для управления
- **Client** — клиентская библиотека .NET
- **Tests** — модульные и интеграционные тесты

### Принципы

1. **Разделение ответственности** — каждый проект имеет чёткую ответственность
2. **Тестируемость** — весь код покрыт тестами
3. **Документация** — каждый публичный API задокументирован
4. **Совместимость** — поддержка всех основных платформ

## Процесс вкладa

### 1. Форк и клонирование

```bash
# Форknite репозиторий на GitHub, затем:
git clone https://github.com/YOUR_USERNAME/rag-mcp-server.git
cd rag-mcp-server
git remote add upstream https://github.com/adrobotov/rag-mcp-server.git
```

### 2. Создание ветки

```bash
git checkout -b feature/your-feature-name
# или
git checkout -b fix/your-bug-fix
```

### 3. Внесение изменений

- Пишите код в соответствии со стилевым руководством
- Добавляйте тесты для новой функциональности
- Обновляйте документацию
- Убедитесь, что все тесты проходят

### 4. Коммит

```bash
git add .
git commit -m "feat: add new feature

Detailed description of changes

- Change 1
- Change 2
- Change 3"
```

### 5. Push и Pull Request

```bash
git push origin feature/your-feature-name
```

Затем создайте Pull Request через интерфейс GitHub.

## Требования к Pull Request

- ✅ Все тесты проходят
- ✅ Код соответствует стилевому руководству
- ✅ Добавлены тесты для новой функциональности
- ✅ Обновлена документация
- ✅ Описание изменений понятное и полное

## Тестирование

### Модульные тесты

```bash
dotnet test Tests/RagServer.Tests.csproj
```

### Интеграционные тесты

```bash
# Требуется Docker
dotnet test Tests/RagServer.Tests.csproj --filter "FullyQualifiedName~Integration"
```

### Покрытие тестами

```bash
dotnet test /p:CollectCoverage=true /p:CoverletOutputFormat=opencover
```

## Документация

- Обновляйте README.md при добавлении новой функциональности
- Добавляйте примеры использования
- Документируйте публичные API через XML комментарии
- Создавайте документацию в директории docs/

## Стиль коммитов

Используйте префиксы conventional commits:

- `feat:` — новая функциональность
- `fix:` — исправление ошибки
- `docs:` — изменения в документации
- `style:` — изменения стиля кода
- `refactor:` — рефакторинг кода
- `test:` — добавление тестов
- `chore:` — обновления сборки и инструментов

## Сообщество

- respectful communication
- helpful feedback
- constructive criticism
- welcome to all skill levels

## Лицензия

Внося вклад в проект, вы соглашаетесь с тем, что ваши вклад will be licensed under MIT License.

---

Спасибо за вклад в развитие проекта! 🎉
