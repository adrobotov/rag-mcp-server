#!/usr/bin/env bash
set -euo pipefail

# Скрипт установки и настройки RAG MCP Client
# Использование: ./install-client.sh [опции]

# Значения по умолчанию
SERVER_URL="http://localhost:5000"
INSTALL_PATH="$HOME/.local/share/ragserver"

# Обработка аргументов
parse_args() {
    while [[ $# -gt 0 ]]; do
        case $1 in
            --server-url)
                SERVER_URL="$2"
                shift 2
                ;;
            --install-path)
                INSTALL_PATH="$2"
                shift 2
                ;;
            --help)
                echo "Использование: $0 [опции]"
                echo ""
                echo "Опции:"
                echo "  --server-url URL      URL сервера (по умолчанию: http://localhost:5000)"
                echo "  --install-path PATH   Путь установки (по умолчанию: ~/.local/share/ragserver)"
                echo "  --help                Показать эту справку"
                exit 0
                ;;
            *)
                echo "Неизвестная опция: $1"
                exit 1
                ;;
        esac
    done
}

parse_args "$@"

echo "=== Установка RAG MCP Client ==="
echo "URL сервера: $SERVER_URL"
echo "Путь установки: $INSTALL_PATH"
echo ""

# Создание директории установки
if [[ ! -d "$INSTALL_PATH" ]]; then
    mkdir -p "$INSTALL_PATH"
    echo "✓ Создана директория установки: $INSTALL_PATH"
fi

# Копирование CLI файла
CLI_SOURCE="Cli/bin/Release/net10.0/linux-x64/RagServer.Cli"
CLI_DESTINATION="$INSTALL_PATH/RagServer.Cli"

if [[ -f "$CLI_SOURCE" ]]; then
    cp "$CLI_SOURCE" "$CLI_DESTINATION"
    chmod +x "$CLI_DESTINATION"
    echo "✓ CLI скопирован: $CLI_DESTINATION"
else
    echo "✗ CLI файл не найден: $CLI_SOURCE"
    echo "  Соберите проект: dotnet build Cli/RagServer.Cli.csproj"
    exit 1
fi

# Создание конфигурационного файла
cat > "$INSTALL_PATH/client-config.json" << EOF
{
  "ServerUrl": "$SERVER_URL",
  "Timeout": 100,
  "MaxRetryAttempts": 3,
  "RetryDelay": 1
}
EOF
echo "✓ Конфигурация создана: $INSTALL_PATH/client-config.json"

# Добавление в PATH (опционально)
if [[ ":$PATH:" != *":$INSTALL_PATH:"* ]]; then
    # Определение shell
    SHELL_NAME=$(basename "$SHELL")
    
    if [[ "$SHELL_NAME" == "bash" ]]; then
        PROFILE_FILE="$HOME/.bashrc"
    elif [[ "$SHELL_NAME" == "zsh" ]]; then
        PROFILE_FILE="$HOME/.zshrc"
    else
        PROFILE_FILE="$HOME/.profile"
    fi
    
    # Добавление в profile
    echo "export PATH=\"\$PATH:$INSTALL_PATH\"" >> "$PROFILE_FILE"
    echo "✓ Добавлено в PATH: $INSTALL_PATH"
    echo "  Перезапустите терминал или выполните: source $PROFILE_FILE"
fi

# Тестовый запуск
echo ""
echo "Проверка установки..."
if "$CLI_DESTINATION" --help &> /dev/null; then
    echo "✓ CLI установлен корректно"
else
    echo "⚠ Не удалось проверить CLI автоматически"
fi

echo ""
echo "=== Установка завершена ==="
echo ""
echo "Использование:"
echo "  RagServer.Cli search \"поисковый запрос\""
echo "  RagServer.Cli index /path/to/document.md"
echo "  RagServer.Cli list"
echo "  RagServer.Cli health"
