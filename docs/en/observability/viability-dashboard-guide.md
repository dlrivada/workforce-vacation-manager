# System Viability Dashboard - Complete Guide

**Dashboard Purpose:** Evaluate overall system viability from technical and business perspectives to support production readiness decisions.

**Access:** <http://localhost:3001> / <http://localhost:3002> → "System Viability Assessment"

**Audience:** Technical leads, product managers, business stakeholders.

---

## Dashboard Overview

This dashboard answers the critical question: **"Is this system ready for production?"**

It combines technical metrics with business requirements validation to provide a holistic view of system readiness. Use this dashboard to make **go/no-go decisions** for production deployment.

### When to Use This Dashboard

- **Pre-production review** - Final validation before launch
- **Stakeholder presentations** - Show business value delivered
- **Requirement validation** - Confirm all features work
- **ROI justification** - Demonstrate system effectiveness
- **Executive reporting** - High-level health and business metrics

---

## Panel Documentation

### Section 1: Functional Requirements Validation

### Panel 1: Validated Functional Requirements

![Functional Requirements](./images/viability-dashboard/01-functional-requirements.png)

**Purpose:** Track which business requirements have been validated through testing.

**What it shows:**

- Checklist of key requirements
- ✅ Validated (tests pass)
- ❌ Not validated (tests fail or not run)
- 📊 Overall completion percentage

**Requirements tracked:**

1. **Concurrency Control** - No double bookings
2. **Idempotency** - Duplicate requests safe
3. **Week Atomicity** - All 7 days or none
4. **Overbooking Prevention** - Max 3 per day enforced
5. **Audit Trail** - All actions logged
6. **Error Handling** - Proper error responses
7. **Business Logic** - 409 for FULL, 200 for success

**How to interpret:**

- **All green:** System meets all requirements ✅
- **Any red:** Missing functionality ❌
- **Partial green:** Work in progress 🔄

**What to look for:**

- ✅ 100% validation = production ready
- ⚠️ < 80% = more testing needed
- ❌ Critical requirement red = blocker

**Example interpretation:**
> "7/7 requirements validated: ✅ Concurrency ✅ Idempotency ✅ Atomicity ✅ Audit ✅ Error handling ✅ Business logic ✅ Overbooking prevention. System ready for production."

**For stakeholders:**
> "All business requirements have been technically validated. The system does what we promised it would do."

---

### Panel 2: Requests by Type (Day vs Week)

![Requests by Type](./images/viability-dashboard/02-requests-by-type.png)

**Purpose:** Show distribution of request types to validate both workflows are tested.

**Queries:**

```promql
# Day requests
sum(rate(http_requests_total{endpoint="/requests/day"}[5m]))

# Week requests
sum(rate(http_requests_total{endpoint="/requests/week"}[5m]))
```

**What it shows:**

- Two lines: day requests and week requests
- Relative usage of each endpoint
- Traffic patterns

**How to interpret:**

**Typical distribution:**

- Day requests: 70-80% (more common)
- Week requests: 20-30% (less common)

**Test validation:**

- Both endpoints receiving traffic ✅
- Week requests working (atomic logic tested) ✅

**What to look for:**

- ✅ Both lines present = both workflows active
- ⚠️ Only one line = incomplete testing
- ✅ Week requests succeed = complex logic works

**Example interpretation:**
> "Day requests: 65% (195 req/min), Week requests: 35% (105 req/min). Both workflows actively tested and functional. Week atomicity feature validated under load."

**Business value:**
> "Users can book both individual days and full weeks. Both features work reliably."

---

### Section 2: System Reliability

### Panel 3: System Availability (Uptime %)

![System Availability](./images/viability-dashboard/03-system-availability.png)

**Purpose:** Track uptime percentage - key SLA metric.

**Query:**

```promql
avg_over_time(up{job=~".*-api"}[24h]) * 100
```

**What it shows:**

- Percentage of time service was up
- Calculated over different time windows
- Per pilot

**How to interpret:**

**SLA targets:**

- 99.9% (three nines) = ~43 minutes downtime/month
- 99.5% = ~3.6 hours downtime/month
- 99% (two nines) = ~7.2 hours downtime/month

**Production readiness:**

- ✅ > 99.9% = Excellent, production ready
- ✅ > 99.5% = Good, acceptable for production
- ⚠️ < 99% = Investigation needed

**What to look for:**

- ✅ Node.js and .NET both > 99.9%
- ⚠️ Legacy < 99% (demonstrates problems)
- Consistent uptime over days/weeks

**Example interpretation:**
> "Node.js: 99.95% uptime (22 minutes downtime in 30 days). .NET: 99.98% uptime (8 minutes downtime). Both exceed 99.9% SLA target. Production ready."

**For executives:**
> "System meets enterprise-grade reliability targets. Less than 30 minutes downtime per month."

---

### Panel 4: Vacation Slot Utilization

![Slot Utilization](./images/viability-dashboard/04-slot-utilization.png)

**Purpose:** Business metric - how effectively are vacation slots being used?

**Queries:**

```promql
# Allocated slots
sum(day_slots_allocated_total)

# Total capacity
sum(day_slots_total)

# Utilization %
(allocated / total) * 100
```

**What it shows:**

- Number of slots allocated
- Total available capacity
- Utilization percentage
- Trends over time

**How to interpret:**

**Utilization levels:**

- < 50% = Low utilization
- 50-80% = Normal utilization
- > 80% = High utilization
- 100% = Fully booked

**Business implications:**

- High utilization = system valuable, being used
- Low utilization = may need more users or capacity
- 100% = may need more slots or better distribution

**What to look for:**

- ✅ Increasing trend = adoption growing
- ✅ 60-80% = healthy utilization
- ⚠️ Always 100% = insufficient capacity
- ⚠️ Always < 20% = underutilized

**Example interpretation:**
> "Current utilization: 68% (204/300 slots allocated). Healthy level - sufficient capacity with room for growth. Increasing trend shows adoption."

**For business:**
> "Vacation slots are being actively used. 68% utilization indicates good employee engagement with the system."

---

### Section 3: Performance and User Experience

### Panel 5: Response Times by Operation

![Response Times by Operation](./images/viability-dashboard/05-response-times-operation.png)

**Purpose:** Compare performance across different request types.

**Queries:**

```promql
# Day request latency
histogram_quantile(0.95, rate(http_request_duration_seconds_bucket{endpoint="/requests/day"}[5m])) * 1000

# Week request latency
histogram_quantile(0.95, rate(http_request_duration_seconds_bucket{endpoint="/requests/week"}[5m])) * 1000
```

**What it shows:**

- p95 latency for day requests
- p95 latency for week requests
- Comparison between operations

**How to interpret:**

**Expected patterns:**

- Week requests slower than day (7X more work)
- Both should be < 200ms at p95

**Performance validation:**

- Day < 100ms = Excellent ✅
- Week < 200ms = Good ✅
- Either > 500ms = Problem ⚠️

**What to look for:**

- ✅ Week requests < 2X day requests (efficient)
- ⚠️ Week requests > 5X day requests (inefficient)
- Both stay under SLA targets

**Example interpretation:**
> "Day requests: 45ms p95, Week requests: 120ms p95. Week requests 2.7X slower (expected for 7X work). Both well under 200ms SLA. Excellent performance."

**For users:**
> "All vacation requests complete in under 200 milliseconds - instant feedback for employees booking vacations."

---

### Panel 6: Error Rate by Pilot

![Error Rate by Pilot](./images/viability-dashboard/06-error-rate-pilot.png)

**Purpose:** Compare reliability across implementations.

**Queries:**

```promql
# Legacy errors
sum(rate(http_requests_total{pilot="legacy",status_code=~"5.."}[5m])) / sum(rate(http_requests_total{pilot="legacy"}[5m])) * 100

# Node.js errors
sum(rate(http_requests_total{pilot="nodejs",status_code=~"5.."}[5m])) / sum(rate(http_requests_total{pilot="nodejs"}[5m])) * 100

# .NET errors
sum(rate(http_request_duration_seconds_count{job="dotnet-api",code=~"5.."}[5m])) / sum(rate(http_request_duration_seconds_count{job="dotnet-api"}[5m])) * 100
```

**What it shows:**

- Error percentage per pilot
- Comparison over time
- Validates improvements

**How to interpret:**

**Error rate targets:**

- 0% = Perfect ✅
- < 0.1% = Excellent ✅
- 0.1-1% = Acceptable ⚠️
- > 1% = Unacceptable ❌

**Pilot comparison:**

- Legacy should show errors (demonstrates problems)
- Node.js and .NET should be 0%
- Validates new implementations work

**What to look for:**

- ✅ New pilots at 0%
- ✅ Legacy showing errors (proves problem exists)
- Gap demonstrates improvement

**Example interpretation:**
> "Legacy: 2.3% error rate (concurrency bugs). Node.js: 0% error rate. .NET: 0% error rate. New implementations eliminate race condition errors."

**For decision makers:**
> "New system is 100X more reliable than legacy - zero errors vs 2%+ error rate."

---

### Section 4: Business Model Performance

### Panel 7: Slot Occupation Percentage per Day

![Slot Occupation](./images/viability-dashboard/07-slot-occupation.png)

**Purpose:** Visualize booking patterns and capacity utilization over time.

**Query:**

```promql
(count(day_slots{status="ALLOCATED"}) by (day) / count(day_slots) by (day)) * 100
```

**What it shows:**

- Heatmap or bar chart
- Occupation % for each day
- Identifies high-demand periods

**How to interpret:**

**Occupation patterns:**

- Even distribution = fair allocation ✅
- Clustering = popular periods (expected)
- 100% on some days = high demand

**Business insights:**

- Which days are most popular?
- Are there unused capacity pockets?
- Is distribution fair?

**What to look for:**

- ✅ Reasonable distribution (30-80% most days)
- ✅ Some days at 100% (proves constraint works)
- ⚠️ All days < 20% = underutilized
- ⚠️ All days 100% = insufficient capacity

**Example interpretation:**
> "Summer months: 75-100% occupation. Winter months: 40-60%. Shows realistic vacation demand patterns. System correctly enforces limits (some days at 100%)."

**For planning:**
> "Data shows peak demand in July-August. Consider increasing capacity for summer or implementing priority rules."

---

### Panel 8: Business Model Validation - Fair Distribution

![Fair Distribution](./images/viability-dashboard/08-fair-distribution.png)

**Purpose:** Ensure the allocation algorithm is fair across employees/departments.

**Queries:**

```promql
# Allocations per employee
count(day_slots{status="ALLOCATED"}) by (employee_id)

# Allocations per department
count(day_slots{status="ALLOCATED"}) by (dept_id)

# Distribution metrics
stddev(allocations_per_employee)
```

**What it shows:**

- Distribution of allocations
- Standard deviation (fairness metric)
- Outliers (if any)

**How to interpret:**

**Fair distribution:**

- Similar allocation count across employees
- Low standard deviation
- No extreme outliers

**Unfair distribution:**

- Some employees have 10X more than others
- High standard deviation
- System favoring certain users/departments

**What to look for:**

- ✅ Low standard deviation (< 2 days difference)
- ✅ No employees with 0 allocations
- ✅ No employees with excessive allocations
- Validate fairness of "first-come-first-served"

**Example interpretation:**
> "Average allocations per employee: 5.2 days. Standard deviation: 1.8 days. Range: 3-8 days. Fair distribution - concurrency control ensures equal opportunity, not guaranteed outcomes."

**For HR/management:**
> "System provides fair access. Variation is due to request timing and availability, not system bias."

---

### Section 5: Technical Validation

### Panel 9: Concurrency Control Validation

![Concurrency Control](./images/viability-dashboard/09-concurrency-validation.png)

**Purpose:** Prove that race conditions are prevented.

**Queries:**

```promql
# Duplicate allocations (should be 0)
count(day_slots{status="ALLOCATED"}) by (day, slot_no) > 1

# Overbookings (should be 0)
count(day_slots{status="ALLOCATED"}) by (day) > 3

# Race condition attempts blocked
sum(allocation_errors_total{type="duplicate"})
```

**What it shows:**

- Count of duplicate slot allocations (must be 0)
- Count of overbookings (must be 0)
- Count of race conditions detected and prevented

**How to interpret:**

**Validation criteria:**

- ✅ 0 duplicates = Concurrency control works
- ✅ 0 overbookings = Constraints enforced
- ✅ High "prevented" count = System blocking bad attempts

**Failure indicators:**

- ❌ Any duplicates = Critical bug
- ❌ Any overbookings = Constraint failure
- ❌ Zero prevention but high traffic = Not working

**What to look for:**

- ✅ Legacy: Shows duplicates/overbookings
- ✅ Node.js/.NET: Zero duplicates/overbookings
- ✅ "Prevented" count > 0 = System actively protecting

**Example interpretation:**
> "Legacy: 47 duplicate allocations detected. Node.js: 0 duplicates, 230 race conditions prevented. .NET: 0 duplicates, 215 race conditions prevented. Pessimistic locking working perfectly."

**For technical validation:**
> "Under extreme concurrent load (100 simultaneous requests), the system prevented all race conditions. Zero duplicate bookings. Concurrency control proven effective."

---

### Panel 10: Idempotency Validation

![Idempotency Validation](./images/viability-dashboard/10-idempotency-validation.png)

**Purpose:** Prove that duplicate requests (network retries) are handled safely.

**Queries:**

```promql
# Duplicate keys detected
sum(increase(idempotency_keys_duplicate_total[5m]))

# Same result returned
sum(increase(idempotency_cache_hit_total[5m]))

# No duplicate processing
sum(day_slots{status="ALLOCATED",idempotency_key!=""}) == sum(distinct(idempotency_key))
```

**What it shows:**

- Duplicate requests detected
- Cached results returned (no reprocessing)
- Validation that same key = same result

**How to interpret:**

**Working idempotency:**

- Duplicate keys detected > 0 (proves feature used)
- Cache hits = duplicates (no reprocessing)
- Same result returned for same key

**Broken idempotency:**

- Duplicate keys detected but no cache hits
- Different results for same key
- Duplicate allocations with same idempotency key

**What to look for:**

- ✅ Cache hit rate = 100% of duplicates
- ✅ Same idempotency key = same slot ID returned
- ⚠️ Low cache hits = not working

**Example interpretation:**
> "During network retry simulation: 120 duplicate requests detected, 120 cache hits (100%). All duplicates returned same slot ID from cache. No duplicate processing. Idempotency proven."

**For reliability:**
> "Network retries and timeouts cannot cause double-bookings. System handles duplicates safely."

---

## Dashboard Usage Workflows

### Workflow 1: Production Readiness Review

**Audience:** Technical Lead, Product Manager

**Steps:**

1. **Functional Requirements panel**
   - All green? ✅ Proceed
   - Any red? ❌ Block deployment

2. **Error Rate panel**
   - New pilots at 0%? ✅ Proceed
   - Any errors? ⚠️ Investigate

3. **Availability panel**
   - > 99.5%? ✅ Proceed
   - < 99.5%? ⚠️ Investigate

4. **Performance panels**
   - All < SLA targets? ✅ Proceed
   - Any exceeding? ⚠️ Optimize

5. **Concurrency validation**
   - 0 duplicates/overbookings? ✅ Proceed
   - Any found? ❌ Critical bug

**Decision:**
> "All criteria met: ✅ Functional ✅ Reliable ✅ Fast ✅ Correct. **Approved for production.**"

---

### Workflow 2: Stakeholder Presentation

**Audience:** Executives, Business Leaders

**Show these panels in order:**

1. **Functional Requirements** (30 seconds)
   > "All 7 business requirements validated."

2. **System Availability** (30 seconds)
   > "99.95% uptime - exceeds enterprise SLA."

3. **Error Rate Comparison** (1 minute)
   > "Legacy: 2% errors. New system: 0% errors. 100X improvement."

4. **Slot Utilization** (1 minute)
   > "68% utilization - employees actively using the system."

5. **Response Times** (30 seconds)
   > "Sub-200ms response time - instant user experience."

**Total: 3-4 minutes. Key message:**
> "The new system works, is reliable, is fast, and employees are using it."

---

### Workflow 3: Business Value Demonstration

**Audience:** Product Owners, Management

**Focus on:**

1. **Slot Utilization panel**
   - Shows adoption and usage
   - Demonstrates ROI

2. **Fair Distribution panel**
   - Shows fairness of system
   - Validates business rules

3. **Occupation by Day panel**
   - Reveals usage patterns
   - Informs capacity planning

4. **Requests by Type panel**
   - Shows feature usage
   - Validates both day and week workflows

**Key metrics:**
> "68% slot utilization, fair distribution (std dev 1.8 days), both day and week booking features actively used."

---

### Workflow 4: Technical Validation

**Audience:** Developers, QA, Architects

**Focus on:**

1. **Concurrency Control Validation**
   - Proves no race conditions
   - Shows pessimistic locking works

2. **Idempotency Validation**
   - Proves safe retries
   - Shows cache hit rate 100%

3. **Error Rate by Pilot**
   - Legacy errors vs new pilots zero errors
   - Validates improvement

4. **Functional Requirements**
   - All technical requirements met
   - Test coverage validated

**Technical conclusion:**
> "Pessimistic locking prevents race conditions. Idempotency handles retries. Zero errors under load. System is technically sound."

---

## Common Questions This Dashboard Answers

### Q: "Is the system ready for production?"

**A:** Check Functional Requirements panel + Availability panel + Error Rate panel.

- All green + > 99.5% + 0% errors = **Yes, ready**

### Q: "Does it actually work?"

**A:** Check Concurrency Validation + Idempotency Validation panels.

- 0 duplicates + 100% cache hits = **Yes, it works**

### Q: "Are employees using it?"

**A:** Check Slot Utilization + Requests by Type panels.

- High utilization + both request types active = **Yes, being used**

### Q: "Is it better than the old system?"

**A:** Check Error Rate Comparison panel.

- Legacy 2% vs New 0% = **Yes, significantly better**

### Q: "Is it fast enough?"

**A:** Check Response Times by Operation panel.

- All operations < 200ms = **Yes, fast enough**

### Q: "Is it fair?"

**A:** Check Fair Distribution panel.

- Low std deviation + reasonable range = **Yes, it's fair**

### Q: "What's the capacity?"

**A:** Check Slot Occupation panel.

- Current utilization + trends = **Can project capacity needs**

---

## Red Flags to Watch For

### 🚩 Technical Red Flags

1. **Any duplicates in Concurrency Validation**
   - Critical bug - blocks production

2. **Idempotency cache hit rate < 100%**
   - Feature not working - investigate

3. **Error rate > 0.1%**
   - Reliability issue - root cause analysis needed

4. **Availability < 99.5%**
   - Stability issue - more testing required

### 🚩 Business Red Flags

1. **Slot utilization < 20%**
   - Low adoption - user training needed?

2. **Fair distribution std dev > 7 days**
   - Possible unfairness - review algorithm

3. **Only one request type active**
   - Missing feature - week booking not working?

4. **Response times > SLA**
   - User experience issue - optimization needed

---

## Final Production Checklist

Use this dashboard to validate each item:

- [ ] ✅ All functional requirements validated (Panel 1)
- [ ] ✅ Both request types working (Panel 2)
- [ ] ✅ Uptime > 99.5% (Panel 3)
- [ ] ✅ Healthy slot utilization (Panel 4)
- [ ] ✅ Response times < SLA (Panel 5)
- [ ] ✅ Error rate = 0% (Panel 6)
- [ ] ✅ Fair distribution validated (Panel 8)
- [ ] ✅ Zero duplicates/overbookings (Panel 9)
- [ ] ✅ Idempotency working 100% (Panel 10)

**All checked? System is production ready. ✅**

---

## Key Takeaway

The Viability Dashboard provides a **holistic view** combining technical correctness, business value, and operational readiness. It answers the ultimate question: **"Should we deploy this to production?"**

If all panels show green, the answer is **yes**.

---

*Last updated: October 3, 2025*
