#!/usr/bin/env bash

# RAG MCP Server - Server Deployment Script
# Deploys the RAG MCP Server application to a production server

set -e

# Default values
METHOD="Docker"
VERSION="latest"
INSTALL_PATH=""
SERVICE_NAME="rag-server"
CONFIGURE_SERVICE=false
START_SERVICE=false

# Colors
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
CYAN='\033[0;36m'
NC='\033[0m' # No Color

# Print banner
print_banner() {
    echo -e "${CYAN}========================================${NC}"
    echo -e "${CYAN}RAG MCP Server - Deployment Script${NC}"
    echo -e "${CYAN}========================================${NC}"
    echo ""
}

# Print usage
print_usage() {
    cat << EOF
Usage: $0 [OPTIONS]

OPTIONS:
    --method METHOD           Deployment method: Docker or Standalone (default: Docker)
    --version VERSION         Version tag for Docker image and deployment (e.g., v1.0.0, latest)
    --install-path PATH       Installation directory (default: /opt/rag-server)
    --service-name NAME       Service name (default: rag-server)
    --configure-service       Configure as a system service
    --start-service           Start the service after deployment
    --help                    Show this help message

EXAMPLES:
    $0 --method Docker --version v1.0.0
    $0 --method Standalone --version v1.0.0 --install-path /opt/rag-server --configure-service
EOF
}

# Parse arguments
parse_args() {
    while [[ $# -gt 0 ]]; do
        case $1 in
            --method)
                METHOD="$2"
                shift 2
                ;;
            --version)
                VERSION="$2"
                shift 2
                ;;
            --install-path)
                INSTALL_PATH="$2"
                shift 2
                ;;
            --service-name)
                SERVICE_NAME="$2"
                shift 2
                ;;
            --configure-service)
                CONFIGURE_SERVICE=true
                shift
                ;;
            --start-service)
                START_SERVICE=true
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
        INSTALL_PATH="/opt/rag-server"
    fi
    
    # Validate method
    if [[ "$METHOD" != "Docker" && "$METHOD" != "Standalone" ]]; then
        echo -e "${RED}Invalid method: $METHOD${NC}"
        echo "Valid methods: Docker, Standalone"
        exit 1
    fi
}

# Check prerequisites
check_prerequisites() {
    echo -e "${YELLOW}Checking prerequisites...${NC}"
    
    local missing=()
    
    # Check .NET SDK
    if command -v dotnet &> /dev/null; then
        local dotnet_version=$(dotnet --version 2>/dev/null || echo "unknown")
        echo -e "${GREEN}✓ .NET SDK found: $dotnet_version${NC}"
    else
        missing+=(".NET 10 SDK")
    fi
    
    # Check Docker (if using Docker method)
    if [[ "$METHOD" == "Docker" ]]; then
        if command -v docker &> /dev/null; then
            echo -e "${GREEN}✓ Docker found${NC}"
        else
            missing+=("Docker")
        fi
    fi
    
    # Check PostgreSQL client (for standalone)
    if [[ "$METHOD" == "Standalone" ]]; then
        if command -v psql &> /dev/null; then
            echo -e "${GREEN}✓ PostgreSQL client found${NC}"
        else
            echo -e "${YELLOW}⚠ PostgreSQL client not found (needed for database setup)${NC}"
        fi
    fi
    
    if [[ ${#missing[@]} -gt 0 ]]; then
        echo ""
        echo -e "${RED}Missing prerequisites:${NC}"
        for item in "${missing[@]}"; do
            echo -e "${RED}  - $item${NC}"
        done
        echo ""
        echo -e "${YELLOW}Please install missing prerequisites and run again.${NC}"
        exit 1
    fi
    
    echo -e "${GREEN}✓ All prerequisites satisfied${NC}"
    echo ""
}

# Deploy using Docker
deploy_docker() {
    echo -e "${YELLOW}Deploying using Docker...${NC}"
    
    # Build image
    echo -e "${CYAN}Building Docker image...${NC}"
    docker build -t "rag-mcp-server:$VERSION" -f Dockerfile .
    
    if [[ $? -ne 0 ]]; then
        echo -e "${RED}✗ Docker build failed${NC}"
        exit 1
    fi
    
    echo -e "${GREEN}✓ Docker image built successfully${NC}"
    
    # Create deployment directory
    echo -e "${CYAN}Creating deployment directory...${NC}"
    sudo mkdir -p "$INSTALL_PATH"
    sudo chown -R $USER:$USER "$INSTALL_PATH"
    
    # Copy docker-compose file
    cp docker-compose.prod.yml "$INSTALL_PATH/"
    cp .env.example "$INSTALL_PATH/.env.example"
    
    # Create .env from example if it doesn't exist
    local env_file="$INSTALL_PATH/.env"
    if [[ ! -f "$env_file" ]]; then
        cp .env.example "$env_file"
        echo -e "${YELLOW}⚠ Created .env file - please edit with your configuration${NC}"
    fi
    
    echo -e "${GREEN}✓ Docker deployment files created in $INSTALL_PATH${NC}"
    echo ""
    echo -e "${CYAN}To start the services:${NC}"
    echo "  cd $INSTALL_PATH"
    echo "  RAG_MCP_VERSION=$VERSION docker-compose -f docker-compose.prod.yml up -d"
    echo ""
}

# Deploy as standalone
deploy_standalone() {
    echo -e "${YELLOW}Deploying as standalone application...${NC}"
    
    # Create installation directory
    echo -e "${CYAN}Creating installation directory...${NC}"
    sudo mkdir -p "$INSTALL_PATH"
    sudo chown -R $USER:$USER "$INSTALL_PATH"
    
    # Publish application
    echo -e "${CYAN}Publishing application...${NC}"
    
    if [[ "$OSTYPE" == "linux-gnu"* ]]; then
        dotnet publish MCPserver.csproj -c Release -r linux-x64 --self-contained -o "$INSTALL_PATH"
    elif [[ "$OSTYPE" == "darwin"* ]]; then
        dotnet publish MCPserver.csproj -c Release -r osx-x64 --self-contained -o "$INSTALL_PATH"
    fi
    
    if [[ $? -ne 0 ]]; then
        echo -e "${RED}✗ Publication failed${NC}"
        exit 1
    fi
    
    echo -e "${GREEN}✓ Application published successfully${NC}"
    
    # Create configuration file
    local config_path="$INSTALL_PATH/appsettings.json"
    if [[ ! -f "$config_path" ]]; then
        cat > "$config_path" << EOF
{
  "RagOptions": {
    "ConnectionString": "Host=localhost;Port=5432;Database=vectors;Username=postgres;Password=***",
    "OllamaUrl": "http://localhost:11434",
    "EmbeddingModel": "nomic-embed-text",
    "ChunkSize": 1000,
    "ChunkOverlap": 150
  }
}
EOF
        echo -e "${YELLOW}⚠ Created appsettings.json - please edit with your configuration${NC}"
    fi
    
    # Create environment file template
    local env_template="$INSTALL_PATH/rag-server.env"
    if [[ ! -f "$env_template" ]]; then
        cat > "$env_template" << EOF
# RAG MCP Server Environment Configuration
RAG_PG_CONNECTION=Host=localhost;Port=5432;Database=vectors;Username=postgres;Password=***
RAG_OLLAMA_URL=http://localhost:11434
RAG_EMBEDDING_MODEL=nomic-embed-text
RAG_CHUNK_SIZE=1000
RAG_CHUNK_OVERLAP=150
RAG_NAMESPACE=default
EOF
        echo -e "${YELLOW}⚠ Created rag-server.env - please edit with your configuration${NC}"
    fi
    
    echo -e "${GREEN}✓ Standalone deployment completed in $INSTALL_PATH${NC}"
    echo ""
}

# Configure system service
configure_system_service() {
    echo -e "${YELLOW}Configuring system service...${NC}"
    
    if [[ "$OSTYPE" == "linux-gnu"* ]]; then
        # Create systemd service file
        local service_content="[Unit]
Description=RAG MCP Server
After=network.target postgresql.service

[Service]
Type=simple
User=$USER
WorkingDirectory=$INSTALL_PATH
EnvironmentFile=$INSTALL_PATH/rag-server.env
ExecStart=$INSTALL_PATH/MCPserver
Restart=always
RestartSec=10
StandardOutput=journal
StandardError=journal

[Install]
WantedBy=multi-user.target"
        
        local service_file="/etc/systemd/system/$SERVICE_NAME.service"
        echo "$service_content" | sudo tee "$service_file" > /dev/null
        
        echo -e "${GREEN}✓ Systemd service file created: $service_file${NC}"
        echo ""
        echo -e "${CYAN}To enable and start the service:${NC}"
        echo "  sudo systemctl daemon-reload"
        echo "  sudo systemctl enable $SERVICE_NAME"
        echo "  sudo systemctl start $SERVICE_NAME"
        echo ""
    fi
}

# Start service if requested
start_service_if_needed() {
    if [[ "$START_SERVICE" != true ]]; then
        return
    fi
    
    echo -e "${YELLOW}Starting service...${NC}"
    
    if [[ "$OSTYPE" == "linux-gnu"* ]]; then
        sudo systemctl start "$SERVICE_NAME"
        if [[ $? -eq 0 ]]; then
            echo -e "${GREEN}✓ Service started${NC}"
        fi
    fi
}

# Verify deployment
verify_deployment() {
    echo -e "${YELLOW}Verifying deployment...${NC}"
    
    if [[ "$METHOD" == "Docker" ]]; then
        echo -e "${CYAN}Checking Docker containers...${NC}"
        cd "$INSTALL_PATH"
        docker-compose -f docker-compose.prod.yml ps
    else
        local exe_path="$INSTALL_PATH/MCPserver"
        
        if [[ -f "$exe_path" ]]; then
            echo -e "${GREEN}✓ Executable found: $exe_path${NC}"
        else
            echo -e "${RED}✗ Executable not found${NC}"
        fi
    fi
    
    echo ""
    echo -e "${GREEN}Deployment verification complete${NC}"
    echo ""
}

# Main execution
main() {
    parse_args "$@"
    
    print_banner
    echo "Method: $METHOD"
    echo "Version: $VERSION"
    echo "Install Path: $INSTALL_PATH"
    echo ""
    
    check_prerequisites
    
    if [[ "$METHOD" == "Docker" ]]; then
        deploy_docker
    else
        deploy_standalone
        
        if [[ "$CONFIGURE_SERVICE" == true ]]; then
            configure_system_service
        fi
        
        start_service_if_needed
    fi
    
    verify_deployment
    
    echo -e "${GREEN}========================================${NC}"
    echo -e "${GREEN}Deployment completed successfully!${NC}"
    echo -e "${GREEN}========================================${NC}"
    echo ""
    echo -e "${CYAN}Next steps:${NC}"
    echo "1. Review and edit configuration files"
    echo "2. Set up PostgreSQL with pgvector"
    echo "3. Set up Ollama with embedding model"
    echo "4. Start the service"
    echo "5. Index your documents"
    echo ""
}

# Run main function
main "$@"