#!/usr/bin/env bash
set -euo pipefail

# Скрипт проверки зависимостей RAG MCP Server
# Использование: ./check-dependencies.sh

echo "=== Проверка зависимостей RAG MCP Server ==="
echo ""

ALL_CHECKED=true

# Проверка .NET SDK
echo "Проверка .NET SDK..."
if command -v dotnet &> /dev/null; then
    DOTNET_VERSION=$(dotnet --version)
    echo "✓ .NET SDK: $DOTNET_VERSION"
    
    # Проверка версии (требуется 10.0 или выше)
    MAJOR_VERSION=$(echo "$DOTNET_VERSION" | cut -d. -f1)
    if [[ $MAJOR_VERSION -lt 10 ]]; then
        echo "⚠ Предупреждение: требуется .NET 10 SDK или выше"
    fi
else
    echo "✗ .NET SDK: не найден"
    echo "  Установите .NET 10 SDK: https://dotnet.microsoft.com/download"
    ALL_CHECKED=false
fi

# Проверка PostgreSQL
echo ""
echo "Проверка PostgreSQL..."
PGHOST="${PGHOST:-localhost}"
PGPORT="${PGPORT:-5432}"
PGUSER="${PGUSER:-postgres}"

if command -v psql &> /dev/null; then
    if PGPASSWORD="${PGPASSWORD:-}" psql -h "$PGHOST" -p "$PGPORT" -U "$PGUSER" -d postgres -c "SELECT 1" &> /dev/null; then
        echo "✓ PostgreSQL: доступен ($PGHOST:$PGPORT)"
    else
        echo "✗ PostgreSQL: недоступен"
        echo "  Убедитесь, что PostgreSQL запущен и доступен"
        ALL_CHECKED=false
    fi
else
    echo "⚠ PostgreSQL: psql не найден, пропущена проверка"
fi

# Проверка pgvector
echo ""
echo "Проверка pgvector..."
if command -v psql &> /dev/null && [[ $ALL_CHECKED == true ]]; then
    VECTOR_EXISTS=$(PGPASSWORD="${PGPASSWORD:-}" psql -h "$PGHOST" -p "$PGPORT" -U "$PGUSER" -d postgres -t -c "SELECT COUNT(*) FROM pg_extension WHERE extname = 'vector';" 2>/dev/null | tr -d ' ')
    
    if [[ "$VECTOR_EXISTS" -gt 0 ]]; then
        echo "✓ pgvector: установлено"
    else
        echo "⚠ pgvector: не установлено"
        echo "  Выполните: CREATE EXTENSION vector;"
    fi
else
    echo "⚠ pgvector: пропущена проверка"
fi

# Проверка Ollama
echo ""
echo "Проверка Ollama..."
OLLAMA_URL="${RAG_OLLAMA_URL:-http://127.0.0.1:11434}"

if command -v curl &> /dev/null; then
    if curl -s "$OLLAMA_URL/api/tags" &> /dev/null; then
        echo "✓ Ollama: доступен ($OLLAMA_URL)"
        
        # Проверка наличия модели эмбеддингов
        EMBEDDING_MODEL="${RAG_EMBEDDING_MODEL:-nomic-embed-text}"
        
        MODELS=$(curl -s "$OLLAMA_URL/api/tags" | grep -o "\"name\":\"[^\"]*$EMBEDDING_MODEL[^\"]*\"" || true)
        if [[ -n "$MODELS" ]]; then
            echo "✓ Модель эмбеддингов: $EMBEDDING_MODEL доступна"
        else
            echo "⚠ Модель эмбеддингов: $EMBEDDING_MODEL не найдена"
            echo "  Загрузите модель: ollama pull $EMBEDDING_MODEL"
        fi
    else
        echo "✗ Ollama: недоступен"
        echo "  Убедитесь, что Ollama запущен: ollama serve"
        ALL_CHECKED=false
    fi
else
    echo "⚠ Ollama: curl не найден, пропущена проверка"
fi

# Проверка Docker (опционально)
echo ""
echo "Проверка Docker..."
if command -v docker &> /dev/null; then
    DOCKER_VERSION=$(docker --version)
    echo "✓ Docker: $DOCKER_VERSION"
else
    echo "⚠ Docker: не найден (опционально)"
    echo "  Docker требуется только для интеграционных тестов"
fi

# Итоговая проверка
echo ""
echo "=== Итоги проверки ==="

if [[ $ALL_CHECKED == true ]]; then
    echo "✓ Все обязательные зависимости установлены"
    echo ""
    echo "Следующие шаги:"
    echo "  1. Настройте конфигурацию: ./scripts/configure-server.sh"
    echo "  2. Запустите сервер: ./scripts/start-server.sh"
else
    echo "✗ Не все зависимости установлены"
    echo ""
    echo "Установите недостающие зависимости и повторите проверку"
fi
