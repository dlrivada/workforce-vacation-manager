# Technology Stack Evolution and Tech Lead Decision-Making

**Document Type:** Architecture Decision Context
**Audience:** Technical Leadership, Engineering Managers, Architects
**Last Updated:** October 2025

---

## Overview

This document explains the **strategic progression** of technology stacks across the three pilot implementations and demonstrates how **Tech Lead decision-making** adapts to evolving project maturity, team capabilities, and business requirements.

**Critical Distinction:** Only **Pilot Node.js and Pilot .NET** are architecturally correct solutions for production. **Pilot-0** represents a **naive, junior-level approach** that appears to work in simple scenarios but **fails under production conditions** (high concurrency, retries, audit requirements). It serves as a **baseline to document architectural mistakes** that must be avoided.

---

## The Three-Phase Evolution: From Naive to Optimal

```mermaid
graph LR
    A[Pilot-0<br/>Naive Approach<br/>❌ Fails in Production] -->|Architect Intervention| B[Pilot Node.js<br/>Correct Solution<br/>✅ Production-Ready]
    B -->|Performance Optimization| C[Pilot .NET<br/>Optimal Solution<br/>⭐ Production-Grade]

    A1[Junior Developer:<br/>Works on my machine] -.->|Naive Thinking| A
    B1[Architect:<br/>ACID + Concurrency Control] -.->|Professional Solution| B
    C1[Senior Architect:<br/>Performance + Scalability] -.->|Optimal Solution| C

    style A fill:#f99,stroke:#333,stroke-width:2px
    style B fill:#9f9,stroke:#333,stroke-width:2px
    style C fill:#9cf,stroke:#333,stroke-width:3px
```

**Analogy (Physics):**
- **Pilot-0**: Geocentric model (Ptolemy) - appears to work, needs constant "epicycles" (exceptions/workarounds) to explain anomalies
- **Pilot Node.js**: Newtonian mechanics - correct, relatively simple formulas (bachelor-level), explains most scenarios accurately
- **Pilot .NET**: Einsteinian relativity - optimal, more complex (requires training), explains edge cases (Mercury's orbit / production stress)

---

## Phase 1: Pilot-0 (Naive Junior-Level Implementation)

### Stack Choice: MEAN-like (Node.js + JavaScript + MongoDB + Express)

**Why this stack was chosen as baseline:**

This represents the **naive, first-professional-experience approach** commonly seen in junior developers:

1. **"Works on My Machine"**: Simple code that appears functional in local testing
2. **Basic Knowledge**: Uses most common/familiar stack without understanding production requirements
3. **Immediate Gratification**: Quick to write, validates basic business logic
4. **No Production Thinking**: Doesn't consider concurrency, retries, audit, or failure scenarios

**The MEAN/MERN Stack Appeal (Junior Developer Perspective):**

- **M**ongoDB: "I don't need to define schemas upfront!"
- **E**xpress: "Just a few lines of code to make an API!"
- **A**ngular/**R**eact: "Full-stack JavaScript, I only need one language!"
- **N**ode.js: "Everyone uses it, must be good!"

### Junior Developer Justification (Phase 1)

> "I've built an API that takes vacation requests and stores them in MongoDB. I tested it with Postman and it works! The code is simple and easy to understand. Ready for production!"

**Strategic Goal (Naive):** Make it work quickly without understanding production requirements.

**Critical Architectural Flaws:**

1. **❌ No Concurrency Control**: Check-then-write pattern causes race conditions
2. **❌ No Idempotency**: Duplicate requests create duplicate allocations
3. **❌ No Atomic Week Operations**: Week booking can fail partially (3 days allocated, 4 days fail)
4. **❌ Insufficient Audit Trail**: Cannot investigate what happened when things go wrong
5. **❌ MongoDB Transaction Limitations**: Multi-document transactions require replica sets, add complexity and cost

### What Happens in Production

```mermaid
graph TB
    DEV[Junior Developer:<br/>"It works on my machine!"] --> PROD[Production Deployment]

    PROD --> CASE1[❌ High Concurrency:<br/>Opening day, 200 simultaneous requests]
    PROD --> CASE2[❌ Network Retries:<br/>Client timeout, retries same request]
    PROD --> CASE3[❌ Partial Week Failures:<br/>Monday-Wednesday ok, Thursday fails]
    PROD --> CASE4[❌ Audit Investigation:<br/>"Who got slot 42 on Dec 25?"]

    CASE1 --> FAIL1[Race condition:<br/>2 employees get same slot]
    CASE2 --> FAIL2[Duplicate allocation:<br/>Employee has 2 slots same day]
    CASE3 --> FAIL3[Partial booking:<br/>Employee confused, HR frustrated]
    CASE4 --> FAIL4[No audit trail:<br/>Cannot investigate]

    style DEV fill:#ff9,stroke:#333,stroke-width:2px
    style FAIL1 fill:#f66,stroke:#333,stroke-width:3px
    style FAIL2 fill:#f66,stroke:#333,stroke-width:3px
    style FAIL3 fill:#f66,stroke:#333,stroke-width:3px
    style FAIL4 fill:#f66,stroke:#333,stroke-width:3px
```

**Reality Check:**

- **Junior Developer**: "But it worked in my tests!"
- **Production**: "Your tests had 1 user. Production has 200 concurrent users."
- **Junior Developer**: "These are edge cases, rare exceptions!"
- **Architect**: "These aren't edge cases. This is normal production behavior. Your solution is architecturally incorrect."

**Result:** Baseline implementation **demonstrates common architectural mistakes** made by developers without production experience. It serves as a **teaching tool** to document what NOT to do (see `docs/en/architecture/PILOT0_PROBLEMS.md`).

---

## Phase 2: Pilot Node.js (Architect-Led Correct Solution)

### Stack Choice: Node.js + TypeScript + MySQL + Express

**Why this evolution?**

This is where the **Architect intervenes** to fix the fundamental flaws:

1. **TypeScript Migration**: Type safety prevents runtime errors, catches bugs at compile-time
2. **Relational Database (MySQL)**: ACID transactions without MongoDB's complexity/cost
3. **Pessimistic Locking**: `FOR UPDATE SKIP LOCKED` prevents race conditions
4. **Idempotency Pattern**: Unique keys prevent duplicate allocations from retries
5. **Atomic Operations**: Two-phase commit ensures week allocations are all-or-nothing
6. **Comprehensive Audit**: Correlation IDs and event logging for investigation

### From Broken to Correct

```mermaid
flowchart TD
    A[Pilot-0 Production Failures] -->|Architect Review| B{Root Causes}
    B --> C[❌ Race Conditions]
    B --> D[❌ No Idempotency]
    B --> E[❌ Non-Atomic Weeks]
    B --> F[❌ Poor Audit Trail]

    C -->|Solution| G[FOR UPDATE SKIP LOCKED]
    D -->|Solution| H[Idempotency Keys Table]
    E -->|Solution| I[Two-Phase Commit Pattern]
    F -->|Solution| J[Audit Events + Correlation IDs]

    G --> K[✅ Pilot Node.js:<br/>Correct Solution]
    H --> K
    I --> K
    J --> K

    style A fill:#f66,stroke:#333,stroke-width:3px
    style K fill:#9f9,stroke:#333,stroke-width:3px
```

### Architect Justification (Phase 2)

> "The Pilot-0 approach is fundamentally broken. It **appears** to work but fails under normal production conditions. We need:
>
> - **ACID transactions** (MySQL, not MongoDB without complexity)
> - **Pessimistic locking** with `FOR UPDATE SKIP LOCKED` to prevent race conditions
> - **Idempotency keys** to handle network retries safely
> - **Atomic week operations** using two-phase commit (HOLD → ALLOCATE)
> - **Comprehensive audit trail** for compliance and investigation
>
> We'll use **TypeScript** for type safety and **TypeORM** for transaction management. The team already knows JavaScript, so this is a comfortable evolution to professional-grade code."

**Strategic Goal:** Build a **correct, production-ready solution** that solves the architectural problems.

**Trade-offs Accepted:**

- Still limited by Node.js single-threaded architecture (acceptable for moderate load)
- Connection pooling is basic but sufficient
- TypeScript adds build step but catches bugs early

**Result:** A **correct, production-viable solution** that handles concurrency, idempotency, and atomicity correctly.

**Key Insight:** This is where most companies **should stop** for moderate-traffic applications. The solution is architecturally correct and comfortable for the team.

---

## Phase 3: Pilot .NET (Senior Architect - Optimal Production Solution)

### Stack Choice: .NET 9 + C# 13 + PostgreSQL + Redis + HTTP/3

**Why this radical shift?**

This pilot represents the **Senior Architect** optimizing for **production excellence**:

> "Node.js is **correct** and solves the concurrency problems. But under production stress (hundreds of concurrent users competing for vacation slots), we see **performance degradation**. We need a solution that's not just correct, but **optimal** - stable latency under stress, efficient multi-core usage, and minimal technical debt."

### The Production Readiness Checklist

```mermaid
graph TB
    subgraph "Beyond Correctness"
        A[Functional Correctness] -->|✅ Solved| B[Production Excellence]
    end

    B --> C[Multi-Core Scalability]
    B --> D[Latency Stability Under Load]
    B --> E[Efficient Hardware Utilization]
    B --> F[Advanced Caching Strategy]
    B --> G[Modern Protocol Support]
    B --> H[Minimal Technical Debt]

    C -->|.NET ThreadPool| C1[Uses all CPU cores]
    D -->|ThreadPool Architecture| D1[100-200ms p95 under stress]
    E -->|Compiled Code| E1[Lower memory footprint]
    F -->|Redis| F1[Distributed idempotency]
    G -->|HTTP/3 QUIC| G1[Reduced latency]
    H -->|Mature Ecosystem| H1[Long-term support]

    style B fill:#f96,stroke:#333,stroke-width:3px
    style C1 fill:#9f9,stroke:#333,stroke-width:2px
    style D1 fill:#9f9,stroke:#333,stroke-width:2px
```

### Stack Components Analysis

| Component | Choice | Why |
|-----------|--------|-----|
| **Platform** | .NET 9 | Multi-threaded, compiled, mature enterprise ecosystem |
| **Language** | C# 13 | Strong typing, modern features, LINQ expressiveness |
| **Web Framework** | ASP.NET Core | High-performance, built-in HTTP/3, minimal API style |
| **Database** | PostgreSQL 16 | Advanced features, better JSON support than MySQL, excellent concurrency |
| **ORM** | Dapper | Micro-ORM with performance close to raw SQL, no overhead |
| **Cache** | Redis | Distributed idempotency, production-grade caching |
| **Protocol** | HTTP/3 (QUIC) | Lower latency, better handling of packet loss |
| **Observability** | OpenTelemetry | Industry-standard tracing and metrics |

### Performance Architecture Comparison

```mermaid
graph TB
    subgraph "Node.js Architecture"
        N1[Single Event Loop Thread] --> N2[Callback Queue]
        N2 --> N3[I/O Operations]
        N3 -.Async.-> N1
        N4[CPU-Bound Work] --> N5[Blocks Event Loop]
    end

    subgraph ".NET Architecture"
        D1[Request] --> D2[ThreadPool]
        D2 --> D3[Worker Thread 1]
        D2 --> D4[Worker Thread 2]
        D2 --> D5[Worker Thread N]
        D3 --> D6[Async/Await]
        D4 --> D6
        D5 --> D6
        D6 --> D7[Efficient Context Switching]
    end

    style N5 fill:#f99,stroke:#333,stroke-width:2px
    style D7 fill:#9f9,stroke:#333,stroke-width:2px
```

**Under Load:**

- **Node.js**: Single thread saturates → p95 latency degrades to 500-1000ms
- **.NET**: ThreadPool scales → p95 latency stays at 100-200ms

### Tech Lead Justification (Phase 3)

> "We've proven the solution works with Node.js. Now the question is: **What does production-ready really mean?**
>
> This system will have **hundreds of concurrent users competing for limited vacation slots**. That's CPU-intensive work (locking, transactions, validation) happening simultaneously. Node.js's single-threaded model becomes a bottleneck.
>
> **.NET** gives us:
>
> - **True parallelism**: Multiple requests processed on different CPU cores
> - **Predictable latency**: ThreadPool prevents event loop saturation
> - **Hardware efficiency**: Better ROI on server investment
> - **Enterprise maturity**: Built for high-stakes production workloads
>
> Yes, the team needs training. But **a modest investment in upskilling** (2-4 weeks) delivers **measurable performance gains** (5-10X better latency stability under stress)."

### Strategic Goal: Production Excellence with Measurable ROI

**Trade-offs Accepted:**

- Team needs C#/.NET training (2-4 weeks)
- More complex deployment (HTTPS certificates, Redis management)
- Leaving comfort zone of JavaScript ecosystem

**ROI Analysis:**

```mermaid
graph LR
    A[Training Cost:<br/>2-4 weeks] --> B[Performance Gain:<br/>5-10X under stress]
    B --> C[Better UX:<br/>Stable latency]
    C --> D[Hardware Efficiency:<br/>Multi-core usage]
    D --> E[Long-term:<br/>Lower tech debt]

    style A fill:#ff9,stroke:#333,stroke-width:2px
    style E fill:#9f9,stroke:#333,stroke-width:3px
```

**Result:** A **production-grade system** that handles real-world concurrency with grace.

---

## Tech Lead Decision Framework

### When to Choose Each Stack

```mermaid
graph TB
    Start{Project Phase?}

    Start -->|Proof of Concept| POC[Pilot-0: MEAN Stack]
    Start -->|MVP for Production| MVP[Pilot Node.js: TypeScript+MySQL]
    Start -->|Production at Scale| PROD[Pilot .NET: Enterprise Stack]

    POC --> POC1[✅ Team knows stack]
    POC --> POC2[✅ Rapid validation]
    POC --> POC3[✅ Low risk]

    MVP --> MVP1[✅ Type safety needed]
    MVP --> MVP2[✅ Transaction integrity required]
    MVP --> MVP3[✅ Comfortable evolution]

    PROD --> PROD1[✅ High concurrency expected]
    PROD --> PROD2[✅ Latency stability critical]
    PROD --> PROD3[✅ Hardware efficiency important]
    PROD --> PROD4[✅ Long-term investment justified]

    style POC fill:#ff9,stroke:#333,stroke-width:2px
    style MVP fill:#9f9,stroke:#333,stroke-width:2px
    style PROD fill:#9cf,stroke:#333,stroke-width:3px
```

### Decision Criteria Matrix

| Criteria | Pilot-0 | Pilot Node.js | Pilot .NET |
|----------|---------|---------------|------------|
| **Team Familiarity** | ⭐⭐⭐⭐⭐ | ⭐⭐⭐⭐ | ⭐⭐ |
| **Time to Write Code** | ⭐⭐⭐⭐⭐ | ⭐⭐⭐⭐ | ⭐⭐⭐ |
| **Type Safety** | ❌ None | ⭐⭐⭐⭐ | ⭐⭐⭐⭐⭐ |
| **Transaction Integrity** | ❌ **BROKEN** | ⭐⭐⭐⭐⭐ | ⭐⭐⭐⭐⭐ |
| **Concurrency Correctness** | ❌ **FAILS** | ⭐⭐⭐⭐⭐ | ⭐⭐⭐⭐⭐ |
| **Idempotency** | ❌ **FAILS** | ⭐⭐⭐⭐⭐ | ⭐⭐⭐⭐⭐ |
| **Latency Stability** | ❌ **DEGRADES** | ⭐⭐⭐ | ⭐⭐⭐⭐⭐ |
| **Hardware Efficiency** | ⭐ | ⭐⭐ | ⭐⭐⭐⭐⭐ |
| **Scalability Ceiling** | ❌ **LOW** | ⭐⭐⭐ | ⭐⭐⭐⭐⭐ |
| **Long-term Maintainability** | ❌ **TECH DEBT** | ⭐⭐⭐⭐ | ⭐⭐⭐⭐⭐ |
| **Production Readiness** | ❌ **NOT READY** | ⭐⭐⭐⭐⭐ | ⭐⭐⭐⭐⭐ |
| **Audit Trail** | ❌ **INSUFFICIENT** | ⭐⭐⭐⭐⭐ | ⭐⭐⭐⭐⭐ |

**Legend:**
- ⭐⭐⭐⭐⭐ = Excellent
- ⭐⭐⭐⭐ = Good
- ⭐⭐⭐ = Adequate
- ⭐⭐ = Poor
- ⭐ = Very Poor
- ❌ = **Fails** / Not Production-Ready

---

## The Tech Lead's Role

### Strategic Technical Leadership

```mermaid
graph TB
    TL[Tech Lead Role]

    TL --> A[Assess Team Capabilities]
    TL --> B[Balance Risk vs Reward]
    TL --> C[Justify Investment]
    TL --> D[Manage Technical Debt]

    A --> A1[Current skill levels]
    A --> A2[Learning capacity]
    A --> A3[Comfort with change]

    B --> B1[Stay safe vs push boundaries]
    B --> B2[Short-term productivity vs long-term gains]
    B --> B3[Familiar vs optimal]

    C --> C1[Training ROI]
    C --> C2[Performance improvements]
    C --> C3[Business value metrics]

    D --> D1[When to refactor]
    D --> D2[When to rewrite]
    D --> D3[When to stay put]

    style TL fill:#f96,stroke:#333,stroke-width:3px
```

### Key Insights for Tech Leads

1. **Only Two Solutions Are Production-Viable**
   - Pilot-0: **NOT justifiable for production** - architecturally broken, teaching tool only
   - Pilot Node.js: Justified for production with moderate traffic
   - Pilot .NET: Justified for production with high concurrency and performance requirements

2. **"Works on My Machine" ≠ Production-Ready**
   - Wrong: "I tested it with Postman, ship it!"
   - Right: "Did we test with 200 concurrent users? Network retries? Audit investigations?"
   - **Pilot-0 teaches this lesson** - naive solutions fail in production

3. **Context Matters More Than Technology**
   - Wrong: "Always use .NET because it's fastest"
   - Right: "Node.js is correct for our moderate traffic. .NET if we hit performance limits."

4. **Training is an Investment, Not a Cost**
   - 2-4 weeks of C# training delivers 5-10X performance improvement under stress
   - Modest upskilling unlocks significant business value
   - Team growth is a competitive advantage

5. **Technical Debt is a Reality Check**
   - Pilot-0: **NOT acceptable for production** - will cause incidents, data corruption, audit failures
   - Pilot Node.js: Low debt (type-safe, correct concurrency patterns)
   - Pilot .NET: Minimal debt (production-grade from day one)

6. **The Architect Saves You from Production Disasters**
   - Junior Developer: "It works in my tests!"
   - Architect: "Your tests don't simulate production. Let me show you race conditions, idempotency, and atomic operations."
   - Tech Lead: "We'll use TypeORM with FOR UPDATE SKIP LOCKED, here's the 6-week delivery plan."

---

## Business Value Summary

### For Executives and Decision-Makers

```mermaid
graph TB
    subgraph "Investment Levels"
        A[Low Investment<br/>Pilot-0] -->|Team Maturation| B[Medium Investment<br/>Pilot Node.js]
        B -->|Strategic Training| C[Higher Investment<br/>Pilot .NET]
    end

    subgraph "Business Outcomes"
        A --> A1[Fast Validation:<br/>Weeks]
        B --> B1[Production Ready:<br/>Months]
        C --> C1[Enterprise Grade:<br/>Quarters]
    end

    subgraph "Risk Profile"
        A1 --> A2[High Tech Debt]
        B1 --> B2[Moderate Debt]
        C1 --> C2[Minimal Debt]
    end

    style A fill:#ff9,stroke:#333,stroke-width:2px
    style B fill:#9f9,stroke:#333,stroke-width:2px
    style C fill:#9cf,stroke:#333,stroke-width:3px
```

**Key Takeaway:**
> "A modest investment in team training (2-4 weeks) and the right Tech Lead decisions can transform a 'valid solution' into a 'production-grade system' with **5-10X better performance under stress** and **significantly lower long-term technical debt**."

---

## Lessons Learned

### 1. The Best Stack is the One Your Team Can Execute

**Wrong Approach:**

- "We must use .NET because it's faster"
- Forces unprepared team into unfamiliar territory
- Leads to poor code quality and missed deadlines

**Right Approach:**

- "We'll use Node.js now because the team knows it"
- "We'll invest in C# training for the next phase"
- Staged evolution with measurable milestones

### 2. Performance Matters, But Not in Phase 1

```mermaid
graph LR
    Phase1[Phase 1:<br/>Prove Correctness] -->|Then| Phase2[Phase 2:<br/>Optimize for Production]
    Phase2 -->|Then| Phase3[Phase 3:<br/>Scale and Harden]

    style Phase1 fill:#ff9,stroke:#333,stroke-width:2px
    style Phase2 fill:#9f9,stroke:#333,stroke-width:2px
    style Phase3 fill:#9cf,stroke:#333,stroke-width:2px
```

**Premature optimization kills projects.**

### 3. Tech Lead Decisions Drive ROI

```mermaid
graph TB
    Decision{Tech Lead Decision}

    Decision -->|Option A| Safe[Safe Choice:<br/>Familiar Stack]
    Decision -->|Option B| Growth[Growth Choice:<br/>Better Stack with Training]

    Safe --> Safe1[✅ Fast delivery]
    Safe --> Safe2[✅ No learning curve]
    Safe --> Safe3[❌ Performance ceiling]
    Safe --> Safe4[❌ Technical debt]

    Growth --> Growth1[⚠️ Training time needed]
    Growth --> Growth2[⚠️ Initial slower velocity]
    Growth --> Growth3[✅ Better performance]
    Growth --> Growth4[✅ Lower tech debt]
    Growth --> Growth5[✅ Team upskilling]

    style Safe fill:#ff9,stroke:#333,stroke-width:2px
    style Growth fill:#9f9,stroke:#333,stroke-width:3px
```

**Great Tech Leads balance short-term pragmatism with long-term vision.**

---

## Demonstrating Tech Lead Skills to Employers

### What This Project Shows

1. **Strategic Thinking**
   - Understanding when to prioritize familiarity vs performance
   - Justifying technology choices with business context

2. **Risk Management**
   - Starting with low-risk familiar stack
   - Evolving to higher-performance stack when justified

3. **Team Development**
   - Recognizing team maturation (JavaScript → TypeScript)
   - Planning upskilling investments (Node.js → .NET)

4. **Business Acumen**
   - Connecting technical decisions to ROI
   - Understanding total cost of ownership (training + maintenance + performance)

5. **Production Mindset**
   - Distinguishing "works" from "production-ready"
   - Emphasis on latency stability, scalability, hardware efficiency

### Key Message for Employers

> "This project demonstrates that I can:
>
> - Start with what the team knows (Pilot-0)
> - Evolve the stack as the team matures (Pilot Node.js)
> - Make bold decisions when justified (Pilot .NET)
> - Quantify the impact of technical decisions (5-10X performance improvement)
> - Balance pragmatism with excellence"

---

## Conclusion

### Only Two Pilots Are Correct Solutions

**Critical Clarification:** This is **NOT** a "good → better → best" spectrum.

| Pilot | Correctness | Production Readiness | Analogy |
|-------|-------------|---------------------|---------|
| **Pilot-0** | ❌ **Incorrect** | ❌ Fails under load | Geocentric model - appears to work, needs epicycles |
| **Pilot Node.js** | ✅ **Correct** | ✅ Production-ready | Newtonian mechanics - correct, relatively simple |
| **Pilot .NET** | ✅ **Correct + Optimal** | ⭐ Production-grade | Einsteinian relativity - optimal, handles edge cases |

**Key Distinctions:**

- **Pilot-0**: **Architecturally broken**. Works in trivial scenarios but fails in production (race conditions, no idempotency, partial failures). Junior-level "works on my machine" approach. **NOT production-ready.**

- **Pilot Node.js**: **Architecturally correct**. Solves concurrency with ACID transactions, pessimistic locking, idempotency, and atomic operations. Architect-level professional solution. **Production-ready for moderate traffic.**

- **Pilot .NET**: **Architecturally correct AND optimal**. Same correctness guarantees as Node.js but with superior performance under stress (5-10X better latency stability, multi-core scalability). Senior Architect-level optimization. **Production-grade for high-stakes, high-concurrency systems.**

### When to Use Each

| Scenario | Recommendation | Why |
|----------|---------------|-----|
| **Learning/Teaching** | Pilot-0 | Documents common mistakes, shows what NOT to do |
| **POC/Demo** | Pilot-0 (with warnings) | Quick validation, but label it "NOT production-ready" |
| **Production (moderate traffic)** | Pilot Node.js | Correct solution, team-friendly, proven patterns |
| **Production (high concurrency)** | Pilot .NET | Optimal solution, handles stress gracefully, best ROI |
| **"Just make it work fast"** | ❌ NONE | Resist pressure to ship Pilot-0, it will fail in production |

### The Tech Lead's Ultimate Question

> "Given our team's capabilities, our timeline, and our production requirements, **which technology stack gives us the best balance of delivery speed, maintainability, and performance?**"

This project demonstrates that the answer **changes as the context evolves**.

---

**See Also:**

- `docs/en/architecture/OVERVIEW.md` - Technical architecture details
- `docs/en/architecture/PILOT0_PROBLEMS.md` - Baseline limitations documented
- `docs/en/benchmarks/PERFORMANCE_RESULTS.md` - Quantitative comparison
- `docs/en/executive/EXECUTIVE_SUMMARY.md` - Business-focused summary

**Last Updated:** October 2025
