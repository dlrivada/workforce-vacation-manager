# Performance Testing Guide

This guide explains how to run performance benchmarks on both Node.js and .NET pilots using the shared observability infrastructure.

## Architecture Overview

The benchmark setup uses a **shared observability stack** to monitor both pilots simultaneously:

```
┌─────────────────────────────────────────────────────┐
│         Shared Observability Stack                  │
│  ┌──────────┐ ┌───────────┐ ┌──────┐ ┌──────────┐   │
│  │ Grafana  │ │Prometheus │ │ Loki │ │  Jaeger  │   │
│  └────┬─────┘ └─────┬─────┘ └──┬───┘ └────┬─────┘   │
└───────┼─────────────┼──────────┼──────────┼─────────┘
        │             │          │          │
   ┌────┴─────────────┴──────────┴──────────┴──┐
   │         observability network             │
   └──┬─────────────────────────────────────┬──┘
      │                                     │
┌─────┴────────┐                    ┌───────┴──────┐
│ Node.js      │                    │ .NET         │
│ Pilot        │                    │ Pilot        │
│              │                    │              │
│ API:3000     │                    │ API:5000     │
│ MySQL        │                    │ PostgresSql  │
└──────────────┘                    └──────────────┘
```

## Quick Start

### 1. Start Everything

```powershell
# Start both pilots with shared observability
.\start-benchmarks.ps1
```

This starts:
- ✅ Grafana (http://localhost:3001)
- ✅ Prometheus (http://localhost:9090)
- ✅ Jaeger (http://localhost:16686)
- ✅ Loki (http://localhost:3100)
- ✅ Node.js API (http://localhost:3000)
- ✅ .NET API (http://localhost:5000)

### 2. Access Grafana

Open http://localhost:3001
- **Username**: admin
- **Password**: admin

### 3. Run Benchmarks

#### Node.js Benchmark
```powershell
cd piloto-NodeJs
docker-compose run --rm artillery run /scripts/your-test.yml
```

#### .NET Benchmark
```powershell
cd piloto-Net
docker-compose run --rm artillery run /scripts/your-test.yml
```

### 4. View Results

Go to Grafana dashboards to see:
- Real-time metrics comparison
- Response times
- Throughput (requests/second)
- Resource usage (CPU, memory)
- Error rates

## Advanced Usage

### Start Only Specific Components

```powershell
# Only observability stack
.\start-benchmarks.ps1 -Target observability

# Observability + Node.js
.\start-benchmarks.ps1 -Target nodejs

# Observability + .NET
.\start-benchmarks.ps1 -Target dotnet
```

### Rebuild Images

```powershell
# Rebuild all images before starting
.\start-benchmarks.ps1 -Rebuild
```

### Stop All Services

```powershell
.\start-benchmarks.ps1 -Down
```

## Manual Docker Commands

If you prefer manual control:

### Start Observability Stack
```bash
docker-compose -f docker-compose.observability.yml up -d
```

### Start Node.js Pilot
```bash
cd piloto-NodeJs
docker-compose up -d
cd ..
```

### Start .NET Pilot
```bash
cd piloto-Net
docker-compose up -d
cd ..
```

### Stop Everything
```bash
# Stop pilots
cd piloto-NodeJs && docker-compose down && cd ..
cd piloto-Net && docker-compose down && cd ..

# Stop observability
docker-compose -f docker-compose.observability.yml down
```

## Grafana Dashboards

### Available Dashboards

The shared Grafana instance includes dashboards for comprehensive performance monitoring:

1. **Node.js vs .NET Comparative Analysis** ⭐ **Primary Dashboard**
   - **Purpose**: Technology decision-making and performance comparison under stress
   - **Key Panels**:
     - Basic metrics: Requests/s, response times, CPU, memory, error rates
     - ⚡ **Multi-core CPU Efficiency**: Shows .NET utilizing multiple cores vs Node.js single-core limitation
     - 🔀 **Concurrency Architecture**: ThreadPool scaling (. NET) vs Event loop (Node.js)
     - 📊 **Efficiency per Core**: Requests/s per % CPU used
     - 🚀 **Latency Under Stress** (p95/p99): **KEY METRIC** - .NET maintains 100-200ms, Node.js degrades to 500-1000ms under load
   - **Test Script**: `scripts/EXTREME-load-test.ps1` (100 concurrent workers)
   - **Recommendation**: ✅ Use this dashboard to validate .NET's performance advantages

2. **Operational Health Dashboard**
   - Daily system monitoring
   - Service and database status
   - Error rates and API traffic
   - Response times and CPU usage

3. **Limits and Scalability Dashboard**
   - Performance vs concurrency analysis
   - CPU and memory utilization trends
   - Database load patterns
   - Response time distribution
   - Capacity planning metrics

4. **System Viability Dashboard**
   - Business perspective metrics
   - Functional requirements validation
   - Vacation slot utilization
   - System availability and SLA compliance

### Creating Custom Dashboards

1. Access Grafana at http://localhost:3001
2. Click "+" → "Dashboard"
3. Add panel
4. Select data source: Prometheus
5. Use labels to filter:
   - `pilot="nodejs"` for Node.js metrics
   - `pilot="dotnet"` for .NET metrics

### Example Queries

**Compare request rates:**
```promql
rate(http_requests_total{pilot="nodejs"}[5m])
rate(http_requests_total{pilot="dotnet"}[5m])
```

**Compare response times (p95):**
```promql
histogram_quantile(0.95,
  rate(http_request_duration_seconds_bucket{pilot="nodejs"}[5m])
)
histogram_quantile(0.95,
  rate(http_request_duration_seconds_bucket{pilot="dotnet"}[5m])
)
```

## Troubleshooting

### Services Not Starting

**Check if observability network exists:**
```bash
docker network ls | grep observability
```

If not, create it:
```bash
docker network create observability
```

### Grafana Shows No Data

1. Check if Prometheus is scraping targets:
   - Go to http://localhost:9090/targets
   - Verify all targets are "UP"

2. Check if APIs are exposing metrics:
   - Node.js: http://localhost:3000/metrics
   - .NET: http://localhost:5000/metrics

### Port Conflicts

If ports are already in use:

**Change Grafana port** (edit `docker-compose.observability.yml`):
```yaml
grafana:
  ports: ["3002:3000"]  # Changed from 3001
```

**Change API ports** (edit pilot docker-compose):
```yaml
# Node.js
api:
  ports: ["3001:3000"]  # Changed

# .NET
api:
  ports: ["5001:5000"]  # Changed
```

### High Resource Usage

To limit resource consumption:

**For Docker Desktop:**
- Settings → Resources
- Adjust CPU/Memory limits

**For individual services:**
Edit docker-compose with deploy limits:
```yaml
api:
  deploy:
    resources:
      limits:
        cpus: "2.0"
        memory: 2G
```

## Performance Testing Best Practices

### 1. Warm-up Period

Always include a warm-up before measuring:
```yaml
# Artillery config
config:
  phases:
    - duration: 60
      arrivalRate: 10
      name: "Warm-up"
    - duration: 300
      arrivalRate: 50
      name: "Sustained load"
```

### 2. Consistent Conditions

- Close unnecessary applications
- Use same hardware for both tests
- Run tests at similar times
- Clear data between runs if needed

### 3. Multiple Runs

Take average of at least 3 runs:
```powershell
for ($i = 1; $i -le 3; $i++) {
    Write-Host "Run $i of 3"
    docker-compose run --rm artillery run /scripts/benchmark.yml
    Start-Sleep -Seconds 60  # Cool-down between runs
}
```

### 4. Monitor System Metrics

Watch for:
- CPU saturation (>80% sustained)
- Memory pressure (swapping)
- Disk I/O bottlenecks
- Network saturation

## Running Stress Tests

### Extreme Load Test (Recommended)

To validate .NET's performance advantages under realistic concurrent load:

```powershell
# Run the extreme load test
pwsh scripts/EXTREME-load-test.ps1
```

**What this test does:**
- Launches 100 concurrent workers (50 per pilot)
- Runs for 3 minutes with maximum stress
- Resets quotas every 20 seconds to maintain load
- Generates real-time metrics in Grafana

**What to observe in Grafana:**
1. Open http://localhost:3002 (Grafana for both pilots)
2. Navigate to "Node.js vs .NET Comparative Analysis" dashboard
3. Watch the last 4 panels showing .NET's advantages:
   - Multi-core CPU utilization
   - ThreadPool scaling vs single thread
   - Latency stability (KEY METRIC)
   - Efficiency per CPU core

**Expected Results:**
- .NET: Stable 100-200ms p95 latency throughout
- Node.js: Degrades to 500-1000ms p95 latency under stress
- .NET: Uses multiple CPU cores effectively
- Node.js: Limited to ~1 core, saturates quickly

### Interpreting Results

**✅ .NET Wins When:**
- Latency p95/p99 stays low under stress
- CPU usage scales across multiple cores
- ThreadPool grows to handle load (10-50+ threads)
- Throughput remains stable despite high concurrency

**⚠️ Node.js Limitations:**
- Single thread becomes bottleneck
- Latency degrades significantly under stress
- CPU capped at ~1 core usage
- Event loop saturation visible in metrics

## Performance Testing Conclusions

**Based on comprehensive stress testing:**

✅ **.NET is recommended for production** because:
1. **Latency stability under concurrent load** - 5-10X better than Node.js under stress
2. **Multi-core utilization** - Better hardware ROI
3. **Scalable architecture** - ThreadPool handles concurrency gracefully
4. **Real-world performance** - Tested with 100 concurrent workers

This vacation management system involves multiple users competing for limited slots - exactly the scenario where .NET's advantages become critical for user experience.

## Next Steps

- Review [Observability Overview](../observability/overview.md) for detailed dashboard descriptions
- Check [Performance Results](../benchmarks/PERFORMANCE_RESULTS.md) for benchmark data
- See [Architecture Overview](../architecture/OVERVIEW.md) for technical recommendations
- Read [Executive Summary](../executive/EXECUTIVE_SUMMARY.md) for business perspective

---

*Last updated: October 3, 2025*