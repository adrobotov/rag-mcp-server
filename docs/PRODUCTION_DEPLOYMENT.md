# Production Deployment Guide

This guide covers deploying the RAG MCP Server in production environments.

## Architecture Options

### 1. Single Server Deployment

Best for: Small to medium deployments (< 100K documents)

```
┌─────────────────┐
│  MCP Client     │
└────────┬────────┘
         │ stdio
         │
┌────────▼────────┐
│  RAG Server     │
│  (single inst.) │
└────────┬────────┘
         │
    ┌────┴────┐
    │         │
┌───▼───┐ ┌──▼────┐
│  PG   │ │Ollama │
│+pgvec │ │       │
└───────┘ └───────┘
```

### 2. Load Balanced Deployment

Best for: High availability, multiple clients

```
         ┌─────────────┐
         │ MCP Clients │
         └──────┬──────┘
                │
         ┌──────▼───────┐
         │ Load Balancer│
         └──────┬───────┘
                │
    ┌───────────┼───────────┐
    │           │           │
┌───▼───┐   ┌───▼───┐   ┌───▼───┐
│Server1│   │Server2│   │Server3│
└───┬───┘   └───┬───┘   └───┬───┘
    │           │           │
    └───────────┴───────────┘
                │
         ┌──────▼─────┐
         │ PostgreSQL │
         │ +pgvector  │
         └────────────┘
                │
         ┌──────▼─────┐
         │  Ollama    │
         │  Cluster   │
         └────────────┘
```

## Deployment Steps

### 1. PostgreSQL Setup

#### Install PostgreSQL with pgvector

**Ubuntu/Debian:**
```bash
sudo apt-get update
sudo apt-get install -y postgresql postgresql-contrib

# Install pgvector
git clone --branch v0.8.7 https://github.com/pgvector/pgvector.git
cd pgvector
make
sudo make install
```

**CentOS/RHEL:**
```bash
sudo yum install -y postgresql postgresql-server
sudo postgresql-setup initdb
sudo systemctl start postgresql

# Install pgvector from source
```

#### Configure PostgreSQL

```sql
-- Create database and user
CREATE DATABASE rag_production;
CREATE USER rag_user WITH ENCRYPTED PASSWORD 'your-secure-password';
GRANT ALL PRIVILEGES ON DATABASE rag_production TO rag_user;

-- Enable pgvector
\c rag_production
CREATE EXTENSION vector;

-- Tune for performance
ALTER SYSTEM SET shared_preload_libraries = 'vector';
ALTER SYSTEM SET max_connections = 200;
ALTER SYSTEM SET work_mem = '256MB';
ALTER SYSTEM SET maintenance_work_mem = '1GB';

-- Restart PostgreSQL
sudo systemctl restart postgresql
```

#### Optimize for RAG workloads

```sql
-- Create optimized settings for vector search
ALTER DATABASE rag_production SET hnsw.ef_search = 100;
ALTER DATABASE rag_production SET hnsw.ef_construction = 200;

-- Monitor index usage
CREATE EXTENSION pg_stat_statements;
```

### 2. Ollama Setup

#### Install Ollama

```bash
curl -https://ollama.ai/install.sh | sh
```

#### Pull embedding model

```bash
ollama pull nomic-embed-text
```

#### Configure as systemd service

```ini
# /etc/systemd/system/ollama.service
[Unit]
Description=Ollama Service
After=network.target

[Service]
Type=simple
User=ollama
Environment="OLLAMA_HOST=0.0.0.0:11434"
Environment="OLLAMA_KEEP_ALIVE=24h"
ExecStart=/usr/local/bin/ollama serve
Restart=always
RestartSec=3

[Install]
WantedBy=multi-user.target
```

```bash
sudo systemctl daemon-reload
sudo systemctl enable ollama
sudo systemctl start ollama
```

### 3. RAG Server Deployment

#### Option A: Docker Compose (Recommended)

```yaml
# docker-compose.prod.yml
version: '3.8'

services:
  postgres:
    image: pgvector/pgvector:pg18
    container_name: rag-postgres
    environment:
      POSTGRES_DB: rag_production
      POSTGRES_USER: rag_user
      POSTGRES_PASSWORD: ${POSTGRES_PASSWORD}
    volumes:
      - postgres_data:/var/lib/postgresql/data
    ports:
      - "127.0.0.1:5432:5432"
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -U rag_user"]
      interval: 10s
      timeout: 5s
      retries: 5
    restart: unless-stopped

  ollama:
    image: ollama/ollama:latest
    container_name: rag-ollama
    ports:
      - "127.0.0.1:11434:11434"
    volumes:
      - ollama_data:/root/.ollama
    environment:
      - OLLAMA_KEEP_ALIVE=24h
    restart: unless-stopped

  rag-server:
    build:
      context: .
      dockerfile: Dockerfile
    container_name: rag-server
    depends_on:
      postgres:
        condition: service_healthy
      ollama:
        condition: service_started
    environment:
      - RAG_PG_CONNECTION=Host=postgres;Port=5432;Database=rag_production;Username=rag_user;Password=${POSTGRES_PASSWORD}
      - RAG_OLLAMA_URL=http://ollama:11434
      - RAG_EMBEDDING_MODEL=nomic-embed-text
      - RAG_NAMESPACE=production
    volumes:
      - ./data:/app/data
    command: ["--index", "/app/data"]
    restart: unless-stopped

volumes:
  postgres_data:
  ollama_data:
```

```bash
# Set password
export POSTGRES_PASSWORD=your-secure-password

# Deploy
docker-compose -f docker-compose.prod.yml up -d
```

#### Option B: Native Installation

```bash
# Build
dotnet publish -c Release -r win-x64 --self-contained

# Copy to server
scp -r bin/Release/net10.0/win-x64/publish user@server:/opt/rag-server/

# Configure environment
sudo tee /etc/rag-server.env <<EOF
RAG_PG_CONNECTION=Host=localhost;Port=5432;Database=rag_production;Username=rag_user;Password=your-password
RAG_OLLAMA_URL=http://localhost:11434
RAG_EMBEDDING_MODEL=nomic-embed-text
RAG_NAMESPACE=production
EOF

# Create systemd service
sudo tee /etc/systemd/system/rag-server.service <<EOF
[Unit]
Description=RAG MCP Server
After=network.target postgresql.service

[Service]
Type=simple
User=rag
WorkingDirectory=/opt/rag-server
EnvironmentFile=/etc/rag-server.env
ExecStart=/opt/rag-server/MCPserver
Restart=always
RestartSec=10

[Install]
WantedBy=multi-user.target
EOF

sudo systemctl daemon-reload
sudo systemctl enable rag-server
sudo systemctl start rag-server
```

### 4. Monitoring Setup

#### Prometheus + Grafana

```yaml
# docker-compose.monitoring.yml
version: '3.8'

services:
  prometheus:
    image: prom/prometheus:latest
    volumes:
      - ./prometheus.yml:/etc/prometheus/prometheus.yml
      - prometheus_data:/prometheus
    ports:
      - "9090:9090"
    restart: unless-stopped

  grafana:
    image: grafana/grafana:latest
    environment:
      - GF_SECURITY_ADMIN_PASSWORD=admin
    volumes:
      - grafana_data:/var/lib/grafana
    ports:
      - "3000:3000"
    restart: unless-stopped

volumes:
  prometheus_data:
  grafana_data:
```

```yaml
# prometheus.yml
global:
  scrape_interval: 15s

scrape_configs:
  - job_name: 'rag-server'
    static_configs:
      - targets: ['host.docker.internal:8080']
```

### 5. Backup Strategy

#### PostgreSQL Backup

```bash
#!/bin/bash
# backup-postgresql.sh

BACKUP_DIR="/backups/postgresql"
DATE=$(date +%Y%m%d_%H%M%S)

pg_dump -h localhost -U rag_user -d rag_production \
  | gzip > "$BACKUP_DIR/rag_$DATE.sql.gz"

# Keep only last 7 days
find $BACKUP_DIR -name "rag_*.sql.gz" -mtime +7 -delete
```

#### Restore drill

Use PostgreSQL tools compatible with the source server. The destination server
must have pgvector installed. Use a fresh destination database and a role that
can create the extension and restore the archived objects.

```bash
pg_dump -h "$SOURCE_HOST" -U "$SOURCE_USER" -d "$SOURCE_DB" -Fc -f rag.dump
createdb -h "$RESTORE_HOST" -U "$RESTORE_USER" -T template0 "$RESTORE_DB"
pg_restore -h "$RESTORE_HOST" -U "$RESTORE_USER" -d "$RESTORE_DB" \
  --exit-on-error --single-transaction rag.dump
```

Use the same embedding model and namespace as the source. Point a separate
RagServer process at the restored database with `RAG_PG_CONNECTION`. From the
repository root, run a known query with
`dotnet run --project MCPserver.csproj -- --search "known query"`.
Compare the source path and current text against the source installation. Then
query the restored database with a fresh namespace and check that the original
results are absent. Record the backup time, restore duration and query results
before switching traffic.

The custom-format commands above use `pg_restore`. For the gzip-compressed
plain SQL from the scheduled backup above, restore into a fresh database with
`gzip -dc rag.sql.gz | psql -X --single-transaction -v ON_ERROR_STOP=1`,
passing the destination connection options to `psql`.

The database archive contains indexed text and embeddings. Back up the source
documents, configuration and secrets separately. Preserve the source paths
when restoring documents so that reindexing and pruning operate on the
expected files.

#### Automated Backup Cron

```bash
# Add to crontab
0 2 * * * /opt/rag-server/backup-postgresql.sh
```

### 6. Security Hardening

#### Firewall Rules

```bash
# Allow only necessary ports
sudo ufw allow 22/tcp    # SSH
sudo ufw allow 5432/tcp  # PostgreSQL (from localhost only)
sudo ufw allow 11434/tcp # Ollama (from localhost only)
sudo ufw enable
```

#### SSL/TLS for PostgreSQL

```sql
-- Generate certificates
openssl req -new -text -passin pass: passphrase \
  -subj /CN=rag-server.example.com > server.req

openssl rsa -in server.key -text > server.key
openssl req -new -key server.key -out client.req

-- Configure postgresql.conf
ssl = on
ssl_cert_file = 'server.crt'
ssl_key_file = 'server.key'
```

### 7. Performance Tuning

#### PostgreSQL Configuration

```sql
-- pgsql.conf optimizations
max_connections = 200
shared_buffers = 256MB
effective_cache_size = 1GB
maintenance_work_mem = 1GB
work_mem = 256MB

-- HNSW tuning
hnsw.ef_search = 100
hnsw.ef_construction = 200
```

#### Application Configuration

```bash
# Environment variables for production
RAG_PG_MAX_POOL_SIZE=200
RAG_PG_MIN_POOL_SIZE=10
RAG_MAX_CONCURRENT_EMBEDDINGS=5
RAG_CHUNK_SIZE=1000
RAG_CHUNK_OVERLAP=150
```

## Scaling Strategies

### Vertical Scaling

- Increase PostgreSQL `shared_buffers` and `work_mem`
- Add more CPU cores for parallel index builds
- Use SSD storage for better I/O performance

### Horizontal Scaling

- Multiple RAG server instances behind load balancer
- PostgreSQL read replicas for search queries
- Sharding by namespace for multi-tenant isolation

### Caching Strategy

- Enable LRU cache for embeddings (default)
- Consider Redis for distributed caching
- Cache frequently accessed documents

## Monitoring Checklist

- [ ] PostgreSQL connection pool utilization
- [ ] HNSW index performance
- [ ] Ollama inference latency
- [ ] Search query response times
- [ ] Disk space usage
- [ ] Memory usage patterns
- [ ] Error rates and types

## Troubleshooting Production Issues

### Slow Queries

```sql
-- Enable query logging
ALTER SYSTEM SET log_min_duration_statement = 1000;
SELECT pg_reload_conf();

-- Analyze slow queries
SELECT query, mean_exec_time, calls
FROM pg_stat_statements
ORDER BY mean_exec_time DESC
LIMIT 10;
```

### Connection Issues

```sql
-- Check active connections
SELECT state, count(*)
FROM pg_stat_activity
GROUP BY state;

-- Kill idle connections
SELECT pg_terminate_backend(pid)
FROM pg_stat_activity
WHERE state = 'idle'
  AND state_change < now() - interval '1 hour';
```

### Memory Issues

```bash
# Monitor .NET memory
dotnet-counters monitor -p <pid> System.Runtime

# Check PostgreSQL memory
SELECT * FROM pg_stat_bgwriter;
```

## Maintenance

### Regular Tasks

- [ ] Weekly: Review slow query log
- [ ] Monthly: Update embeddings model if better available
- [ ] Quarterly: Review and optimize chunk sizes
- [ ] Annually: Upgrade PostgreSQL and pgvector

### Update Procedure

```bash
# Backup database
pg_dump -h localhost -U rag_user rag_production > backup.sql

# Update application
sudo systemctl stop rag-server
# Copy new binaries
sudo systemctl start rag-server

# Verify
curl http://localhost:8080/health
```