#!/usr/bin/env bash
set -euo pipefail

# Скрипт интерактивной настройки RAG MCP Server
# Использование: ./configure-server.sh

echo "=== Настройка RAG MCP Server ==="
echo ""

# Функция для запроса значения с подсказкой
get_setting_value() {
    local prompt=$1
    local default=$2
    local is_secret=${3:-false}
    
    echo "$prompt"
    echo "  (по умолчанию: $default)"
    
    local value
    if [[ "$is_secret" == "true" ]]; then
        read -s value
        echo ""
    else
        read -r value
    fi
    
    if [[ -z "$value" ]]; then
        echo "$default"
    else
        echo "$value"
    fi
}

echo "Настройка подключения к PostgreSQL:"
PG_HOST=$(get_setting_value "Хост PostgreSQL:" "localhost")
PG_PORT=$(get_setting_value "Порт PostgreSQL:" "5432")
PG_USER=$(get_setting_value "Пользователь PostgreSQL:" "postgres")
PG_PASSWORD=$(get_setting_value "Пароль PostgreSQL:" "" "true")
PG_DATABASE=$(get_setting_value "Имя базы данных:" "vectors")

echo ""
echo "Настройка подключения к Ollama:"
OLLAMA_URL=$(get_setting_value "URL Ollama:" "http://127.0.0.1:11434")
EMBEDDING_MODEL=$(get_setting_value "Модель эмбеддингов:" "nomic-embed-text")

echo ""
echo "Настройка производительности:"
MAX_POOL_SIZE=$(get_setting_value "Максимальный размер пула соединений:" "100")
CHUNK_SIZE=$(get_setting_value "Размер фрагмента (символов):" "1000")
CHUNK_OVERLAP=$(get_setting_value "Перекрытие фрагментов (символов):" "150")

echo ""
echo "Настройка мультитенантности:"
NAMESPACE=$(get_setting_value "Namespace (по умолчанию):" "default")

# Создание файла конфигурации
cat > .env << EOF
# Конфигурация RAG MCP Server
# Создано: $(date -u +"%Y-%m-%d %H:%M:%S")

# PostgreSQL
PGHOST=$PG_HOST
PGPORT=$PG_PORT
PGUSER=$PG_USER
PGPASSWORD=$PG_PASSWORD
RAG_PG_DATABASE=$PG_DATABASE

# Ollama
RAG_OLLAMA_URL=$OLLAMA_URL
RAG_EMBEDDING_MODEL=$EMBEDDING_MODEL

# Производительность
RAG_PG_MAX_POOL_SIZE=$MAX_POOL_SIZE
RAG_CHUNK_SIZE=$CHUNK_SIZE
RAG_CHUNK_OVERLAP=$CHUNK_OVERLAP

# Мультитенантность
RAG_NAMESPACE=$NAMESPACE
EOF

echo ""
echo "✓ Конфигурация сохранена в .env"
echo ""
echo "Для применения конфигурации установите переменные окружения:"
echo "  Linux/macOS: source .env"
echo "  Windows: .\\scripts\\setup-environment.ps1"
