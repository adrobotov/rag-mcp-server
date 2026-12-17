#!/usr/bin/env bash
set -euo pipefail

# Скрипт запуска RAG MCP Server
# Использование: ./start-server.sh [опции]

# Значения по умолчанию
PORT=5000
ENVIRONMENT="Development"
VERBOSE=false

# Обработка аргументов
while [[ $# -gt 0 ]]; do
    case $1 in
        --port)
            PORT="$2"
            shift 2
            ;;
        --environment)
            ENVIRONMENT="$2"
            shift 2
            ;;
        --verbose)
            VERBOSE=true
            shift
            ;;
        --help)
            echo "Использование: $0 [опции]"
            echo ""
            echo "Опции:"
            echo "  --port PORT           Порт для запуска (по умолчанию: 5000)"
            echo "  --environment ENV     Окружение (Development/Production)"
            echo "  --verbose             Подробный вывод логов"
            echo "  --help                Показать эту справку"
            exit 0
            ;;
        *)
            echo "Неизвестная опция: $1"
            exit 1
            ;;
    esac
done

echo "=== Запуск RAG MCP Server ==="
echo "Порт: $PORT"
echo "Окружение: $ENVIRONMENT"
echo ""

# Установка переменных окружения
export ASPNETCORE_ENVIRONMENT="$ENVIRONMENT"
export ASPNETCORE_URLS="http://localhost:$PORT"

# Проверка зависимостей
echo "Проверка зависимостей..."

# Проверка PostgreSQL
if [[ -z "${RAG_PG_CONNECTION:-}" ]]; then
    PGHOST="${PGHOST:-localhost}"
    PGPORT="${PGPORT:-5432}"
    PGUSER="${PGUSER:-postgres}"
    RAG_PG_DATABASE="${RAG_PG_DATABASE:-vectors}"
    
    export RAG_PG_CONNECTION="Host=$PGHOST;Port=$PGPORT;Database=$RAG_PG_DATABASE;Username=$PGUSER;Password=${PGPASSWORD:-}"
fi
echo "✓ PostgreSQL: настроен"

# Проверка Ollama
OLLAMA_URL="${RAG_OLLAMA_URL:-http://127.0.0.1:11434}"
export RAG_OLLAMA_URL="$OLLAMA_URL"

if curl -s "$OLLAMA_URL/api/tags" > /dev/null 2>&1; then
    echo "✓ Ollama: доступен"
else
    echo "✗ Ollama: недоступен"
    echo "  Убедитесь, что Ollama запущен: ollama serve"
fi

# Запуск сервера
echo ""
echo "Запуск сервера на порту $PORT..."
echo ""

if [[ "$VERBOSE" == true ]]; then
    VERBOSITY_FLAG="--verbosity detailed"
else
    VERBOSITY_FLAG="--verbosity normal"
fi

# Запуск через dotnet run
dotnet run --project MCPserver -- $VERBOSITY_FLAG

echo ""
echo "Сервер остановлен"
