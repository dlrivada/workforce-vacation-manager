# Operational Health Dashboard - Complete Guide

**Dashboard Purpose:** Daily system monitoring focused on availability, errors, and critical performance metrics.

**Access:** <http://localhost:3001> (Node.js) / <http://localhost:3002> (.NET) → "Vacation System - Operational Health"

**Refresh Rate:** 10 seconds (auto-refresh)

---

## Dashboard Overview

This is your **daily operations dashboard** - the first thing to check every morning and during incidents. It provides a quick health check across all three pilots (Legacy, Node.js, .NET) and highlights any issues requiring immediate attention.

### When to Use This Dashboard

- **Daily morning check** - Verify overnight operations
- **Incident response** - First stop when alerts fire
- **During deployments** - Monitor impact of changes
- **Shift handoffs** - Quick status overview for new team members
- **SLA reporting** - Track uptime and error rates

---

## Top Row: Service Status Indicators

### Panel 1: 🚦 Pilot-0 (Legacy) - ESTADO

![Legacy Status](./images/operational-health/01-legacy-status.png)

**Query:**

```promql
(sum(allocation_errors_total{type="duplicate_idempotency",pilot="legacy"}) > 0)
or (sum(overbookings_detected{pilot="legacy"}) > 0)
or (sum(rate(http_requests_total{pilot="legacy",status_code=~"5.."}[1m])) > 0.1)
or ((1 - up{job="legacy-api"}) > 0)
```

**What it shows:**

- Large colored box: Green (✅ OK) or Red (❌ PROBLEMA)
- Checks 4 conditions:
  1. Duplicate idempotency errors
  2. Overbooking detected
  3. Error rate > 10%
  4. Service down

**How to interpret:**

- **Green (0):** All checks passed - legacy system healthy
- **Red (1+):** At least one check failed - investigation needed

**Why it matters:**

- Shows baseline problems in legacy implementation
- Used to demonstrate issues new pilots solve
- Should typically show red (it's the "bad" example)

**What to look for:**

- ⚠️ Red is expected (demonstrates problems)
- ✅ Green means no active issues detected
- Use for comparison with new pilots

**Example interpretation:**
> "Legacy pilot shows ❌ PROBLEMA - expected. This demonstrates the overbooking and race condition issues the new pilots solve."

---

### Panel 2: 🚦 Node.js - ESTADO

![Node.js Status](./images/operational-health/02-nodejs-status.png)

**Query:**

```promql
(sum(rate(http_requests_total{pilot="nodejs",status_code=~"5.."}[1m])) > 0.1)
or ((1 - up{job="nodejs-api"}) > 0)
or vector(0)
```

**What it shows:**

- Large colored box with status
- Checks 2 conditions:
  1. Error rate > 10%
  2. Service down

**How to interpret:**

- **✅ OK (Green):** Service healthy, error rate acceptable
- **❌ PROBLEMA (Red):** Service down or high error rate

**Why it matters:**

- Primary health indicator for Node.js pilot
- Immediate visibility of critical issues
- Part of SLA monitoring

**What to look for:**

- ✅ Should be green during normal operations
- ⚠️ Red = immediate investigation needed
- Check during and after deployments

**Common scenarios:**

- **Red after deployment:** Rollback may be needed
- **Red during high traffic:** Capacity issue
- **Intermittent red:** Network or infrastructure problem

**Example interpretation:**
> "Node.js pilot shows ✅ OK - service running normally with error rate < 0.1%."

---

### Panel 3: 🚦 .NET - ESTADO

![.NET Status](./images/operational-health/03-dotnet-status.png)

**Query:**

```promql
(sum(rate(http_request_duration_seconds_count{job="dotnet-api",code=~"5.."}[1m])) > 0.1)
or ((1 - up{job="dotnet-api"}) > 0)
or vector(0)
```

**What it shows:**

- Same as Node.js status panel
- Monitors .NET-specific metrics

**How to interpret:**

- Identical logic to Node.js panel
- Green = healthy, Red = problem

**Why it matters:**

- Primary health indicator for .NET pilot
- Should match Node.js status under normal conditions
- Differences indicate pilot-specific issues

**What to look for:**

- ✅ Should match Node.js status (both green)
- ⚠️ If one is red and other green = pilot-specific issue
- Both red = infrastructure problem

**Example interpretation:**
> ".NET pilot shows ✅ OK - both pilots healthy. System ready for production traffic."

---

## Row 2: Database Health

### Panel 4: Database Status

![Database Status](./images/operational-health/04-database-status.png)

**Query:**

```promql
# MySQL (Node.js)
mysql_up{instance=~"mysql.*"}

# PostgreSQL (.NET)
pg_up{instance=~"postgres.*"}

# MongoDB (Legacy)
mongodb_up{instance=~"mongo.*"}
```

**What it shows:**

- 1 = Database UP
- 0 = Database DOWN
- One line per database

**How to interpret:**

- **All lines at 1:** All databases healthy
- **Any line at 0:** That database is down
- **Missing line:** Monitoring not working or DB never started

**Why it matters:**

- APIs depend on databases - if DB down, API will fail
- Early warning before API status turns red
- Helps pinpoint issues (app vs database)

**What to look for:**

- ✅ Three horizontal lines at 1 (MySQL, PostgreSQL, MongoDB)
- ⚠️ Drop to 0 = database restart or failure
- Gaps = monitoring issue

**Common scenarios:**

- **One DB drops:** That pilot will fail health checks
- **All DBs drop:** Infrastructure issue (Docker, network)
- **DB up but API red:** Application-level issue

**Example interpretation:**
> "All three databases showing UP (1). Infrastructure healthy, databases responding to health checks."

---

### Panel 5: Active MySQL Connections

![MySQL Connections](./images/operational-health/05-mysql-connections.png)

**Query:**

```promql
mysql_global_status_threads_connected{instance=~"mysql.*"}
```

**What it shows:**

- Number of active connections to MySQL
- Real-time count
- Trends over time

**How to interpret:**

- **Normal:** 10-50 connections during active use
- **High:** 100+ connections (check for connection leaks)
- **Zero:** Database idle or monitoring issue

**Why it matters:**

- Too many connections = potential connection pool exhaustion
- Growing trend = connection leak in application
- Zero during traffic = configuration problem

**What to look for:**

- ✅ Stable line correlating with traffic
- ⚠️ Constantly growing line = leak
- ⚠️ Sudden spike = connection storm

**Common scenarios:**

- **During stress test:** Spikes to 50-100 (normal)
- **Gradually climbing:** Connection leak - restart API
- **Flat at zero during traffic:** Misconfigured connection string

**Example interpretation:**
> "MySQL connections stable at ~25 during moderate traffic. Connection pool healthy, no leaks detected."

---

## Row 3: Error Tracking

### Panel 6: Errors per Minute

![Errors per Minute](./images/operational-health/06-errors-per-minute.png)

**Query:**

```promql
# Legacy
sum(rate(http_requests_total{pilot="legacy",status_code=~"5.."}[1m])) * 60

# Node.js
sum(rate(http_requests_total{pilot="nodejs",status_code=~"5.."}[1m])) * 60

# .NET
sum(rate(http_request_duration_seconds_count{job="dotnet-api",code=~"5.."}[1m])) * 60
```

**What it shows:**

- Count of 5xx server errors per minute
- One line per pilot
- Does NOT include 409 (business logic)

**How to interpret:**

- **Zero:** Perfect (goal)
- **< 1 per minute:** Excellent
- **1-10 per minute:** Investigate
- **> 10 per minute:** Critical issue

**Why it matters:**

- Server errors = broken functionality
- Impacts user experience directly
- SLA metric (error budget)

**What to look for:**

- ✅ Legacy line may show errors (expected)
- ✅ Node.js and .NET should be at zero
- ⚠️ Spikes correlate with deployments or load

**Common scenarios:**

- **Legacy high, others zero:** Validates new pilots work
- **All spike together:** Database or infrastructure issue
- **One pilot spikes:** Pilot-specific bug

**Example interpretation:**
> "Legacy pilot: 5 errors/min (race conditions). Node.js and .NET: 0 errors/min. New pilots successfully eliminate concurrency bugs."

---

### Panel 7: API Traffic (Requests/Minute)

![API Traffic](./images/operational-health/07-api-traffic.png)

**Query:**

```promql
# Legacy
sum(rate(http_requests_total{pilot="legacy"}[1m])) * 60

# Node.js
sum(rate(http_requests_total{pilot="nodejs"}[1m])) * 60

# .NET
sum(rate(http_request_duration_seconds_count{job="dotnet-api"}[1m])) * 60
```

**What it shows:**

- Total requests per minute (all status codes)
- Includes 200, 409, 5xx - everything
- Traffic volume indicator

**How to interpret:**

- **Normal operations:** 10-100 req/min
- **Load testing:** 1000-6000 req/min
- **Zero:** No traffic (idle or problem)

**Why it matters:**

- Context for other metrics
- Capacity planning baseline
- Traffic pattern analysis

**What to look for:**

- ✅ Similar patterns across pilots during tests
- ✅ Spikes correspond to test starts
- ⚠️ One pilot much lower = routing issue

**Common scenarios:**

- **All pilots similar:** Load balanced correctly
- **One pilot much higher:** Misconfigured load balancer
- **Sudden drop to zero:** Service crashed

**Example interpretation:**
> "During stress test: All three pilots processing ~3000 req/min. Traffic distributed evenly across pilots."

---

## Row 4: Status Code Distribution

### Panel 8: HTTP Status Codes

![Status Codes Distribution](./images/operational-health/08-status-codes.png)

**Query:**

```promql
# Multiple queries, one per status code
sum(rate(http_requests_total{pilot="nodejs",status_code="200"}[1m]))
sum(rate(http_requests_total{pilot="nodejs",status_code="409"}[1m]))
sum(rate(http_requests_total{pilot="nodejs",status_code="400"}[1m]))
# ... etc for each code and pilot
```

**What it shows:**

- Stacked area chart
- Different colors for each status code
- Proportions over time

**How to interpret:**

- **200 (Green):** Successful requests
- **409 (Yellow):** No slots available (business logic, not error)
- **400 (Orange):** Client errors (bad requests)
- **500 (Red):** Server errors (problems)

**Why it matters:**

- Visualizes request outcomes
- Distinguishes errors from valid rejections
- Pattern analysis (e.g., when 409s increase)

**What to look for:**

- ✅ Mostly green (200s)
- ✅ Some yellow (409s) during high load - normal
- ⚠️ Any red (500s) - investigate
- Pattern: 409s increase as slots fill up

**Common scenarios:**

- **Mostly green:** Low contention for slots
- **Yellow increases:** Slots filling up (expected)
- **Red appears:** Server-side bugs

**Example interpretation:**
> "70% green (200 OK), 30% yellow (409 FULL). No red (500s). Healthy - slots being consumed as expected."

---

## Row 5: Performance Metrics

### Panel 9: Response Times (p50, p95, p99)

![Response Times](./images/operational-health/09-response-times.png)

**Query:**

```promql
# p50 (median)
histogram_quantile(0.50, sum(rate(http_request_duration_seconds_bucket{pilot="nodejs"}[1m])) by (le)) * 1000

# p95
histogram_quantile(0.95, ...) * 1000

# p99
histogram_quantile(0.99, ...) * 1000
```

**What it shows:**

- Three lines per pilot (p50, p95, p99)
- Latency in milliseconds
- Percentile meaning:
  - p50: 50% of requests faster than this (median)
  - p95: 95% faster than this
  - p99: 99% faster than this

**How to interpret:**

- **p50 < 50ms:** Excellent
- **p95 < 100ms:** Good
- **p99 < 200ms:** Acceptable
- **p99 > 500ms:** Problem

**Why it matters:**

- SLA targets often based on p95/p99
- Shows worst-case user experience
- Early warning of performance degradation

**What to look for:**

- ✅ p99 staying under 200ms
- ⚠️ Gap widening between p50 and p99 (variance)
- ⚠️ All percentiles rising together (general slowdown)

**Common scenarios:**

- **Tight cluster:** Consistent performance
- **Wide spread:** Some requests much slower (investigate)
- **All rising:** Database slow or resource contention

**Example interpretation:**
> "Node.js: p50=20ms, p95=45ms, p99=80ms. Excellent - consistent fast responses with low variance."

---

### Panel 10: CPU Usage %

![CPU Usage](./images/operational-health/10-cpu-usage.png)

**Query:**

```promql
rate(container_cpu_usage_seconds_total{name=~".*-api"}[1m]) * 100
```

**What it shows:**

- CPU percentage per pilot
- Can exceed 100% (multi-core)
- Real-time usage

**How to interpret:**

- **< 50%:** Light load
- **50-80%:** Moderate load
- **> 80%:** High load
- **> 100%:** Multi-core usage (good for .NET)

**Why it matters:**

- Resource saturation indicator
- Capacity planning
- Correlates with performance issues

**What to look for:**

- ✅ Scales with traffic
- ✅ .NET can exceed 100% (multi-core)
- ⚠️ Sustained >90% = near capacity
- ⚠️ Node.js capped at ~100% (single-core limit)

**Common scenarios:**

- **During stress test:** Node.js ~100%, .NET 200%+
- **Idle:** All <5%
- **One pilot high, others low:** That pilot has issue

**Example interpretation:**
> "Under load: Node.js 95% (single-core limit), .NET 180% (using 1.8 cores). Both healthy."

---

## Row 6: Business Metrics

### Panel 11: Available Vacation Slots

![Available Slots](./images/operational-health/11-available-slots.png)

**Query:**

```promql
sum(day_slots_available{pilot="nodejs"})
sum(day_slots_available{job="dotnet-api"})
```

**What it shows:**

- Current count of available slots
- Decreases as bookings are made
- One line per pilot

**How to interpret:**

- **High number:** Plenty of capacity
- **Decreasing:** Slots being consumed (good)
- **Zero:** All slots allocated (reset needed for continued testing)

**Why it matters:**

- Business capacity indicator
- Shows system actually working (slots being allocated)
- Helps plan quota resets during testing

**What to look for:**

- ✅ Number decreases over time during tests
- ✅ Resets back up after bootstrap
- ⚠️ Stuck at same number = no allocations happening

**Common scenarios:**

- **Start of test:** High (~300 slots)
- **During test:** Gradually decreases
- **Hits zero:** 409 responses increase (expected)
- **After bootstrap:** Jumps back up

**Example interpretation:**
> "Started at 300 slots, now at 50 after 2 minutes of testing. Allocation working correctly. Reset needed soon to continue test."

---

### Panel 12: MySQL Commands per Second

![MySQL Commands/s](./images/operational-health/12-mysql-commands.png)

**Query:**

```promql
rate(mysql_global_status_commands_total[1m])
```

**What it shows:**

- Database operations per second
- Includes SELECT, INSERT, UPDATE, COMMIT
- Separate lines for each command type

**How to interpret:**

- **High during traffic:** Database active (good)
- **Zero during traffic:** Connection problem
- **Ratio matters:** More SELECTs than INSERTs is normal

**Why it matters:**

- Shows database is actually being used
- Helps identify query patterns
- Can reveal N+1 query problems (excessive SELECTs)

**What to look for:**

- ✅ Commands scale with API traffic
- ✅ COMMIT rate matches transaction rate
- ⚠️ Excessive SELECTs per request (N+1 problem)

**Common scenarios:**

- **1 API request = ~5-10 DB commands:** Normal
- **1 API request = 100+ commands:** N+1 query problem
- **Zero commands with API traffic:** Connection issue

**Example interpretation:**
> "20 req/s API traffic generates ~100 DB commands/s. Ratio of 5:1 is healthy - transactions using pessimistic locking require multiple queries."

---

## Dashboard Usage Patterns

### Morning Health Check Routine

**Time:** 5 minutes

1. **Check status row (top):**
   - All three services green? ✅ Good start

2. **Scan error panel:**
   - Any red in errors/minute? Investigate

3. **Check overnight traffic:**
   - Any unusual patterns in API traffic panel?

4. **Verify databases:**
   - All DBs up? Connection count reasonable?

5. **Spot-check performance:**
   - p99 latency still acceptable?

**Script:**
> "Quick morning check: All services green, 0 errors overnight, databases healthy. System ready for business day."

---

### Incident Response Workflow

**When alert fires:**

1. **Open this dashboard first**
   - Identifies which pilot has issue

2. **Check status row:**
   - Red box = that pilot is problem

3. **Look at errors/minute:**
   - Spike in 5xx errors = application bug
   - Flat at zero = service down

4. **Check database status:**
   - DB down = infrastructure issue
   - DB up, API red = application issue

5. **Review status codes:**
   - All 500s = server errors
   - All timeouts = performance issue

6. **Check recent deployment:**
   - Did issue start after deploy?

**Script:**
> "Alert: .NET pilot red. Error panel shows 20 errors/min starting 5 minutes ago. Database healthy. Checking recent deployments..."

---

### Performance Degradation Investigation

**When users report slowness:**

1. **Check response times panel:**
   - Is p99 elevated?

2. **Check CPU usage:**
   - Saturated CPU = capacity issue

3. **Check API traffic:**
   - Unusual spike in traffic?

4. **Check MySQL commands:**
   - Excessive queries = N+1 problem

5. **Check status codes:**
   - Many 409s = legitimate (no slots)
   - Many timeouts = overload

**Script:**
> "Reports of slowness. Dashboard shows p99 latency 800ms (normally 50ms). CPU at 95%. MySQL commands 10X normal. Investigating query performance."

---

## Common Patterns and What They Mean

### Pattern: "The Sawtooth"

**Seen in:** Available Slots panel
**Looks like:** Gradual decline then sudden jump up
**Meaning:** Slots being consumed, then reset via bootstrap
**Action:** Normal during testing

### Pattern: "The Cliff"

**Seen in:** API Traffic panel
**Looks like:** Sudden drop to zero
**Meaning:** Service crashed or stopped
**Action:** Immediate investigation - check logs

### Pattern: "The Spike"

**Seen in:** Errors per Minute panel
**Looks like:** Sudden increase then return to zero
**Meaning:** Transient issue or deployment problem
**Action:** Check timeframe, correlate with deployments

### Pattern: "The Divergence"

**Seen in:** Response Times panel
**Looks like:** p99 climbing away from p50
**Meaning:** Some requests becoming very slow (outliers)
**Action:** Investigate slow queries, check for timeouts

---

## Troubleshooting

### No Data in Panels

**Check:**

1. Are services running? `docker ps`
2. Is Prometheus scraping? <http://localhost:9090/targets>
3. Are metrics exposed? <http://localhost:3000/metrics>

**Fix:**

- Restart services
- Check Prometheus config
- Verify network connectivity

### Wrong Data

**Check:**

1. Time range (top right) - should be "Last 15 minutes"
2. Auto-refresh enabled? Should be "10s"
3. Stale cache? Hard refresh (Ctrl+F5)

**Fix:**

- Adjust time range
- Enable auto-refresh
- Clear browser cache

### Panel Shows Error

**Common errors:**

- "No data" = Metric not being exported
- "Division by zero" = No traffic when query ran
- "Bad gateway" = Prometheus down

**Fix:**

- Verify metric exists in Prometheus
- Generate traffic to populate metrics
- Restart Prometheus

---

## Integration with Alerts

This dashboard is designed to complement alerting:

### Critical Alerts (Page On-Call)

- Service status turns red
- Error rate > 1%
- Database down
- p99 latency > 1 second

### Warning Alerts (Email/Slack)

- p95 latency > 500ms
- CPU > 80% for 5 minutes
- Connection count > 100

### Info Alerts (Log)

- Deployment started
- Quota reset executed
- Traffic spike detected

**When alert fires:**
> "Open Operational Health dashboard to triage. Status panels show which pilot is affected. Error and performance panels show severity."

---

## Next Steps

After reviewing this dashboard:

1. **If all green:** System healthy - no action needed
2. **If issues found:** Investigate specific pilot/component
3. **For deeper analysis:** Switch to Comparative or Limits dashboards
4. **For trends:** Adjust time range to hours/days

---

**Key Takeaway:**

The Operational Health Dashboard is your **first line of defense** for system monitoring. Check it daily, use it during incidents, and let it guide your troubleshooting. Green panels = happy operations team.

---

*Last updated: October 3, 2025*
