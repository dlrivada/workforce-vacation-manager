# Observability Architecture - Vacation Management System

## Overview

The observability architecture of the vacation management system is designed to provide complete visibility into system performance, availability, and behavior. This documentation describes the key components, their configuration, and how they work together to create an integrated monitoring solution.

Note on pilots' runtime evidence:

- .NET API logs at startup the processor count and ThreadPool min/max threads. These logs are useful markers to verify true in-process parallelism on multi-core hosts.
- Node.js API relies on the event loop; CPU usage typically concentrates on a single core unless you explicitly run multiple processes or worker threads.

## Components

The observability solution consists of several interconnected components:

### Prometheus

**Purpose**: Monitoring and alerting system that collects metrics from instrumented services.

**Location**: `observability/prometheus/`

**Key Features**:

- Metric collection via HTTP in standard format
- Time-series storage
- PromQL query engine for data analysis
- Configurable alerts based on metric conditions

### Grafana

**Purpose**: Visualization platform for metrics providing interactive dashboards.

**Location**: `observability/grafana/`

**Key Features**:

- Customizable dashboards
- Support for multiple data sources (Prometheus, Loki)
- Annotations to correlate events with metrics
- Visual alerting system

### Loki

**Purpose**: Log aggregation system enabling search and visualization of logs from all services.

**Location**: `observability/loki/`

**Key Features**:

- Efficient log storage
- Prometheus-like labeling for structured queries
- Integration with Grafana for visualization

### Promtail

**Purpose**: Agent that collects logs from services and sends them to Loki.

**Location**: `observability/promtail/`

**Key Features**:

- Automatic log file discovery
- Labeling based on source and content
- Tracking of rotated files

## Data Flow

1. **Metric Collection**:
   - Services expose `/metrics` endpoints with data in Prometheus format
   - Prometheus scrapes at regular intervals (configured in `prometheus.yml`)
   - Metrics are stored in time-series database

2. **Log Collection**:
   - Services generate logs in structured format (JSON)
   - Promtail watches log files and sends entries to Loki
   - Loki indexes and stores logs with their labels

3. **Visualization**:
   - Grafana queries Prometheus and Loki for data
   - Dashboards transform raw data into useful visualizations
   - Users access Grafana for analysis and monitoring

## Instrumentation

Services are instrumented to generate relevant metrics:

### API (Node.js)

- Uses `prom-client` and `express-prom-bundle` libraries
- Automatic HTTP metrics (counters, histograms)
- Custom metrics for business logic

### Frontend (React)

- Sends user experience metrics through API
- Captures client-side errors

### Database

- MySQL exporter for Prometheus collects database server metrics

## Configuration

### Prometheus

The `prometheus.yml` file defines:

- Scrape interval: 15s
- Target endpoints to monitor
- Alerting rules

### Grafana

Pre-configured with:

- Datasource connections (Prometheus, Loki)
- Provisioned dashboards
- Authentication settings

### Loki

Configured for:

- Log retention policies
- Index optimization
- Label extraction rules

## Available Dashboards

### Operational Health Dashboard

**Purpose**: Daily system monitoring focused on availability, errors, and critical performance metrics.

**Key Panels**:

- Service status
- Database status
- Errors per minute
- Active MySQL connections
- API traffic
- HTTP status codes distribution
- Response times
- CPU usage
- Available vacation slots
- MySQL commands per second

**Use Cases**:

- Daily operations monitoring
- Quick incident detection
- SLA compliance verification

### Limits and Scalability Dashboard

**Purpose**: Analyzes system behavior under different load levels to aid capacity planning.

**Key Panels**:

- Performance vs concurrency
- CPU and memory utilization
- Database load
- Response time distribution
- Garbage collection events
- Network saturation
- Operational capacity
- Scalability forecast

**Use Cases**:

- Capacity planning
- Load testing analysis
- Performance bottleneck identification
- Scalability assessment

### Comparative Dashboard: Node.js vs .NET

**Purpose**: Compares performance between Node.js and .NET API implementations to support informed technology selection decisions.

**Key Panels**:

**Basic Performance Metrics**:

- Requests per second
- Response time (avg, p95, p99)
- CPU usage
- Memory consumption
- Error rate (5xx only, 409 responses are valid business logic)
- Day vs week request distribution
- Startup time
- Memory per request
- CPU per request
- Database queries

**Advanced Concurrency Analysis** (Added after stress testing):

- ⚡ **Multi-core CPU Efficiency**: .NET can utilize multiple cores simultaneously (>100% CPU possible), Node.js is limited to ~1 core. Under high load, .NET scales better using available hardware.
- 🔀 **Concurrency Architecture - ThreadPool vs Event Loop**: .NET uses a scalable ThreadPool with multiple threads (advantage in CPU-bound and high concurrency scenarios). Node.js uses a single-threaded event loop (excellent for I/O-bound tasks). Each excels in its context.
- 📊 **Efficiency per Core - Requests/s per % CPU**: At low-moderate load, Node.js may be more efficient (lower overhead). At high load, .NET leverages multiple cores better. Context determines the winner.
- 🚀 **Latency Under Stress - p95 and p99**: **KEY .NET ADVANTAGE** - Under high load, .NET maintains stable latencies (~100-200ms) while Node.js can degrade significantly (~500-1000ms). .NET's ThreadPool distributes load efficiently.

**Test Script**: `dotnet run --file scripts/EXTREME-load-test.cs` (100 workers, 3 minutes)

Startup log markers to look for (in .NET):

- "Processor count:" N
- "ThreadPool Min (Worker/IO): X/Y"
- "ThreadPool Max (Worker/IO): X/Y"

**Technology Recommendation**:
**✅ .NET is recommended** for this vacation management system due to:

1. **Superior latency stability under stress** - Critical for business applications with concurrent users
2. **Better multi-core utilization** - More efficient use of modern server hardware
3. **Scalable ThreadPool architecture** - Handles concurrency spikes gracefully
4. **Similar efficiency at moderate loads** - No disadvantage in normal operations

Node.js remains competitive for I/O-bound workloads at moderate traffic levels, but .NET's advantages become clear under realistic production conditions with multiple concurrent users.

**Use Cases**:

- Technology decision-making (⭐ Primary use case)
- Performance comparison under stress
- Resource optimization and capacity planning
- Migration planning and ROI analysis

### System Viability Dashboard

**Purpose**: Evaluates overall system viability from technical and business perspectives.

**Key Panels**:

- Validated functional requirements
- Requests by type
- System availability
- Vacation utilization
- Response times by operation
- Error rate
- Slot occupation percentage
- Business model performance

**Use Cases**:

- Production readiness assessment
- Business requirement validation
- Strategic decision support
- Stakeholder reporting

## Access Information

| Tool | Node.js Pilot | .NET Pilot | Port |
|------|---------------|------------|------|
| **API** | <http://localhost:3000> | <http://localhost:5000> | 3000/5000 |
| **Frontend** | <http://localhost:5173> | <http://localhost:5174> | 5173/5174 |
| **Grafana** | <http://localhost:3001> | <http://localhost:3002> | 3001/3002 |
| **Jaeger** | <http://localhost:16686> | <http://localhost:16686> | 16686 |

**Default Grafana Credentials**: admin/admin

## Best Practices

### For Daily Operations

1. **Morning Check**: Review Operational Health Dashboard for overnight issues
2. **Incident Response**: Use logs in Loki to correlate errors with metrics
3. **Capacity Monitoring**: Check Limits Dashboard weekly to anticipate scaling needs

### For Performance Analysis

1. **Baseline Establishment**: Record normal operating metrics for comparison
2. **Load Testing**: Use Artillery tests while monitoring all dashboards
3. **Bottleneck Identification**: Analyze response time distribution and database load

### For Business Reporting

1. **SLA Verification**: Monitor availability and response times
2. **Utilization Metrics**: Track vacation slot usage patterns
3. **Trend Analysis**: Use time-range selectors to identify patterns

## Troubleshooting Common Issues

### High Response Times

1. Check Operational Health Dashboard → Response Times panel
2. Verify database connections in MySQL Connections panel
3. Review logs in Loki for slow queries
4. Check CPU usage for resource saturation

### Service Unavailability

1. Verify Service Status panel in Operational Health
2. Check database connectivity
3. Review recent logs in Loki for errors
4. Verify Docker container status

### Memory Leaks

1. Monitor Memory Usage in Comparative Dashboard over time
2. Check GC Events in Limits Dashboard for excessive collection
3. Review code for resource cleanup issues
4. Analyze heap dumps if needed

## Future Enhancements

- [ ] Add documentation for configured alerts
- [ ] Create troubleshooting guides for common issues
- [ ] Document custom business metrics
- [ ] Develop incident analysis examples using dashboards
- [ ] Add tracing integration with Jaeger
- [ ] Implement log-based alerting

---

*Last updated: September 30, 2025*
