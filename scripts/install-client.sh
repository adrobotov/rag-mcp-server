#!/usr/bin/env bash

# RAG MCP Server - Client Installation Script
# Installs the RAG MCP Server client tools on a client machine

set -e

# Default values
INSTALL_PATH=""
SERVER_URL="http://localhost:5000"
CONFIGURE_MCP=false
INSTALL_CLIENT_LIBRARY=false

# Colors
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
CYAN='\033[0;36m'
NC='\033[0m' # No Color

# Print banner
print_banner() {
    echo -e "${CYAN}========================================${NC}"
    echo -e "${CYAN}RAG MCP Server - Client Installation${NC}"
    echo -e "${CYAN}========================================${NC}"
    echo ""
}

# Print usage
print_usage() {
    cat << EOF
Usage: $0 [OPTIONS]

OPTIONS:
    --install-path PATH       Installation directory (default: /usr/local/rag-client)
    --server-url URL          RAG Server URL (default: http://localhost:5000)
    --configure-mcp           Configure MCP client integration
    --install-client-library  Install the .NET client library as a NuGet package
    --help                    Show this help message

EXAMPLES:
    $0 --server-url http://rag-server.example.com:5000
    $0 --configure-mcp --install-client-library
EOF
}

# Parse arguments
parse_args() {
    while [[ $# -gt 0 ]]; do
        case $1 in
            --install-path)
                INSTALL_PATH="$2"
                shift 2
                ;;
            --server-url)
                SERVER_URL="$2"
                shift 2
                ;;
            --configure-mcp)
                CONFIGURE_MCP=true
                shift
                ;;
            --install-client-library)
                INSTALL_CLIENT_LIBRARY=true
                shift
                ;;
            --help)
                print_usage
                exit 0
                ;;
            *)
                echo -e "${RED}Unknown option: $1${NC}"
                print_usage
                exit 1
                ;;
        esac
    done
    
    # Set default install path
    if [[ -z "$INSTALL_PATH" ]]; then
        if [[ "$OSTYPE" == "darwin"* ]]; then
            INSTALL_PATH="/usr/local/rag-client"
        else
            INSTALL_PATH="/opt/rag-client"
        fi
    fi
}

# Check prerequisites
check_prerequisites() {
    echo -e "${YELLOW}Checking prerequisites...${NC}"
    
    local missing=()
    
    # Check .NET SDK (for building client library)
    if [[ "$INSTALL_CLIENT_LIBRARY" == true ]]; then
        if command -v dotnet &> /dev/null; then
            local dotnet_version=$(dotnet --version 2>/dev/null || echo "unknown")
            echo -e "${GREEN}✓ .NET SDK found: $dotnet_version${NC}"
        else
            missing+=(".NET 10 SDK (required for client library)")
        fi
    fi
    
    if [[ ${#missing[@]} -gt 0 ]]; then
        echo ""
        echo -e "${RED}Missing prerequisites:${NC}"
        for item in "${missing[@]}"; do
            echo -e "${RED}  - $item${NC}"
        done
        echo ""
        exit 1
    fi
    
    echo -e "${GREEN}✓ All prerequisites satisfied${NC}"
    echo ""
}

# Install CLI
install_cli() {
    echo -e "${YELLOW}Installing CLI...${NC}"
    
    # Create installation directory
    sudo mkdir -p "$INSTALL_PATH"
    sudo chown -R $USER:$USER "$INSTALL_PATH"
    
    # Publish CLI
    echo -e "${CYAN}Publishing CLI...${NC}"
    
    if [[ "$OSTYPE" == "linux-gnu"* ]]; then
        dotnet publish Cli/RagServer.Cli.csproj -c Release -r linux-x64 --self-contained -o "$INSTALL_PATH"
    elif [[ "$OSTYPE" == "darwin"* ]]; then
        dotnet publish Cli/RagServer.Cli.csproj -c Release -r osx-x64 --self-contained -o "$INSTALL_PATH"
    fi
    
    if [[ $? -ne 0 ]]; then
        echo -e "${RED}✗ CLI publication failed${NC}"
        exit 1
    fi
    
    echo -e "${GREEN}✓ CLI installed successfully${NC}"
    
    # Create CLI wrapper script
    local cli_wrapper="$INSTALL_PATH/rag-cli"
    
    cat > "$cli_wrapper" << EOF
#!/bin/bash
"$INSTALL_PATH/RagServer.Cli" "\$@"
EOF
    
    chmod +x "$cli_wrapper"
    
    echo -e "${GREEN}✓ CLI wrapper created: $cli_wrapper${NC}"
    echo ""
}

# Install client library
install_client_library() {
    echo -e "${YELLOW}Installing client library...${NC}"
    
    # Create packages directory
    local packages_path="$INSTALL_PATH/packages"
    mkdir -p "$packages_path"
    
    # Pack client library
    echo -e "${CYAN}Creating NuGet package...${NC}"
    dotnet pack Client/RagServer.Client.csproj -c Release -o "$packages_path"
    
    if [[ $? -ne 0 ]]; then
        echo -e "${RED}✗ Client library packaging failed${NC}"
        exit 1
    fi
    
    echo -e "${GREEN}✓ Client library package created${NC}"
    echo ""
}

# Configure MCP client
configure_mcp_client() {
    echo -e "${YELLOW}Configuring MCP client...${NC}"
    
    # Create configuration file
    local config_path="$INSTALL_PATH/mcp-config.json"
    
    cat > "$config_path" << EOF
{
  "mcpServers": {
    "rag": {
      "command": "dotnet",
      "args": ["run", "--project", "$PWD/MCPserver.csproj"],
      "env": {
        "RAG_SERVER_URL": "$SERVER_URL"
      }
    }
  }
}
EOF
    
    echo -e "${GREEN}✓ MCP configuration created: $config_path${NC}"
    echo ""
    echo -e "${CYAN}Add this to your MCP client configuration:${NC}"
    echo "$config_path"
    echo ""
}

# Create environment file
create_environment_file() {
    echo -e "${YELLOW}Creating environment configuration...${NC}"
    
    local env_path="$INSTALL_PATH/rag-client.env"
    
    cat > "$env_path" << EOF
# RAG MCP Server Client Configuration
RAG_SERVER_URL=$SERVER_URL
RAG_NAMESPACE=default
RAG_TIMEOUT=30
EOF
    
    echo -e "${GREEN}✓ Environment file created: $env_path${NC}"
    echo ""
}

# Create quick start guide
create_quick_start_guide() {
    echo -e "${YELLOW}Creating quick start guide...${NC}"
    
    local guide_path="$INSTALL_PATH/QUICKSTART.md"
    local cli_path="$INSTALL_PATH/rag-cli"
    
    cat > "$guide_path" << EOF
# RAG MCP Server Client - Quick Start

## Installation Complete!

Your client has been installed to: $INSTALL_PATH

## Configuration

Server URL: $SERVER_URL

## Usage

### CLI Commands

\`\`\`bash
# Search
$cli_path -- --search "your query" 10

# Index documents
$cli_path -- --index /path/to/docs

# List documents
$cli_path -- --list

# Health check
$cli_path -- --health
\`\`\`

### Interactive Mode

\`\`\`bash
$cli_path
\`\`\`

Then use commands:
- search <query> [limit]
- index <path>
- list
- delete <path>
- prune
- health
- help
- exit

### Using the Client Library

If you installed the client library, add it to your .NET project:

\`\`\`xml
<PackageReference Include="RagClient" Version="0.1.0" />
\`\`\`

## Next Steps

1. Configure your MCP client (if applicable)
2. Index your documents
3. Start searching!

## Support

- Documentation: See docs/ directory
- Issues: https://github.com/adrobotov/rag-mcp-server/issues
EOF
    
    echo -e "${GREEN}✓ Quick start guide created: $guide_path${NC}"
    echo ""
}

# Add to PATH
add_to_path() {
    echo -e "${YELLOW}Adding to PATH...${NC}"
    
    local shell_config=""
    if [[ "$SHELL" == *"zsh"* ]]; then
        shell_config="$HOME/.zshrc"
    else
        shell_config="$HOME/.bashrc"
    fi
    
    local path_export="export PATH=\"$INSTALL_PATH:\$PATH\""
    
    # Check if already in PATH
    if ! grep -q "$INSTALL_PATH" "$shell_config" 2>/dev/null; then
        echo "" >> "$shell_config"
        echo "# RAG MCP Server Client" >> "$shell_config"
        echo "$path_export" >> "$shell_config"
        
        echo -e "${GREEN}✓ Added to PATH in $shell_config${NC}"
    else
        echo -e "${GREEN}✓ Already in PATH${NC}"
    fi
    
    echo ""
    echo -e "${YELLOW}⚠ Please restart your terminal or run: source $shell_config${NC}"
    echo ""
}

# Main execution
main() {
    parse_args "$@"
    
    print_banner
    echo "Install Path: $INSTALL_PATH"
    echo "Server URL: $SERVER_URL"
    echo ""
    
    check_prerequisites
    
    # Create installation directory
    sudo mkdir -p "$INSTALL_PATH"
    sudo chown -R $USER:$USER "$INSTALL_PATH"
    
    # Install CLI
    install_cli
    
    # Install client library if requested
    if [[ "$INSTALL_CLIENT_LIBRARY" == true ]]; then
        install_client_library
    fi
    
    # Configure MCP client if requested
    if [[ "$CONFIGURE_MCP" == true ]]; then
        configure_mcp_client
    fi
    
    # Create environment file
    create_environment_file
    
    # Create quick start guide
    create_quick_start_guide
    
    # Add to PATH
    add_to_path
    
    echo -e "${GREEN}========================================${NC}"
    echo -e "${GREEN}Client installation completed!${NC}"
    echo -e "${GREEN}========================================${NC}"
    echo ""
    echo -e "${CYAN}Installation summary:${NC}"
    echo "  CLI: $INSTALL_PATH"
    echo "  Server: $SERVER_URL"
    echo "  Quick start: $INSTALL_PATH/QUICKSTART.md"
    echo ""
    echo -e "${CYAN}Next steps:${NC}"
    echo "1. Review QUICKSTART.md"
    echo "2. Configure MCP client (if needed)"
    echo "3. Index your documents"
    echo "4. Start using the CLI or client library"
    echo ""
}

# Run main function
main "$@"