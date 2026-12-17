#!/usr/bin/env bash
set -euo pipefail

# Скрипт проверки настройки PostgreSQL для RAG MCP Server
# Использование: ./check-postgresql.sh

echo "=== Проверка PostgreSQL для RAG MCP Server ==="
echo ""

# Использование переменных окружения
PGHOST="${PGHOST:-localhost}"
PGPORT="${PGPORT:-5432}"
PGUSER="${PGUSER:-postgres}"
PGPASSWORD="${PGPASSWORD:-}"
RAG_PG_DATABASE="${RAG_PG_DATABASE:-vectors}"

CONNECTION_STRING="host=$PGHOST port=$PGPORT dbname=$RAG_PG_DATABASE user=$PGUSER"

echo "Строка подключения: $CONNECTION_STRING"
echo ""

# Счётчики проверок
TOTAL_CHECKS=0
PASSED_CHECKS=0

# Проверка подключения
echo "Проверка подключения..."
TOTAL_CHECKS=$((TOTAL_CHECKS + 1))

if PGPASSWORD="$PGPASSWORD" psql "$CONNECTION_STRING" -c "SELECT version();" &> /dev/null; then
    echo "✓ Подключение успешно"
    PASSED_CHECKS=$((PASSED_CHECKS + 1))
else
    echo "✗ Ошибка подключения"
fi

# Проверка pgvector
echo ""
echo "Проверка расширения pgvector..."
TOTAL_CHECKS=$((TOTAL_CHECKS + 1))

VECTOR_VERSION=$(PGPASSWORD="$PGPASSWORD" psql "$CONNECTION_STRING" -t -c "SELECT extversion FROM pg_extension WHERE extname = 'vector';" 2>/dev/null | tr -d ' ')

if [[ -n "$VECTOR_VERSION" ]]; then
    echo "✓ pgvector установлен, версия: $VECTOR_VERSION"
    PASSED_CHECKS=$((PASSED_CHECKS + 1))
else
    echo "✗ pgvector не найден"
    echo "  Выполните: CREATE EXTENSION vector;"
fi

# Проверка таблиц
echo ""
echo "Проверка таблиц..."
TOTAL_CHECKS=$((TOTAL_CHECKS + 1))

TABLES=$(PGPASSWORD="$PGPASSWORD" psql "$CONNECTION_STRING" -t -c "SELECT tablename FROM pg_tables WHERE schemaname = 'public' ORDER BY tablename;" 2>/dev/null | tr -d ' ' | grep -v '^$' || true)

if [[ -n "$TABLES" ]]; then
    TABLE_COUNT=$(echo "$TABLES" | wc -l)
    echo "✓ Найдены таблицы: $TABLE_COUNT шт."
    echo "  $TABLES"
    PASSED_CHECKS=$((PASSED_CHECKS + 1))
else
    echo "⚠ Таблицы не найдены (возможно, база пуста)"
fi

# Проверка индексов
echo ""
echo "Проверка индексов..."
TOTAL_CHECKS=$((TOTAL_CHECKS + 1))

INDEXES=$(PGPASSWORD="$PGPASSWORD" psql "$CONNECTION_STRING" -t -c "SELECT indexname FROM pg_indexes WHERE schemaname = 'public' ORDER BY indexname;" 2>/dev/null | tr -d ' ' | grep -v '^$' || true)

if [[ -n "$INDEXES" ]]; then
    INDEX_COUNT=$(echo "$INDEXES" | wc -l)
    echo "✓ Найдены индексы: $INDEX_COUNT шт."
    
    # Проверка конкретных индексов
    if echo "$INDEXES" | grep -q "hnsw"; then
        echo "  ✓ HNSW индекс найден"
    fi
    
    if echo "$INDEXES" | grep -q "gin\|fts"; then
        echo "  ✓ GIN индекс найден"
    fi
    
    PASSED_CHECKS=$((PASSED_CHECKS + 1))
else
    echo "⚠ Индексы не найдены"
fi

# Проверка данных
echo ""
echo "Проверка данных..."
TOTAL_CHECKS=$((TOTAL_CHECKS + 1))

DOC_COUNT=$(PGPASSWORD="$PGPASSWORD" psql "$CONNECTION_STRING" -t -c "SELECT COUNT(*) FROM documents;" 2>/dev/null | tr -d ' ' || echo "0")
CHUNK_COUNT=$(PGPASSWORD="$PGPASSWORD" psql "$CONNECTION_STRING" -t -c "SELECT COUNT(*) FROM chunks;" 2>/dev/null | tr -d ' ' || echo "0")

echo "✓ Documents: $DOC_COUNT"
echo "✓ Chunks: $CHUNK_COUNT"

if [[ "$DOC_COUNT" -gt 0 ]] || [[ "$CHUNK_COUNT" -gt 0 ]]; then
    PASSED_CHECKS=$((PASSED_CHECKS + 1))
fi

# Итоговая сводка
echo ""
echo "=== Сводка проверки ==="

if [[ $PASSED_CHECKS -eq $TOTAL_CHECKS ]]; then
    echo "✓ Все проверки пройдены"
elif [[ $PASSED_CHECKS -ge $((TOTAL_CHECKS / 2)) ]]; then
    echo "⚠ Некоторые проверки не пройдены"
else
    echo "✗ Критические проверки не пройдены"
fi

echo ""
echo "Детали:"
echo "  Подключение: $([[ $PASSED_CHECKS -ge 1 ]] && echo '✓' || echo '✗')"
echo "  pgvector: $([[ -n "$VECTOR_VERSION" ]] && echo '✓' || echo '✗')"
echo "  Таблицы: $([[ -n "$TABLES" ]] && echo '✓' || echo '⚠')"
echo "  Индексы: $([[ -n "$INDEXES" ]] && echo '✓' || echo '⚠')"
echo "  Данные: $([[ "$DOC_COUNT" -gt 0 ]] || [[ "$CHUNK_COUNT" -gt 0 ]] && echo '✓' || echo '⚠')"
