# Grafana Dashboards - Complete Documentation Index

**Purpose:** Central index for all Grafana dashboard documentation with quick navigation and use-case mapping.

---

## 📊 Available Dashboards

### 1. [Node.js vs .NET Comparative Analysis](./comparative-dashboard-guide.md) ⭐

**Primary use case:** Technology decision-making

**When to use:**

- Before production deployment (validate technology choice)
- During stress testing (compare performance under load)
- For stakeholder presentations (show measurable differences)

**Key panels:** 9 panels covering basic metrics + advanced concurrency analysis

**Main insight:** Proves .NET's 5-10X latency advantage under concurrent load

**Time to review:** 10-15 minutes

**Screenshot locations:** `docs/en/observability/images/comparative-dashboard/01-*.png` through `09-*.png`

---

### 2. [Operational Health Dashboard](./operational-health-dashboard-guide.md)

**Primary use case:** Daily operations monitoring

**When to use:**

- Morning health checks
- Incident response (first dashboard to check)
- During deployments (monitor impact)
- Shift handoffs

**Key panels:** 12 panels covering service status, errors, performance, and business metrics

**Main insight:** Quick health check - are all services green?

**Time to review:** 5 minutes

**Screenshot locations:** `docs/en/observability/images/operational-health/01-*.png` through `12-*.png`

---

### 3. [Limits and Scalability Analysis](./limits-scalability-dashboard-guide.md)

**Primary use case:** Capacity planning

**When to use:**

- Load testing analysis
- Capacity planning exercises
- Scaling decisions
- Performance optimization
- Pre-production validation

**Key panels:** 8 panels covering performance limits, resource usage, and forecasting

**Main insight:** Where are the bottlenecks and when will we hit capacity?

**Time to review:** 15-20 minutes during load test

**Screenshot locations:** `docs/en/observability/images/limits-scalability/01-*.png` through `08-*.png`

---

### 4. [System Viability Assessment](./viability-dashboard-guide.md)

**Primary use case:** Production readiness decision

**When to use:**

- Pre-production review
- Stakeholder presentations
- Requirement validation
- ROI justification
- Executive reporting

**Key panels:** 10 panels covering functional requirements, business value, and technical validation

**Main insight:** Is the system ready for production? (Go/No-Go decision)

**Time to review:** 10 minutes (3 minutes for exec summary)

**Screenshot locations:** `docs/en/observability/images/viability-dashboard/01-*.png` through `10-*.png`

---

## 🎯 Use Case → Dashboard Quick Reference

### I need to... → Use this dashboard

| Use Case | Primary Dashboard | Supporting Dashboard |
|----------|-------------------|---------------------|
| **Make technology decision** | Comparative Analysis | Limits & Scalability |
| **Daily health check** | Operational Health | - |
| **Respond to incident** | Operational Health | Comparative (if performance) |
| **Plan capacity** | Limits & Scalability | Operational Health |
| **Validate production ready** | System Viability | All others |
| **Present to executives** | System Viability | Comparative (brief) |
| **Demonstrate .NET advantages** | Comparative Analysis | - |
| **Optimize performance** | Limits & Scalability | Comparative |
| **Validate requirements** | System Viability | - |
| **Troubleshoot errors** | Operational Health | - |
| **Forecast scaling needs** | Limits & Scalability | - |
| **Show business value** | System Viability | Operational Health |

---

## 📸 Screenshot Naming Convention

All screenshots follow this pattern:

```
docs/en/observability/images/{dashboard-name}/{panel-number}-{panel-name}.png
```

### Directory Structure

```
docs/en/observability/images/
├── comparative-dashboard/
│   ├── 01-requests-per-second.png
│   ├── 02-avg-response-time.png
│   ├── 03-cpu-usage.png
│   ├── 04-memory-usage.png
│   ├── 05-error-rate.png
│   ├── 06-multicore-efficiency.png
│   ├── 07-concurrency-architecture.png
│   ├── 08-efficiency-per-core.png
│   └── 09-latency-stress.png
│
├── operational-health/
│   ├── 01-legacy-status.png
│   ├── 02-nodejs-status.png
│   ├── 03-dotnet-status.png
│   ├── 04-database-status.png
│   ├── 05-mysql-connections.png
│   ├── 06-errors-per-minute.png
│   ├── 07-api-traffic.png
│   ├── 08-status-codes.png
│   ├── 09-response-times.png
│   ├── 10-cpu-usage.png
│   ├── 11-available-slots.png
│   └── 12-mysql-commands.png
│
├── limits-scalability/
│   ├── 01-performance-concurrency.png
│   ├── 02-cpu-memory-load.png
│   ├── 03-database-load.png
│   ├── 04-response-heatmap.png
│   ├── 05-gc-events.png
│   ├── 06-network-saturation.png
│   ├── 07-capacity-reserve.png
│   └── 08-scalability-forecast.png
│
└── viability-dashboard/
    ├── 01-functional-requirements.png
    ├── 02-requests-by-type.png
    ├── 03-system-availability.png
    ├── 04-slot-utilization.png
    ├── 05-response-times-operation.png
    ├── 06-error-rate-pilot.png
    ├── 07-slot-occupation.png
    ├── 08-fair-distribution.png
    ├── 09-concurrency-validation.png
    └── 10-idempotency-validation.png
```

---

## 🚀 Quick Start Guide

### For Daily Operations Team

**Morning Routine (5 min):**

1. Open [Operational Health Dashboard](./operational-health-dashboard-guide.md)
2. Check top row: All services green? ✅
3. Check error panel: Any red? Investigate
4. Done ✅

### For Performance Engineers

**Load Test Routine (30 min):**

1. Run test: `dotnet run --file scripts/EXTREME-load-test.cs`
2. Open [Comparative Analysis Dashboard](./comparative-dashboard-guide.md)
3. Watch Panel 9 (Latency p95/p99) - KEY METRIC
4. Open [Limits & Scalability Dashboard](./limits-scalability-dashboard-guide.md)
5. Identify bottlenecks in Panel 1 (Performance vs Concurrency)
6. Document findings

### For Technical Leads

**Production Readiness Review (15 min):**

1. Open [System Viability Dashboard](./viability-dashboard-guide.md)
2. Verify Panel 1: All requirements green? ✅
3. Check Panel 3: Uptime > 99.5%? ✅
4. Verify Panel 6: Error rate 0%? ✅
5. Validate Panel 9: Zero duplicates? ✅
6. Decision: Go/No-Go

### For Executives

**Business Review (3 min):**

1. Open [System Viability Dashboard](./viability-dashboard-guide.md)
2. Show Panel 1: All features working ✅
3. Show Panel 3: 99.95% uptime ✅
4. Show Panel 6: 0% errors vs legacy 2% ✅
5. Message: "System works, is reliable, employees using it."

---

## 📋 Common Dashboard Workflows

### Workflow: Technology Decision

**Goal:** Choose between Node.js and .NET for production

**Steps:**

1. Run stress test (`dotnet run --file scripts/EXTREME-load-test.cs`)
2. Open [Comparative Dashboard](./comparative-dashboard-guide.md)
3. Focus on Panel 9: Latency under stress
   - .NET: 100-200ms ✅
   - Node.js: 500-1000ms ⚠️
4. Review Panel 6: Multi-core usage
   - .NET: 200%+ (multiple cores) ✅
   - Node.js: ~100% (single core limit) ⚠️
5. **Decision:** .NET recommended (5-10X better latency under realistic load)

**Time:** 10 minutes

---

### Workflow: Incident Response

**Goal:** Quickly identify and resolve production issue

**Steps:**

1. Alert fires → Open [Operational Health Dashboard](./operational-health-dashboard-guide.md)
2. Check Panel 1-3: Which pilot is red?
3. Check Panel 6: Error rate spiking?
4. Check Panel 4: Database down?
5. Check Panel 9: Latency elevated?
6. Diagnose: Application bug vs Infrastructure issue
7. Take action based on findings

**Time:** 2-3 minutes to triage

---

### Workflow: Capacity Planning

**Goal:** Determine when to scale and by how much

**Steps:**

1. Run load test with increasing traffic
2. Open [Limits & Scalability Dashboard](./limits-scalability-dashboard-guide.md)
3. Panel 1: Note where throughput plateaus
   - Node.js: ~70 req/s
   - .NET: ~120 req/s
4. Panel 7: Check capacity reserve
   - How much headroom remaining?
5. Panel 8: Review forecast
   - When will we hit limits?
6. **Decision:** Scale when reserve < 30%

**Time:** 20 minutes during load test

---

### Workflow: Stakeholder Presentation

**Goal:** Show business value and system readiness

**Steps:**

1. Open [System Viability Dashboard](./viability-dashboard-guide.md)
2. **Slide 1 (30s):** Panel 1 - All features validated ✅
3. **Slide 2 (30s):** Panel 3 - 99.95% uptime ✅
4. **Slide 3 (1m):** Panel 6 - Error comparison (Legacy 2% vs New 0%) ✅
5. Open [Comparative Dashboard](./comparative-dashboard-guide.md)
6. **Slide 4 (1m):** Panel 9 - Latency advantage (5-10X better) ✅
7. **Conclusion:** "Works, reliable, fast, employees using it. Ready for production."

**Time:** 3-4 minutes presentation

---

## 🔧 How to Capture Screenshots

### Preparation

1. **Run stress test:**

   ```powershell
   dotnet run --file scripts/EXTREME-load-test.cs
   ```

2. **Wait for steady state:**
   - Let test run 1-2 minutes
   - Capture during peak stress (minute 2-3)

3. **Open Grafana:**
   - URL: <http://localhost:3002>
   - Navigate to dashboard

### Capture Settings

**Browser setup:**

- Full screen mode (F11)
- Hide bookmarks bar
- Zoom: 100% (Ctrl+0)
- Dark theme (matches dashboard)

**Screenshot tool:**

- Windows: Win+Shift+S (Snipping Tool)
- Or: Browser extension (FireShot, Awesome Screenshot)
- Format: PNG
- Quality: High

### What to Capture

**For each panel:**

1. Include panel title
2. Include time range indicator
3. Include legend (if present)
4. Include axes labels
5. Crop tightly around panel
6. Show data during interesting moment (peak load)

**Timing:**

- Comparative Dashboard: During stress test (minute 2-3)
- Operational Health: During normal traffic
- Limits & Scalability: During load test ramp-up
- Viability: After test complete (showing results)

### File Naming

Follow exact convention:

```
{panel-number}-{descriptive-name}.png
```

Examples:

- ✅ `01-requests-per-second.png`
- ✅ `09-latency-stress.png`
- ❌ `panel1.png`
- ❌ `Screenshot 2025-10-03.png`

### Verification

After capturing, verify:

- [ ] Readable text (not too small)
- [ ] Clear axes labels
- [ ] Visible legend
- [ ] Data visible (not blank panel)
- [ ] Correct filename
- [ ] Saved in correct directory

---

## 📚 Additional Resources

### Related Documentation

- [Observability Overview](./overview.md) - High-level architecture
- [Performance Testing Guide](../guides/performance-testing.md) - How to run tests
- [Performance Results](../benchmarks/PERFORMANCE_RESULTS.md) - Benchmark data
- [Architecture Overview](../architecture/OVERVIEW.md) - System design

### Scripts

- `dotnet run --file scripts/EXTREME-load-test.cs` - Stress test for Comparative Dashboard
- `dotnet run --file scripts/generate-load-all-pilots.cs` - General load for other dashboards
- `scripts/DEMO-INSTRUCCIONES.md` - Demo instructions

### Dashboards Access

| Dashboard | Node.js Grafana | .NET Grafana |
|-----------|-----------------|--------------|
| Comparative | <http://localhost:3001> | <http://localhost:3002> |
| Operational | <http://localhost:3001> | <http://localhost:3002> |
| Limits | <http://localhost:3001> | <http://localhost:3002> |
| Viability | <http://localhost:3001> | <http://localhost:3002> |

**Note:** Both Grafana instances show same dashboards (data from both pilots)

---

## 🎯 Summary: Which Dashboard When?

```
┌─────────────────────────────────────────────────┐
│  Your Question         →   Dashboard to Use      │
├─────────────────────────────────────────────────┤
│  Is system healthy?    →   Operational Health    │
│  Which tech to use?    →   Comparative Analysis  │
│  Ready for prod?       →   System Viability      │
│  Where's the limit?    →   Limits & Scalability  │
│  Why is it slow?       →   Comparative + Limits  │
│  How to scale?         →   Limits & Scalability  │
│  Does it work?         →   System Viability      │
│  Show business value   →   System Viability      │
└─────────────────────────────────────────────────┘
```

**Quick decision tree:**

1. **Daily ops?** → Operational Health
2. **Load testing?** → Limits & Scalability
3. **Choosing tech?** → Comparative Analysis
4. **Deploying to prod?** → System Viability
5. **Presenting to execs?** → System Viability → Comparative (brief)

---

**Remember:**

- Capture screenshots during **active load** for best visuals
- Use **exact file naming convention** for documentation to work
- **Comparative Dashboard Panel 9** is the KEY metric for .NET recommendation

---

*Last updated: October 3, 2025*
