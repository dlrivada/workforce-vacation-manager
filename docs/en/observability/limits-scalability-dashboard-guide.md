# Limits and Scalability Dashboard - Complete Guide

**Dashboard Purpose:** Analyze system behavior under different load levels to aid capacity planning and identify scalability limits.

**Access:** <http://localhost:3001> / <http://localhost:3002> → "Limits and Scalability Analysis"

**Recommended Use:** During load testing and capacity planning exercises.

---

## Dashboard Overview

This dashboard helps you **understand your system's limits** before hitting them in production. Use it during load testing to identify bottlenecks, plan capacity, and validate that your system can handle expected peak loads.

### When to Use This Dashboard

- **Capacity planning** - How much traffic can we handle?
- **Load testing analysis** - Where are the bottlenecks?
- **Scaling decisions** - Do we need more resources?
- **Performance testing** - Is our optimization working?
- **Pre-production validation** - Ready for launch?

---

## Panel Documentation

### Panel 1: Performance vs Concurrency

![Performance vs Concurrency](./images/limits-scalability/01-performance-concurrency.png)

**Purpose:** Shows how throughput and latency change as concurrent load increases.

**Queries:**

```promql
# Throughput
sum(rate(http_requests_total{pilot="nodejs"}[1m]))

# Latency p95
histogram_quantile(0.95, sum(rate(http_request_duration_seconds_bucket[1m])) by (le)) * 1000
```

**What it shows:**

- Two Y-axes: Throughput (left), Latency (right)
- As load increases, watch both metrics

**How to interpret:**

**Healthy scaling:**

- Throughput increases linearly with load
- Latency stays relatively flat
- This means system is scaling well

**Hitting limits:**

- Throughput plateaus (can't go higher)
- Latency starts climbing exponentially
- This is your capacity ceiling

**What to look for:**

- ✅ Node.js: Linear until ~60-80 req/s
- ✅ .NET: Linear until ~100-150 req/s
- ⚠️ Where does each pilot plateau?
- ⚠️ At what point does latency spike?

**Example interpretation:**
> "Node.js maintains linear throughput until 70 req/s, then plateaus. Latency spikes from 50ms to 500ms. This is the single-thread limit. .NET continues scaling to 120 req/s before plateauing, latency stays under 200ms."

**Business value:**
> "We can safely handle 60 concurrent users with Node.js or 100 with .NET before performance degrades."

---

### Panel 2: CPU and Memory Utilization Under Load

![CPU Memory Load](./images/limits-scalability/02-cpu-memory-load.png)

**Purpose:** Track resource consumption as load increases to identify resource bottlenecks.

**Queries:**

```promql
# CPU
rate(container_cpu_usage_seconds_total{name=~".*-api"}[1m]) * 100

# Memory
container_memory_working_set_bytes{name=~".*-api"} / 1024 / 1024
```

**What it shows:**

- CPU percentage (can exceed 100%)
- Memory in MB
- Both metrics over time

**How to interpret:**

**CPU patterns:**

- Node.js caps at ~100% (single core)
- .NET can reach 200-400% (multi-core)
- High CPU with low throughput = inefficiency

**Memory patterns:**

- Gradual increase = normal
- Sudden spikes = GC or memory leak
- Constant growth = memory leak

**What to look for:**

- ✅ CPU scales with throughput
- ✅ Memory stable or sawtooth (GC)
- ⚠️ CPU maxed but low throughput = bottleneck elsewhere
- ⚠️ Memory constantly growing = leak

**Example interpretation:**
> "CPU: Node.js at 95% ceiling, .NET at 220% using 2.2 cores. Memory: Node.js stable at 150MB, .NET 200-250MB with visible GC cycles. Both healthy - .NET using more CPU to achieve higher throughput."

**Capacity decision:**
> "Node.js needs more instances (horizontal scaling). .NET can use bigger machine (vertical scaling)."

---

### Panel 3: Database Load - Queries per Second

![Database Load](./images/limits-scalability/03-database-load.png)

**Purpose:** Identify if database becomes the bottleneck before application does.

**Queries:**

```promql
rate(mysql_global_status_queries[1m])
rate(pg_stat_database_tup_fetched[1m])
```

**What it shows:**

- Database queries per second
- Separate metrics for MySQL and PostgreSQL
- Correlates with API throughput

**How to interpret:**

**Normal ratio:**

- 1 API request = 5-10 DB queries (with pessimistic locking)
- Linear growth with API traffic

**Problem patterns:**

- 1 API request = 50+ queries = N+1 problem
- DB queries plateau while API traffic grows = DB bottleneck
- Slow query accumulation = missing indexes

**What to look for:**

- ✅ Linear growth with API traffic
- ✅ Queries/second matches expected ratio
- ⚠️ Plateau = database capacity limit
- ⚠️ Excessive queries = inefficient code

**Example interpretation:**
> "At 50 API req/s: MySQL handles 300 queries/s, PostgreSQL 250 queries/s. Ratio of 6:1 and 5:1 respectively. Both databases scaling linearly. No bottleneck detected."

**When to worry:**
> "If queries/s plateaus while API traffic still has headroom, database is the bottleneck. Consider connection pool tuning, query optimization, or read replicas."

---

### Panel 4: Response Time Distribution (Heatmap)

![Response Time Heatmap](./images/limits-scalability/04-response-heatmap.png)

**Purpose:** Visualize latency distribution over time to identify patterns and outliers.

**Query:**

```promql
sum(rate(http_request_duration_seconds_bucket[1m])) by (le)
```

**What it shows:**

- Heatmap: Time (X), Latency buckets (Y), Intensity (Color)
- Hot colors = more requests in that latency range
- Shows distribution shift over time

**How to interpret:**

**Good pattern:**

- Tight cluster at low latency (< 100ms)
- Consistent over time
- No outlier bands

**Problem patterns:**

- Vertical bands = periodic slowdowns
- Upward drift = performance degrading
- Multiple clusters = bimodal (fast and slow requests)

**What to look for:**

- ✅ Tight horizontal band (consistent)
- ⚠️ Band widens under load (variance)
- ⚠️ Outlier bands (some requests very slow)
- ⚠️ Upward trend (getting slower)

**Example interpretation:**
> "First minute: tight cluster at 20-40ms. Under stress (minute 2-3): Node.js band spreads to 100-500ms. .NET band widens slightly to 50-150ms. Visual proof of .NET's better stability."

---

### Panel 5: Garbage Collection Events

![GC Events](./images/limits-scalability/05-gc-events.png)

**Purpose:** Monitor GC frequency and impact on performance (primarily for .NET).

**Queries:**

```promql
# .NET GC counts
rate(dotnet_gc_collection_count_total[1m])

# .NET GC pause time
rate(dotnet_gc_pause_duration_seconds[1m])
```

**What it shows:**

- GC events per second (by generation)
- Time spent in GC (pause time)
- Gen0/Gen1/Gen2 collections

**How to interpret:**

**Normal .NET GC:**

- Gen0: Frequent (every few seconds)
- Gen1: Occasional (every few minutes)
- Gen2: Rare (every several minutes)
- Low pause time (< 10ms)

**Problem patterns:**

- Excessive Gen2 collections = memory pressure
- High pause time = GC impacting performance
- Constantly growing = memory leak

**What to look for:**

- ✅ Mostly Gen0/Gen1 collections
- ✅ Gen2 rare and brief
- ✅ Pause time < 10ms
- ⚠️ Frequent Gen2 = heap issues
- ⚠️ Long pauses = GC bottleneck

**Example interpretation:**
> ".NET: Gen0 every 2-3 seconds (normal), Gen1 every 30 seconds, Gen2 every 5 minutes. Pause time averaging 5ms. Healthy GC behavior - no memory pressure."

---

### Panel 6: Network Saturation

![Network Saturation](./images/limits-scalability/06-network-saturation.png)

**Purpose:** Detect if network becomes bottleneck (rare but possible).

**Queries:**

```promql
rate(container_network_receive_bytes_total[1m]) / 1024 / 1024
rate(container_network_transmit_bytes_total[1m]) / 1024 / 1024
```

**What it shows:**

- Network throughput in MB/s
- Incoming and outgoing traffic
- Per container

**How to interpret:**

**Normal levels:**

- < 10 MB/s for typical API traffic
- Receive ≈ Transmit (requests and responses)

**Problem indicators:**

- Plateau at network limit (1 Gbps = 125 MB/s)
- Asymmetric (one direction much higher)
- Drops/errors

**What to look for:**

- ✅ Traffic scales with request rate
- ✅ Well below network capacity
- ⚠️ Plateaus at interface limit
- ⚠️ Large disparity between RX/TX

**Example interpretation:**
> "Peak network: 8 MB/s during extreme load test. Well below 1 Gbps interface limit (125 MB/s). Network is not a bottleneck. CPU/threading is limiting factor."

---

### Panel 7: Operational Capacity Reserve

![Capacity Reserve](./images/limits-scalability/07-capacity-reserve.png)

**Purpose:** Calculate headroom before hitting resource limits.

**Queries:**

```promql
# CPU headroom
100 - (rate(container_cpu_usage_seconds_total[1m]) * 100)

# Memory headroom
(container_spec_memory_limit_bytes - container_memory_working_set_bytes) / 1024 / 1024

# Connection pool available
max_connections - current_connections
```

**What it shows:**

- Remaining capacity before saturation
- Multiple resource dimensions
- How much runway you have

**How to interpret:**

**Healthy reserves:**

- CPU: > 30% available
- Memory: > 512 MB available
- Connections: > 20% available

**Low reserves:**

- CPU: < 10% available = near capacity
- Memory: < 100 MB available = risk of OOM
- Connections: < 5 available = risk of exhaustion

**What to look for:**

- ✅ All reserves > 20%
- ⚠️ Any reserve < 10% = action needed
- ⚠️ Trending toward zero = scale up

**Example interpretation:**
> "Under peak load: Node.js CPU headroom 5% (needs scaling), memory headroom 60% (plenty). .NET CPU headroom 40% (room to grow), memory headroom 30% (acceptable). Node.js at capacity, .NET can handle more."

**Capacity decision:**
> "Deploy 2 more Node.js instances to restore CPU headroom to 50%."

---

### Panel 8: Scalability Forecast

![Scalability Forecast](./images/limits-scalability/08-scalability-forecast.png)

**Purpose:** Predict at what traffic level you'll hit limits.

**Approach:**

- Plots current throughput vs resource usage
- Extrapolates to resource limits
- Shows projected max capacity

**Queries:**

```promql
# Current throughput
sum(rate(http_requests_total[1m]))

# Resource usage trend
predict_linear(cpu_usage[1h], 3600)  # Predicts 1 hour ahead
```

**What it shows:**

- Linear projection of current trends
- Estimated breaking point
- Time/traffic until limits

**How to interpret:**

**Safe zone:**

- Current usage < 50% of projected limit
- Hours/days before hitting capacity

**Warning zone:**

- Current usage 50-80% of projected limit
- Planning needed

**Critical zone:**

- Current usage > 80% of projected limit
- Immediate action required

**What to look for:**

- ✅ Plenty of headroom (< 50% of limit)
- ⚠️ Approaching limits (> 70%)
- ⚠️ Non-linear growth = exponential scaling problem

**Example interpretation:**
> "Current: 50 req/s, CPU at 60%. Linear projection: will hit 100% CPU at 85 req/s. Safe headroom: 35 req/s. If traffic grows 20%/month, we have 6 months before needing to scale."

---

## Using This Dashboard for Capacity Planning

### Step 1: Baseline Current Performance

Run moderate load (50% of expected peak):

- Note throughput achieved
- Note resource utilization
- Note latency percentiles

**Baseline metrics:**

- Throughput: 40 req/s
- CPU: 45%
- Memory: 200 MB
- Latency p95: 60ms

### Step 2: Stress Test to Find Limits

Gradually increase load until performance degrades:

- Watch Performance vs Concurrency panel
- Identify where throughput plateaus
- Note when latency spikes

**Limit metrics:**

- Max throughput: 70 req/s (Node.js), 120 req/s (.NET)
- CPU at limit: 95% (Node.js), 80% (.NET)
- Latency at limit: 500ms (Node.js), 200ms (.NET)

### Step 3: Calculate Safety Margin

Industry standard: Plan for 2X peak expected load

**Example calculation:**

- Expected peak: 50 req/s
- Target capacity: 100 req/s (2X safety)
- Node.js limit: 70 req/s ❌ (insufficient)
- .NET limit: 120 req/s ✅ (adequate)

**Decision:** Use .NET, or deploy 2 Node.js instances

### Step 4: Monitor Reserves

Use Capacity Reserve panel to track headroom:

- Set alerts at < 30% reserve
- Review weekly during growth periods

**Alert thresholds:**

- Warning: < 30% reserve
- Critical: < 15% reserve
- Emergency: < 5% reserve

### Step 5: Plan Scaling Triggers

**Horizontal scaling (add instances):**

- Trigger: CPU > 70% sustained for 5 minutes
- Action: Add 1 instance
- Result: Distribute load, restore reserve

**Vertical scaling (bigger machine):**

- Trigger: Memory > 80% sustained
- Action: Increase memory limit
- Result: More headroom before OOM

---

## Common Bottlenecks and How to Identify Them

### CPU Bottleneck

**Symptoms:**

- CPU at 95-100%
- Throughput plateaued
- Latency climbing

**Seen in:** CPU and Memory panel
**Solution:** Scale horizontally (Node.js) or vertically (.NET)

### Database Bottleneck

**Symptoms:**

- DB queries plateau
- API CPU has headroom
- Connection pool exhausted

**Seen in:** Database Load panel
**Solution:** Optimize queries, add indexes, connection pool tuning

### Memory Bottleneck

**Symptoms:**

- Memory > 90%
- Frequent Gen2 GC
- OOM errors in logs

**Seen in:** GC Events panel
**Solution:** Fix memory leaks, increase heap size, optimize allocations

### Single-Thread Bottleneck (Node.js)

**Symptoms:**

- CPU stuck at ~100%
- Can't scale beyond 1 core
- Latency degrades under load

**Seen in:** Performance vs Concurrency panel
**Solution:** Use .NET (multi-threaded) or deploy multiple Node.js instances

---

## Integration with Load Testing

### Before Load Test

1. Note baseline metrics (idle system)
2. Set time range to "Last 30 minutes"
3. Enable auto-refresh (30s)

### During Load Test

**Watch these panels in order:**

1. Performance vs Concurrency (main indicator)
2. CPU and Memory (resource saturation)
3. Database Load (secondary bottleneck)
4. Response Time Heatmap (user experience)

**Take screenshots at:**

- 25% peak load
- 50% peak load
- 75% peak load
- 100% peak load
- 150% peak load (stress)

### After Load Test

1. Identify where throughput plateaued
2. Calculate max safe capacity (70% of plateau)
3. Determine scaling needed for expected growth
4. Document findings for capacity planning

---

## Troubleshooting with This Dashboard

### Problem: Performance degrades under load

**Investigation steps:**

1. Check Performance vs Concurrency
   - Where does latency spike?
2. Check CPU and Memory
   - Which resource is saturated?
3. Check Database Load
   - Is DB the bottleneck?
4. Check Response Time Heatmap
   - Are all requests slow or just some?

### Problem: Can't reach expected throughput

**Investigation steps:**

1. Check CPU utilization
   - Is CPU maxed out?
2. Check node count
   - Running enough instances?
3. Check database performance
   - Queries fast enough?
4. Check network
   - Any saturation?

### Problem: Inconsistent performance

**Investigation steps:**

1. Check Response Time Heatmap
   - Multiple clusters? (bimodal)
2. Check GC Events
   - GC pauses causing spikes?
3. Check Database Load
   - Slow queries intermittently?
4. Check Capacity Reserve
   - Resource contention?

---

## Key Takeaways

### For Node.js

- **Limit:** ~70 req/s per instance (single-core)
- **Scaling:** Horizontal (more instances)
- **Bottleneck:** CPU (single thread)
- **Recommendation:** Good for <50 req/s sustained

### For .NET

- **Limit:** ~120 req/s per instance (multi-core)
- **Scaling:** Vertical or horizontal
- **Bottleneck:** None until high load
- **Recommendation:** Better for high concurrency

### General Wisdom
>
> "Load test until something breaks, then plan to operate at 50% of that limit."

> "If a resource is at 80%, you're one traffic spike away from an outage."

> "Scalability isn't about handling peak load - it's about handling 2X peak load comfortably."

---

*Last updated: October 3, 2025*
