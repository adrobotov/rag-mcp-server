# Скрипты для настройки PostgreSQL

## Обзор

Этот каталог содержит скрипты для настройки и проверки PostgreSQL для RAG MCP Server.

## Скрипты настройки

### setup-postgresql.ps1 (Windows)

Автоматическая настройка PostgreSQL:

```powershell
.\scripts\setup-postgresql.ps1 -SuperPassword "yourpass" -AppPassword "apppass"
```

**Параметры:**
- `-Host` — хост PostgreSQL (по умолчанию localhost)
- `-Port` — порт PostgreSQL (по умолчанию 5432)
- `-SuperUser` — суперпользователь (по умолчанию postgres)
- `-SuperPassword` — пароль суперпользователя
- `-DatabaseName` — имя базы данных (по умолчанию vectors)
- `-AppUser` — пользователь приложения (по умолчанию ragapp)
- `-AppPassword` — пароль приложения (генерируется автоматически)

**Что делает:**
- Проверяет подключение к PostgreSQL
- Создаёт базу данных
- Включает расширение pgvector
- Создаёт пользователя приложения
- Настраивает права доступа
- Создаёт конфигурационный файл
- Проверяет подключение

### setup-postgresql.sh (Linux/macOS)

Автоматическая настройка PostgreSQL:

```bash
./scripts/setup-postgresql.sh --super-password yourpass --app-password apppass
```

**Параметры:**
- `--host` — хост PostgreSQL (по умолчанию localhost)
- `--port` — порт PostgreSQL (по умолчанию 5432)
- `--super-user` — суперпользователь (по умолчанию postgres)
- `--super-password` — пароль суперпользователя
- `--database` — имя базы данных (по умолчанию vectors)
- `--app-user` — пользователь приложения (по умолчанию ragapp)
- `--app-password` — пароль приложения (генерируется автоматически)

**Что делает:**
- Проверяет подключение к PostgreSQL
- Создаёт базу данных
- Включает расширение pgvector
- Создаёт пользователя приложения
- Настраивает права доступа
- Создаёт конфигурационный файл
- Проверяет подключение

## Скрипты проверки

### check-postgresql.ps1 (Windows)

Проверка настройки PostgreSQL:

```powershell
.\scripts\check-postgresql.ps1
```

**Проверяет:**
- Подключение к PostgreSQL
- Наличие расширения pgvector
- Наличие таблиц (documents, chunks, rag_meta)
- Наличие индексов (HNSW, GIN)
- Наличие данных

### check-postgresql.sh (Linux/macOS)

Проверка настройки PostgreSQL:

```bash
./scripts/check-postgresql.sh
```

**Проверяет:**
- Подключение к PostgreSQL
- Наличие расширения pgvector
- Наличие таблиц (documents, chunks, rag_meta)
- Наличие индексов (HNSW, GIN)
- Наличие данных

## Использование

### Автоматическая настройка

#### Windows

```powershell
# С указанными паролями
.\scripts\setup-postgresql.ps1 -SuperPassword "superpass" -AppPassword "apppass"

# С генерацией пароля приложения
.\scripts\setup-postgresql.ps1 -SuperPassword "superpass"

# С настройкой подключения
.\scripts\setup-postgresql.ps1 -Host "db.example.com" -Port 5432 -SuperPassword "superpass"
```

#### Linux/macOS

```bash
# С указанными паролями
./scripts/setup-postgresql.sh --super-password superpass --app-password apppass

# С генерацией пароля приложения
./scripts/setup-postgresql.sh --super-password superpass

# С настройкой подключения
./scripts/setup-postgresql.sh --host db.example.com --port 5432 --super-password superpass
```

### Проверка настройки

#### Windows

```powershell
.\scripts\check-postgresql.ps1
```

#### Linux/macOS

```bash
./scripts/check-postgresql.sh
```

## Результат настройки

После выполнения скриптов создаётся файл конфигурации:

**Windows:** `postgresql-config.env`
**Linux/macOS:** `postgresql-config.env`

Содержание:
```env
PGHOST=localhost
PGPORT=5432
PGUSER=ragapp
PGPASSWORD=generated_password
RAG_PG_DATABASE=vectors

# Полная строка подключения
RAG_PG_CONNECTION=Host=localhost;Port=5432;Database=vectors;Username=ragapp;Password=generated_password
```

## Требования

- PostgreSQL 14+ 
- Расширение pgvector
- Клиент psql в PATH

## Установка pgvector

### Windows

```powershell
# Если pgvector не установлен, следуйте инструкциям:
# https://github.com/pgvector/pgvector#installation
```

### Linux/macOS

```bash
# Ubuntu/Debian
sudo apt-get install postgresql-14-pgvector

# macOS (Homebrew)
brew install pgvector

# Или соберите из исходников
git clone --branch v0.8.7 https://github.com/pgvector/pgvector.git
cd pgvector
make
make install
```

## Troubleshooting

### Ошибка подключения

```bash
# Проверьте, что PostgreSQL запущен
# Windows: Get-Service postgresql*
# Linux: systemctl status postgresql
```

### pgvector не найден

```sql
-- Выполните в PostgreSQL:
CREATE EXTENSION vector;
```

### Ошибка прав доступа

```sql
-- Выполните как суперпользователь:
GRANT ALL PRIVILEGES ON DATABASE vectors TO ragapp;
GRANT CREATE ON SCHEMA public TO ragapp;
```

## Лицензия

MIT License
