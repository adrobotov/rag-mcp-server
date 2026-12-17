#!/usr/bin/env bash
set -euo pipefail

# Скрипт настройки PostgreSQL для RAG MCP Server
# Использование: ./setup-postgresql.sh [опции]

# Значения по умолчанию
PG_HOST="localhost"
PG_PORT="5432"
PG_SUPER_USER="postgres"
PG_SUPER_PASSWORD=""
DATABASE_NAME="vectors"
APP_USER="ragapp"
APP_PASSWORD=""

# Обработка аргументов
while [[ $# -gt 0 ]]; do
    case $1 in
        --host)
            PG_HOST="$2"
            shift 2
            ;;
        --port)
            PG_PORT="$2"
            shift 2
            ;;
        --super-user)
            PG_SUPER_USER="$2"
            shift 2
            ;;
        --super-password)
            PG_SUPER_PASSWORD="$2"
            shift 2
            ;;
        --database)
            DATABASE_NAME="$2"
            shift 2
            ;;
        --app-user)
            APP_USER="$2"
            shift 2
            ;;
        --app-password)
            APP_PASSWORD="$2"
            shift 2
            ;;
        --help)
            echo "Использование: $0 [опции]"
            echo ""
            echo "Опции:"
            echo "  --host HOST              Хост PostgreSQL (по умолчанию: localhost)"
            echo "  --port PORT              Порт PostgreSQL (по умолчанию: 5432)"
            echo "  --super-user USER        Суперпользователь (по умолчанию: postgres)"
            echo "  --super-password PASS    Пароль суперпользователя"
            echo "  --database NAME          Имя базы данных (по умолчанию: vectors)"
            echo "  --app-user USER          Пользователь приложения (по умолчанию: ragapp)"
            echo "  --app-password PASS      Пароль приложения (генерируется автоматически)"
            echo "  --help                   Показать эту справку"
            exit 0
            ;;
        *)
            echo "Неизвестная опция: $1"
            exit 1
            ;;
    esac
done

echo "=== Настройка PostgreSQL для RAG MCP Server ==="
echo "Хост: $PG_HOST"
echo "Порт: $PG_PORT"
echo "База данных: $DATABASE_NAME"
echo ""

# Генерация пароля, если не указан
if [[ -z "$APP_PASSWORD" ]]; then
    APP_PASSWORD=$(openssl rand -base64 16 2>/dev/null || head -c 16 /dev/urandom | base64)
    echo "Сгенерирован пароль для приложения: $APP_PASSWORD"
    echo "  Сохраните его в Безопасном месте!"
fi

# Проверка доступности PostgreSQL
echo "Проверка подключения к PostgreSQL..."

export PGPASSWORD="$PG_SUPER_PASSWORD"

if ! command -v psql &> /dev/null; then
    echo "✗ psql не найден в PATH"
    echo "  Установите клиент PostgreSQL"
    exit 1
fi

# Проверка подключения
if PGPASSWORD="$PG_SUPER_PASSWORD" psql -h "$PG_HOST" -p "$PG_PORT" -U "$PG_SUPER_USER" -d postgres -c "SELECT version();" &> /dev/null; then
    echo "✓ PostgreSQL доступен"
else
    echo "✗ Не удалось подключиться к PostgreSQL"
    exit 1
fi

# Создание базы данных
echo ""
echo "Настройка базы данных '$DATABASE_NAME'..."

DB_EXISTS=$(PGPASSWORD="$PG_SUPER_PASSWORD" psql -h "$PG_HOST" -p "$PG_PORT" -U "$PG_SUPER_USER" -d postgres -t -c "SELECT 1 FROM pg_database WHERE datname = '$DATABASE_NAME';" 2>/dev/null | tr -d ' ')

if [[ "$DB_EXISTS" != "1" ]]; then
    PGPASSWORD="$PG_SUPER_PASSWORD" psql -h "$PG_HOST" -p "$PG_PORT" -U "$PG_SUPER_USER" -d postgres -c "CREATE DATABASE $DATABASE_NAME;" > /dev/null
    echo "✓ База данных создана: $DATABASE_NAME"
else
    echo "✓ База данных уже существует: $DATABASE_NAME"
fi

# Включение расширения pgvector
echo ""
echo "Включение расширения pgvector..."

if PGPASSWORD="$PG_SUPER_PASSWORD" psql -h "$PG_HOST" -p "$PG_PORT" -U "$PG_SUPER_USER" -d "$DATABASE_NAME" -c "CREATE EXTENSION IF NOT EXISTS vector;" > /dev/null 2>&1; then
    echo "✓ Расширение pgvector включено"
else
    echo "✗ Ошибка включения pgvector"
    echo "  Убедитесь, что pgvector установлен в PostgreSQL"
    echo "  Инструкции: https://github.com/pgvector/pgvector#installation"
    exit 1
fi

# Создание пользователя приложения
echo ""
echo "Настройка пользователя приложения '$APP_USER'..."

USER_EXISTS=$(PGPASSWORD="$PG_SUPER_PASSWORD" psql -h "$PG_HOST" -p "$PG_PORT" -U "$PG_SUPER_USER" -d postgres -t -c "SELECT 1 FROM pg_roles WHERE rolname = '$APP_USER';" 2>/dev/null | tr -d ' ')

if [[ "$USER_EXISTS" != "1" ]]; then
    PGPASSWORD="$PG_SUPER_PASSWORD" psql -h "$PG_HOST" -p "$PG_PORT" -U "$PG_SUPER_USER" -d postgres -c "CREATE USER $APP_USER WITH PASSWORD '$APP_PASSWORD';" > /dev/null
    echo "✓ Пользователь создан: $APP_USER"
else
    echo "✓ Пользователь уже существует: $APP_USER"
    PGPASSWORD="$PG_SUPER_PASSWORD" psql -h "$PG_HOST" -p "$PG_PORT" -U "$PG_SUPER_USER" -d postgres -c "ALTER USER $APP_USER WITH PASSWORD '$APP_PASSWORD';" > /dev/null
    echo "✓ Пароль обновлён"
fi

# Настройка прав доступа
echo ""
echo "Настройка прав доступа..."

PGPASSWORD="$PG_SUPER_PASSWORD" psql -h "$PG_HOST" -p "$PG_PORT" -U "$PG_SUPER_USER" -d postgres -c "GRANT ALL PRIVILEGES ON DATABASE $DATABASE_NAME TO $APP_USER;" > /dev/null
PGPASSWORD="$PG_SUPER_PASSWORD" psql -h "$PG_HOST" -p "$PG_PORT" -U "$PG_SUPER_USER" -d postgres -c "GRANT CREATE ON SCHEMA public TO $APP_USER;" > /dev/null
PGPASSWORD="$PG_SUPER_PASSWORD" psql -h "$PG_HOST" -p "$PG_PORT" -U "$PG_SUPER_USER" -d postgres -c "ALTER DATABASE $DATABASE_NAME OWNER TO $APP_USER;" > /dev/null

echo "✓ Права доступа настроены"

# Создание конфигурационного файла
echo ""
echo "Создание конфигурационного файла..."

cat > postgresql-config.env << EOF
# Конфигурация PostgreSQL для RAG MCP Server
# Создано: $(date -u +"%Y-%m-%d %H:%M:%S")

PGHOST=$PG_HOST
PGPORT=$PG_PORT
PGUSER=$APP_USER
PGPASSWORD=$APP_PASSWORD
RAG_PG_DATABASE=$DATABASE_NAME

# Полная строка подключения
RAG_PG_CONNECTION=Host=$PG_HOST;Port=$PG_PORT;Database=$DATABASE_NAME;Username=$APP_USER;Password=$APP_PASSWORD
EOF

chmod 600 postgresql-config.env
echo "✓ Конфигурация сохранена: postgresql-config.env"

# Тестовое подключение
echo ""
echo "Тестовое подключение..."

if PGPASSWORD="$APP_PASSWORD" psql "host=$PG_HOST port=$PG_PORT dbname=$DATABASE_NAME user=$APP_USER" -c "SELECT 1;" &> /dev/null; then
    echo "✓ Подключение работает"
else
    echo "⚠ Не удалось проверить подключение автоматически"
fi

# Проверка pgvector
echo ""
echo "Проверка pgvector..."

VECTOR_VERSION=$(PGPASSWORD="$APP_PASSWORD" psql "host=$PG_HOST port=$PG_PORT dbname=$DATABASE_NAME user=$APP_USER" -t -c "SELECT extversion FROM pg_extension WHERE extname = 'vector';" 2>/dev/null | tr -d ' ')

if [[ -n "$VECTOR_VERSION" ]]; then
    echo "✓ pgvector установлен, версия: $VECTOR_VERSION"
else
    echo "⚠ pgvector не найден"
fi

# Итоговая сводка
echo ""
echo "=== Настройка завершена ==="
echo ""
echo "Параметры подключения:"
echo "  Хост: $PG_HOST"
echo "  Порт: $PG_PORT"
echo "  База данных: $DATABASE_NAME"
echo "  Пользователь: $APP_USER"
echo "  Пароль: $APP_PASSWORD"
echo ""
echo "Строка подключения:"
echo "  Host=$PG_HOST;Port=$PG_PORT;Database=$DATABASE_NAME;Username=$APP_USER;Password=$APP_PASSWORD"
echo ""
echo "Конфигурация сохранена в: postgresql-config.env"
echo ""
echo "Для применения конфигурации:"
echo "  Linux/macOS: source postgresql-config.env"
echo "  Windows: .\\scripts\\setup-environment.ps1"
