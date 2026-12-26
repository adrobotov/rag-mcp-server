# Prometheus & Grafana Monitoring Guide

This document describes how to monitor RagServer using Prometheus and Grafana.

## Overview

RagServer exposes metrics via OpenTelemetry that can be scraped by Prometheus and visualized in Grafana.

## Available Metrics

### Search Metrics

| Metric | Type | Description |
|--------|------|-------------|
| `rag_search_requests_total` | Counter | Total number of search requests |
| `rag_search_duration_seconds` | Histogram | Search request duration |

### Index Metrics

| Metric | Type | Description |
|--------|------|-------------|
| `rag_index_requests_total` | Counter | Total number of index requests |
| `rag_index_duration_seconds` | Histogram | Index request duration |

### Cache Metrics

| Metric | Type | Description |
|--------|------|-------------|
| `rag_cache_hits_total` | Counter | Total number of cache hits |
| `rag_cache_misses_total` | Counter | Total number of cache misses |

## Prometheus Setup

### 1. Install Prometheus

```bash
# Using Docker
docker run -d \
  --name prometheus \
  -p 9090:9090 \
  -v ${PWD}/prometheus.yml:/etc/prometheus/prometheus.yml \
  prom/prometheus:latest

# Or download from https://prometheus.io/download/
```

### 2. Configure Prometheus

Create `prometheus.yml`:

```yaml
global:
  scrape_interval: 15s
  evaluation_interval: 15s

scrape_configs:
  - job_name: 'rag-server'
    static_configs:
      - targets: ['host.docker.internal:9090']
    metrics_path: /metrics
    scrape_interval: 15s
```

### 3. Start RagServer with Metrics

```bash
# Enable metrics endpoint
export RAG_METRICS_ENABLED=true
export RAG_METRICS_PORT=9090

dotnet run --project MCPserver
```

## Grafana Setup

### 1. Install Grafana

```bash
# Using Docker
docker run -d \
  --name grafana \
  -p 3000:3000 \
  -v ${PWD}/grafana-dashboard.json:/var/lib/grafana/dashboards/rag-server.json \
  grafana/grafana:latest
```

### 2. Add Prometheus Data Source

1. Open Grafana: http://localhost:3000
2. Go to Configuration → Data Sources
3. Add data source → Prometheus
4. URL: http://prometheus:9090
5. Save & Test

### 3. Import Dashboard

1. Go to Dashboards → Import
2. Upload `grafana-dashboard.json`
3. Select Prometheus data source
4. Import

## Dashboard Panels

### Recommended Panels

#### 1. Search Latency (p50, p95, p99)

```promql
histogram_quantile(0.50, rate(rag_search_duration_seconds_bucket[5m]))
histogram_quantile(0.95, rate(rag_search_duration_seconds_bucket[5m]))
histogram_quantile(0.99, rate(rag_search_duration_seconds_bucket[5m]))
```

#### 2. Search Request Rate

```promql
rate(rag_search_requests_total[5m])
```

#### 3. Index Throughput

```promql
rate(rag_index_requests_total[5m])
```

#### 4. Cache Hit Rate

```promql
rate(rag_cache_hits_total[5m]) / (rate(rag_cache_hits_total[5m]) + rate(rag_cache_misses_total[5m]))
```

#### 5. Error Rate

```promql
rate(rag_search_requests_total{status="error"}[5m])
```

## Alerting

### Example Prometheus Alerts

```yaml
groups:
  - name: rag-server
    rules:
      - alert: HighSearchLatency
        expr: histogram_quantile(0.95, rate(rag_search_duration_seconds_bucket[5m])) > 0.5
        for: 5m
        labels:
          severity: warning
        annotations:
          summary: "High search latency detected"
          description: "95th percentile search latency is above 500ms"

      - alert: LowCacheHitRate
        expr: rate(rag_cache_hits_total[5m]) / (rate(rag_cache_hits_total[5m]) + rate(rag_cache_misses_total[5m])) < 0.5
        for: 10m
        labels:
          severity: warning
        annotations:
          summary: "Low cache hit rate"
          description: "Cache hit rate is below 50%"

      - alert: HighErrorRate
        expr: rate(rag_search_requests_total{status="error"}[5m]) > 0.01
        for: 5m
        labels:
          severity: critical
        annotations:
          summary: "High error rate detected"
          description: "Error rate is above 1%"
```

## Docker Compose Integration

Add monitoring to `docker-compose.yml`:

```yaml
version: '3.8'

services:
  rag-server:
    build: .
    ports:
      - "9090:9090"
    environment:
      - RAG_METRICS_ENABLED=true
      - RAG_METRICS_PORT=9090
    depends_on:
      - postgres
      - ollama

  prometheus:
    image: prom/prometheus:latest
    ports:
      - "9091:9090"
    volumes:
      - ./prometheus.yml:/etc/prometheus/prometheus.yml
      - prometheus-data:/prometheus
    command:
      - '--config.file=/etc/prometheus/prometheus.yml'
      - '--storage.tsdb.path=/prometheus'

  grafana:
    image: grafana/grafana:latest
    ports:
      - "3000:3000"
    environment:
      - GF_SECURITY_ADMIN_PASSWORD=admin
    volumes:
      - grafana-data:/var/lib/grafana
      - ./grafana-dashboard.json:/var/lib/grafana/dashboards/rag-server.json
    depends_on:
      - prometheus

volumes:
  prometheus-data:
  grafana-data:
```

## Custom Metrics

### Adding Custom Metrics

To add custom metrics to RagServer:

```csharp
// In MetricsService.cs
private readonly Counter<long> _customMetric;

public MetricsService()
{
    _customMetric = _meter.CreateCounter<long>(
        "rag_custom_metric_total",
        description: "Description of custom metric");
}

public void RecordCustomMetric()
{
    _customMetric.Add(1);
}
```

### Exposing Custom Metrics

Ensure metrics are exposed via the metrics endpoint:

```csharp
// In Program.cs or Web/Program.cs
builder.Services.AddMetrics();
builder.Services.AddMetricsTrackingMiddleware();
```

## Best Practices

### 1. Metric Naming

Follow Prometheus naming conventions:
- Use snake_case
- Include unit suffix (`_seconds`, `_bytes`, `_total`)
- Use consistent prefixes (`rag_`)

### 2. Label Cardinality

- Avoid high-cardinality labels (e.g., user IDs)
- Use labels for dimensions that change infrequently
- Keep label combinations manageable

### 3. Recording Rules

Create recording rules for complex queries:

```yaml
groups:
  - name: rag-server-recording
    rules:
      - record: rag:search_latency:p95
        expr: histogram_quantile(0.95, rate(rag_search_duration_seconds_bucket[5m]))
      
      - record: rag:cache_hit_rate
        expr: rate(rag_cache_hits_total[5m]) / (rate(rag_cache_hits_total[5m]) + rate(rag_cache_misses_total[5m]))
```

### 4. Dashboard Organization

Organize dashboards by concern:
- **Overview:** Key metrics at a glance
- **Performance:** Latency, throughput
- **Errors:** Error rates, failures
- **Resources:** CPU, memory, connections

## Troubleshooting

### Metrics Not Appearing

1. Check metrics endpoint: `curl http://localhost:9090/metrics`
2. Verify Prometheus is scraping: Check Prometheus targets page
3. Check network connectivity between services
4. Verify metric names match dashboard queries

### High Memory Usage

1. Reduce scrape frequency
2. Use recording rules for complex queries
3. Increase Prometheus retention settings
4. Archive old data

### Dashboard Not Loading

1. Check data source configuration
2. Verify metric names in queries
3. Check time range settings
4. Review Prometheus logs

## References

- [Prometheus Documentation](https://prometheus.io/docs/)
- [Grafana Documentation](https://grafana.com/docs/grafana/latest/)
- [OpenTelemetry .NET](https://opentelemetry.io/docs/languages/net/)
- [Prometheus Query Language](https://prometheus.io/docs/prometheus/latest/querying/basics/)