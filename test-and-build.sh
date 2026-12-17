#!/usr/bin/env bash
set -euo pipefail

# Скрипт локального тестирования для всех платформ
# Определяет платформу и запускает соответствующие тесты

VERSION="${1:-0.1.2}"
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"

echo "=========================================="
echo "Локальное тестирование RAG MCP Server"
echo "Версия: $VERSION"
echo "Платформа: $(uname -s) $(uname -m)"
echo "=========================================="
echo ""

# Определение платформы
OS=$(uname -s)
ARCH=$(uname -m)

case "$OS" in
    Linux*)
        PLATFORM="linux"
        if [[ "$ARCH" == "aarch64" ]] || [[ "$ARCH" == "arm64" ]]; then
            RID="linux-arm64"
        else
            RID="linux-x64"
        fi
        ;;
    Darwin*)
        PLATFORM="macos"
        if [[ "$ARCH" == "arm64" ]]; then
            RID="osx-arm64"
        else
            RID="osx-x64"
        fi
        ;;
    CYGWIN*|MINGW32*|MSYS*|MINGW*)
        PLATFORM="windows"
        RID="win-x64"
        ;;
    *)
        echo "Неизвестная платформа: $OS"
        exit 1
        ;;
esac

echo "Определена платформа: $PLATFORM ($RID)"
echo ""

# Функция для запуска тестов
run_tests() {
    echo "=== Запуск тестов ==="
    
    # Восстановление зависимостей
    echo "Восстановление зависимостей..."
    dotnet restore RagServer.slnx --property WarningLevel=0 --property NoWarn=NU1903
    
    # Сборка
    echo "Сборка проекта..."
    dotnet build RagServer.slnx --configuration Release --no-restore --property WarningLevel=0 --property NoWarn=NU1903
    
    # Тестирование
    echo "Запуск тестов..."
    dotnet test RagServer.slnx \
        --configuration Release \
        --no-build \
        --filter "FullyQualifiedName!~Docker" \
        --property WarningLevel=0 \
        --property NoWarn=NU1903
    
    echo "✓ Тестирование завершено"
}

# Функция для сборки релиза
build_release() {
    echo "=== Сборка релиза ==="
    
    local output_dir="./releases/v${VERSION}"
    
    # Очистка предыдущих сборок
    rm -rf "$output_dir"
    mkdir -p "$output_dir"
    
    # Сборка MCP Server
    echo "Сборка MCP Server для $RID..."
    dotnet publish MCPserver.csproj \
        -c Release \
        -r "$RID" \
        --self-contained \
        -p:Version="$VERSION" \
        -o "$output_dir/mcp-server-$RID" \
        /p:PublishSingleFile=false \
        /p:DebugType=embedded
    
    # Сборка CLI
    echo "Сборка CLI для $RID..."
    dotnet publish Cli/RagServer.Cli.csproj \
        -c Release \
        -r "$RID" \
        --self-contained \
        -p:Version="$VERSION" \
        -o "$output_dir/cli-$RID" \
        /p:PublishSingleFile=false \
        /p:DebugType=embedded
    
    # Упаковка клиентской библиотеки
    echo "Упаковка клиентской библиотеки..."
    dotnet pack Client/RagServer.Client.csproj \
        -c Release \
        -p:Version="$VERSION" \
        -o "$output_dir/packages"
    
    # Создание архивов
    echo "Создание архивов..."
    cd "$output_dir"
    
    if [[ "$PLATFORM" == "windows" ]]; then
        # Использование zip для Windows
        powershell.exe -Command "Compress-Archive -Path 'mcp-server-$RID/*' -DestinationPath 'rag-mcp-server-$RID.zip' -Force"
        powershell.exe -Command "Compress-Archive -Path 'cli-$RID/*' -DestinationPath 'rag-mcp-cli-$RID.zip' -Force"
    else
        # Использование tar.gz для Unix-систем
        tar -czf "rag-mcp-server-$RID.tar.gz" "mcp-server-$RID"
        tar -czf "rag-mcp-cli-$RID.tar.gz" "cli-$RID"
    fi
    
    tar -czf "rag-mcp-packages.tar.gz" "packages"
    
    # Очистка распакованных директорий
    rm -rf mcp-server-* cli-* packages
    
    cd "$SCRIPT_DIR"
    
    # Генерация контрольных сумм
    echo "Генерация контрольных сумм SHA256..."
    cd "$output_dir"
    sha256sum * > SHA256SUMS.txt
    cd "$SCRIPT_DIR"
    
    echo "✓ Релиз собран: $output_dir"
}

# Меню выбора действия
echo "Выберите действие:"
echo "  1) Запустить тесты"
echo "  2) Собрать релиз"
echo "  3) Тесты + Сборка релиза"
echo "  4) Выход"
read -p "Ваш выбор: " choice

case $choice in
    1)
        run_tests
        ;;
    2)
        build_release
        ;;
    3)
        run_tests
        echo ""
        build_release
        ;;
    4)
        echo "Выход..."
        exit 0
        ;;
    *)
        echo "Неверный выбор"
        exit 1
        ;;
esac

echo ""
echo "=========================================="
echo "Готово!"
echo "=========================================="
