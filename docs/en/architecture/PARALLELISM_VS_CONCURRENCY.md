# Parallelism vs Concurrency in the Pilots

Last Updated: October 8, 2025
Language: English

This page clarifies a recurring confusion in the project: .NET pilot leverages both concurrency and parallelism, while the Node.js pilot provides concurrency without in-process parallelism by design.

## Quick definitions

- Concurrency: Ability to handle multiple tasks overlapping in time (interleaving). It’s about correct coordination under contention and I/O.
- Parallelism: Ability to run multiple tasks at the same instant across CPU cores/threads.

Both pilots are correct and robust under concurrency; they differ in parallelism capability and hardware utilization.

## High-level comparison

```mermaid
flowchart LR
    N[Node.js Pilot] -->|Concurrency| C1(Event Loop)
    C1 --> P1[DB Locks + Idempotency]

    D[.NET Pilot] -->|Concurrency + Parallelism| C2(ThreadPool)
    C2 --> P2[DB Locks + Idempotency]

    classDef good fill:#9f9,stroke:#333,stroke-width:1px;
    classDef warn fill:#ff9,stroke:#333,stroke-width:1px;
    class N,C1,P1 good;
    class D,C2,P2 good;
```

Key facts:

- Node.js uses a single-threaded event loop per process. It can handle many concurrent I/O-bound requests, but CPU-bound work runs on the main thread unless offloaded to Worker Threads or scaled out to multiple processes.
- .NET uses a scalable ThreadPool over multiple CPU cores. Parallel work can run truly simultaneously within a single process.

## Where it shows in this repo

- Database correctness is identical: both use FOR UPDATE SKIP LOCKED, transactional updates, and idempotency keys. See `OVERVIEW.md`.
- .NET startup logs include CPU count and ThreadPool min/max threads to evidence parallelism at runtime (see application logs on startup).
- Node.js intentionally avoids DB performance indexes beyond functional constraints to keep an un-optimized baseline, whereas .NET includes tuned indexes to demonstrate realistic production posture.

## Observability hints

During load tests (Artillery):

- Node.js: watch event loop utilization and request latency increasing as the single core saturates; CPU usage often near one core, even on multi-core hosts.
- .NET: watch CPU utilization across cores and ThreadPool queue length; expect more stable p95 latency under the same load.

```mermaid
sequenceDiagram
    participant L as Load Generator
    participant N as Node API
    participant D as .NET API

    L->>N: 500 concurrent requests
    Note over N: Concurrency via event loop<br/>Single-core execution

    L->>D: 500 concurrent requests
    Note over D: Concurrency + Parallelism<br/>ThreadPool across cores
```

## Practical implications

- Throughput: .NET generally sustains higher throughput under CPU contention due to parallelism.
- Latency stability: .NET tends to have flatter p95/p99 under spikes.
- Scaling strategy: Node favors horizontal scaling (multiple processes/containers) or Worker Threads for CPU-bound tasks; .NET can scale vertically with cores plus horizontally.

## Related docs

- Architecture Overview: [OVERVIEW.md](./OVERVIEW.md)
- Pilot-0 Problems: [PILOT0_PROBLEMS.md](./PILOT0_PROBLEMS.md)
- Observability: [../observability/overview.md](../observability/overview.md)
- Benchmarks: [../benchmarks/PERFORMANCE_RESULTS.md](../benchmarks/PERFORMANCE_RESULTS.md)
