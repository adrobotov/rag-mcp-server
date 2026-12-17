#!/usr/bin/env bash
set -euo pipefail

# Release build script for RAG MCP Server
# Generates release artifacts for all platforms

VERSION="${1:-0.1.0}"
OUTPUT_DIR="./releases/v${VERSION}"
TIMESTAMP=$(date -u +"%Y-%m-%dT%H:%M:%SZ")

echo "=========================================="
echo "RAG MCP Server Release Build"
echo "Version: $VERSION"
echo "Output: $OUTPUT_DIR"
echo "=========================================="
echo ""

# Clean previous build
rm -rf "$OUTPUT_DIR"
mkdir -p "$OUTPUT_DIR"

# Build configurations
declare -a RIDs=(
    "win-x64"
    "linux-x64"
    "osx-x64"
    "osx-arm64"
)

declare -a PlatformNames=(
    "Windows x64"
    "Linux x64"
    "macOS x64"
    "macOS ARM64"
)

# Build MCP Server for each platform
for i in "${!RIDs[@]}"; do
    RID="${RIDs[$i]}"
    PLATFORM="${PlatformNames[$i]}"
    
    echo "Building MCP Server for $PLATFORM ($RID)..."
    
    dotnet publish MCPserver.csproj \
        -c Release \
        -r "$RID" \
        --self-contained \
        -p:Version="$VERSION" \
        -o "$OUTPUT_DIR/mcp-server-$RID" \
        /p:PublishSingleFile=false \
        /p:DebugType=embedded
    
    echo "✓ MCP Server $RID built"
done

# Build CLI for each platform
for i in "${!RIDs[@]}"; do
    RID="${RIDs[$i]}"
    PLATFORM="${PlatformNames[$i]}"
    
    echo "Building CLI for $PLATFORM ($RID)..."
    
    dotnet publish Cli/RagServer.Cli.csproj \
        -c Release \
        -r "$RID" \
        --self-contained \
        -p:Version="$VERSION" \
        -o "$OUTPUT_DIR/cli-$RID" \
        /p:PublishSingleFile=false \
        /p:DebugType=embedded
    
    echo "✓ CLI $RID built"
done

# Pack client library
echo "Packing client library..."
dotnet pack Client/RagServer.Client.csproj \
    -c Release \
    -p:Version="$VERSION" \
    -o "$OUTPUT_DIR/packages"

echo "✓ Client library packed"

# Create archives
echo ""
echo "Creating release archives..."

# Копирование скриптов запуска и настройки в релиз
echo "Копирование скриптов запуска и настройки..."

SCRIPTS_TO_INCLUDE=(
    "scripts/start-server.ps1"
    "scripts/start-server.sh"
    "scripts/configure-server.ps1"
    "scripts/configure-server.sh"
    "scripts/check-dependencies.ps1"
    "scripts/check-dependencies.sh"
    "scripts/check-health.ps1"
    "scripts/check-health.sh"
    "scripts/setup-postgresql.ps1"
    "scripts/setup-postgresql.sh"
    "scripts/check-postgresql.ps1"
    "scripts/check-postgresql.sh"
    "scripts/install-client.ps1"
    "scripts/install-client.sh"
    "scripts/uninstall-client.ps1"
    "scripts/uninstall-client.sh"
    "scripts/publish-nuget.ps1"
    "scripts/install-nuget-package.ps1"
    "scripts/install-nuget-package-locally.ps1"
    "scripts/README_LAUNCH_SCRIPTS.md"
    "scripts/README_CLIENT_SCRIPTS.md"
    "scripts/README_NUGET_SCRIPTS.md"
    "scripts/README_POSTGRESQL_SCRIPTS.md"
)

for script in "${SCRIPTS_TO_INCLUDE[@]}"; do
    if [[ -f "$script" ]]; then
        script_name=$(basename "$script")
        cp "$script" "$OUTPUT_DIR/$script_name"
        echo "  ✓ $script_name"
    fi
done

cd "$OUTPUT_DIR"

for i in "${!RIDs[@]}"; do
    RID="${RIDs[$i]}"
    
    # Archive MCP Server
    if [[ "$RID" == "win-x64" ]]; then
        # Use zip for Windows
        powershell.exe -Command "Compress-Archive -Path 'mcp-server-$RID/*' -DestinationPath 'rag-mcp-server-$RID.zip' -Force"
        powershell.exe -Command "Compress-Archive -Path 'cli-$RID/*' -DestinationPath 'rag-mcp-cli-$RID.zip' -Force"
        echo "✓ Created rag-mcp-server-$RID.zip"
        echo "✓ Created rag-mcp-cli-$RID.zip"
    else
        # Use tar.gz for Unix
        tar -czf "rag-mcp-server-$RID.tar.gz" "mcp-server-$RID"
        tar -czf "rag-mcp-cli-$RID.tar.gz" "cli-$RID"
        echo "✓ Created rag-mcp-server-$RID.tar.gz"
        echo "✓ Created rag-mcp-cli-$RID.tar.gz"
    fi
done

# Create packages archive
tar -czf "rag-mcp-packages.tar.gz" "packages"
echo "✓ Created rag-mcp-packages.tar.gz"

# Clean up extracted directories
rm -rf mcp-server-* cli-* packages

cd ../..

# Generate checksums
echo ""
echo "Generating SHA256 checksums..."
cd "$OUTPUT_DIR"
sha256sum * > SHA256SUMS.txt
cd ../..

echo "✓ Checksums generated: $OUTPUT_DIR/SHA256SUMS.txt"

# Create release manifest
cat > "$OUTPUT_DIR/RELEASE_MANIFEST.txt" <<EOF
RAG MCP Server Release Manifest
================================
Version: $VERSION
Build Date: $TIMESTAMP
Platform: $(uname -s) $(uname -m)

Artifacts:
EOF

for i in "${!RIDs[@]}"; do
    RID="${RIDs[$i]}"
    echo "  - $RID" >> "$OUTPUT_DIR/RELEASE_MANIFEST.txt"
done

echo "" >> "$OUTPUT_DIR/RELEASE_MANIFEST.txt"
echo "Checksums: SHA256SUMS.txt" >> "$OUTPUT_DIR/RELEASE_MANIFEST.txt"
echo "" >> "$OUTPUT_DIR/RELEASE_MANIFEST.txt"
echo "Installation:" >> "$OUTPUT_DIR/RELEASE_MANIFEST.txt"
echo "  1. Extract the archive for your platform" >> "$OUTPUT_DIR/RELEASE_MANIFEST.txt"
echo "  2. Run: ./MCPserver or ./RagServer.Cli" >> "$OUTPUT_DIR/RELEASE_MANIFEST.txt"

echo ""
echo "=========================================="
echo "Release build completed successfully!"
echo "Output directory: $OUTPUT_DIR"
echo "=========================================="
echo ""
ls -lh "$OUTPUT_DIR"
