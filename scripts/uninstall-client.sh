#!/usr/bin/env bash
set -euo pipefail

# Скрипт удаления RAG MCP Client
# Использование: ./uninstall-client.sh

echo "=== Удаление RAG MCP Client ==="
echo ""

INSTALL_PATH="$HOME/.local/share/ragserver"

# Подтверждение удаления
read -p "Удалить RAG MCP Client из $INSTALL_PATH? (y/N): " confirm
if [[ ! "$confirm" =~ ^[Yy]$ ]]; then
    echo "Удаление отменено"
    exit 0
fi

# Удаление директории установки
if [[ -d "$INSTALL_PATH" ]]; then
    rm -rf "$INSTALL_PATH"
    echo "✓ Удалена директория: $INSTALL_PATH"
fi

# Удаление из PATH
SHELL_NAME=$(basename "$SHELL")

if [[ "$SHELL_NAME" == "bash" ]]; then
    PROFILE_FILE="$HOME/.bashrc"
elif [[ "$SHELL_NAME" == "zsh" ]]; then
    PROFILE_FILE="$HOME/.zshrc"
else
    PROFILE_FILE="$HOME/.profile"
fi

if [[ -f "$PROFILE_FILE" ]]; then
    # Удаление строки с PATH
    sed -i.bak "\|$INSTALL_PATH|d" "$PROFILE_FILE"
    echo "✓ Удалено из PATH"
    echo "  Перезапустите терминал или выполните: source $PROFILE_FILE"
fi

# Удаление desktop файла (если есть)
DESKTOP_FILE="$HOME/.local/share/applications/rag-mcp-client.desktop"
if [[ -f "$DESKTOP_FILE" ]]; then
    rm -f "$DESKTOP_FILE"
    echo "✓ Удалён desktop файл"
fi

echo ""
echo "=== Удаление завершено ==="
