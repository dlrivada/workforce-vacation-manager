# Vacation Pilot Onboarding Tour

> This guided journey is designed for a new engineer joining the Vacation Management Pilot comparison. Follow each step in order; every section ends with a pointer to the next activity so you always know what comes next.

## Table of Intentions

1. [Understand Audience & Goals](#1-understand-audience--goals)
2. [Prep Before Cloning](#2-prep-before-cloning)
3. [Clone & Workspace Orientation](#3-clone--workspace-orientation)
4. [Install & Verify Tooling](#4-install--verify-tooling)
5. [Automation Scripts Primer](#5-automation-scripts-primer)
6. [Spin Up the Baseline Pilot](#6-spin-up-the-baseline-pilot)
7. [Investigate Baseline Weaknesses](#7-investigate-baseline-weaknesses)
8. [Launch the Nodejs Pilot](#8-launch-the-nodejs-pilot)
9. [Run Nodejs Quality Gates](#9-run-nodejs-quality-gates)
10. [Launch the NET Pilot](#10-launch-the-net-pilot)
11. [Run NET Quality Gates](#11-run-net-quality-gates)
12. [Stress & Performance Exercises](#12-stress--performance-exercises)
13. [Observability Deep Dive](#13-observability-deep-dive)
14. [Documentation & ADR Trail](#14-documentation--adr-trail)
15. [Security & Governance Checks](#15-security--governance-checks)
16. [Plan Your Next Contributions](#16-plan-your-next-contributions)

---

## 1. Understand Audience & Goals

**You are** an engineer who needs to evaluate, operate, and extend the three pilots that implement the vacation allocation system. By the end of this tour you will:

- Stand up every pilot and switch between them with confidence.
- Run automated tooling for data seeding, tests, benchmarks, and stress scenarios.
- Inspect observability dashboards and correlate metrics with pilot behaviour.
- Navigate documentation (guides, ADRs, architecture) without guesswork.

**Next stop:** gather prerequisites so your laptop is ready.

---

## 2. Prep Before Cloning

Review the high-level background so the repository structure makes sense:

- `README.md` — comparison overview in both English and Spanish.
- `docs/en/maps/DOCUMENTATION_MAP.md` — master index of all knowledge.
- `docs/en/executive/EXECUTIVE_SUMMARY.md` — why the pilots exist and key findings.

Confirm you have access to the private repository (`dlrivada/workforce-vacation-manager`). If you are missing permissions, coordinate with the maintainer before proceeding.

**Next stop:** copy the code onto your machine.

---

## 3. Clone & Workspace Orientation

```bash
# Choose your working directory first
cd ~/dev

git clone git@github.com:dlrivada/workforce-vacation-manager.git vacations-pilot
cd vacations-pilot
```

Skim the top-level structure to develop spatial awareness:

```
vacations-pilot/
├── scripts/                     # Cross-pilot automation (dotnet run --file ...)
│   ├── Shared/ScriptSupport/    # Shared utilities for single-file C# scripts
│   └── *.cs                     # Benchmarking, load testing, monitoring, data tasks
├── piloto-0/                    # Baseline (MongoDB) implementation with intentional flaws
├── piloto-NodeJs/               # Node.js + TypeScript pilot using MySQL
├── piloto-Net/                  # .NET 10 + C# 14 pilot using PostgreSQL (recommended)
├── observability/               # Prometheus, Grafana, Loki, Promtail configurations
├── docs/                        # Bilingual documentation (English + Spanish mirrors)
├── tests/                       # Shared load testing scenarios (Artillery)
├── badges/                      # Coverage and quality badges
└── .backup/                     # Archived PowerShell scripts (historical reference)
```

**Next stop:** ensure the required toolchain is installed (or upgraded).

---

## 4. Install & Verify Tooling

Follow the instructions in the main `README.md` > Requirements section. Quick checklist:

| Tool | Minimum Version | Validation Command |
|------|-----------------|--------------------|
| Docker Desktop (or Engine + compose) | Latest stable | `docker compose version` |
| .NET SDK | 10.0.100 | `dotnet --info` |
| Node.js | 20.x | `node --version` |
| npm | 10.x | `npm --version` |
| PowerShell 7+ (optional) | 7.3+ | `pwsh --version` |

If anything is missing, install per OS:

- **Windows**: winget or official installers.
- **macOS**: Homebrew packages (`brew install --cask powershell`, `brew install --cask docker`).
- **Linux**: Native package managers; Docker Engine plus compose plugin is sufficient.

**Next stop:** learn how automation scripts standardise every workflow.

---

## 5. Automation Scripts Primer

All operational tasks are single-file C# scripts executed via the .NET CLI. Familiarise yourself with key entrypoints:

| Script | Purpose |
|--------|---------|
| `scripts/initialize-test-data.cs` | Seed databases for all pilots. |
| `scripts/reset-test-data.cs` | Rewind databases to a clean base state. |
| `scripts/start-benchmarks.cs` | Launch benchmark orchestrations. |
| `scripts/EXTREME-load-test.cs` | Execute multi-pilot stress scenarios. |
| `scripts/monitor-system.cs` | Tail metrics/logs during load generation. |

Run a dry command to ensure everything compiles:

```bash
dotnet run --file scripts/initialize-test-data.cs -- --help
```

Each script accepts arguments—open the file content for inline documentation or read `scripts/Shared/ScriptSupport` helpers for reusable patterns.

**Next stop:** bring up the baseline pilot to witness the “broken” behaviours we must fix.

---

## 6. Spin Up the Baseline Pilot

```bash
cd piloto-0
docker-compose up -d
```

Endpoints:

- API: `http://localhost:3000`
- Web UI: `http://localhost:3000/app`
- Swagger UI: `http://localhost:3000/api-docs`

Validate health:

```bash
curl http://localhost:3000/health
```

If you need seed data:

```bash
cd ..
dotnet run --file scripts/initialize-test-data.cs -- --pilot baseline
```

**Next stop:** inspect where this pilot fails so the improvements in later pilots make sense.

---

## 7. Investigate Baseline Weaknesses

Read `docs/en/architecture/PILOT0_PROBLEMS.md` alongside hands-on checks:

1. Run Artillery load to trigger overbooking:

   ```bash
   cd tests/artillery
   docker compose run --rm artillery run opening-window.yml
   ```

2. Examine race conditions via the audit trail (`GET /admin/audit-trail`).
3. Confirm the absence of idempotency by replaying the same request.

Document your findings; the team expects newcomers to articulate why `piloto-0` is unsuitable for production.

**Next stop:** experience the first production-ready pilot in Node.js.

---

## 8. Launch the Nodejs Pilot

```bash
cd piloto-NodeJs
docker-compose up -d
```

Primary endpoints:

- API: `http://localhost:3000`
- Frontend (React via Vite): `http://localhost:5173`
- Swagger UI: `http://localhost/3000/api-docs`
- Metrics: `http://localhost:3000/metrics`

Use the provided `.http` file to exercise endpoints (`piloto-NodeJs/api-requests.http`).

**Next stop:** enforce quality gates so you trust this pilot’s improvements.

---

## 9. Run Nodejs Quality Gates

Backend tests (Jest):

```bash
cd piloto-NodeJs/api
npm install
npm test                     # Full suite (unit + integration)
npm run test:unit
npm run test:integration
npm run test:coverage
```

Load testing scenario:

```bash
cd ../tests/artillery
npx artillery run stress-controlled.yml
```

Static analysis:

```bash
cd ../../api
npm run lint
npm run format:check
```

Review `docs/en/guides/TESTING.md` > Node.js section for context. When satisfied, proceed to the .NET pilot.

**Next stop:** start the .NET pilot and observe the architectural patterns that unlock higher concurrency.

---

## 10. Launch the NET Pilot

```bash
cd piloto-Net
docker-compose up -d
```

Primary endpoints:

- API: `https://localhost:5000` (supports HTTP/3, HTTP/2, HTTP/1.1)
- Swagger: `https://localhost:5000/swagger`
- React frontend: `http://localhost:5174`
- Blazor frontend: `http://localhost:5173`
- Metrics: `http://localhost:5000/metrics`

Trust certificate prompts on first launch (development cert issued by ASP.NET). Refer to `docs/en/guides/DEPLOYMENT.md` for TLS details.

**Next stop:** execute the rich testing suite that validates the .NET pilot.

---

## 11. Run NET Quality Gates

Backend tests:

```bash
cd piloto-Net
dotnet test
 dotnet test --collect:"XPlat Code Coverage"
dotnet test --filter "Category=Integration"
dotnet test --filter "Category=Property"
```

Mutation testing:

```bash
cd tests
dotnet stryker
```

Performance micro-benchmarks:

```bash
cd ../Benchmarks
dotnet run -c Release
```

Frontend tests:

```bash
cd ../blazor-front.Tests
dotnet test
cd ../front
npm install
npm test
```

Review coverage badges in `/badges` after runs update local reports. Consult `docs/en/architecture/FUNCTIONAL_TESTING_ADVANCED.md` for methodology.

**Next stop:** push all pilots under coordinated stress and compare behaviour.

---

## 12. Stress & Performance Exercises

Use the cross-pilot stress script:

```bash
cd ../..
dotnet run --file scripts/EXTREME-load-test.cs
```

While it runs, monitor logs and metrics (`dotnet run --file scripts/monitor-system.cs`). After completion, compare results against `docs/en/benchmarks/PERFORMANCE_RESULTS.md` and the Executive Summary. Note the latency gap (p95) and CPU utilisation differences.

**Next stop:** visualise telemetry through the observability stack.

---

## 13. Observability Deep Dive

Bring up the stack defined in `docker-compose.observability.yml` (see `docs/en/observability/overview.md` for prerequisites).

```bash
docker compose -f docker-compose.observability.yml up -d
```

Key dashboards:

- Grafana: `http://localhost:3002`
  - Dashboard: **Node.js vs .NET Comparative Analysis**.
- Loki logs accessible via Grafana Explore.
- Prometheus direct: `http://localhost:9090` (if exposed).

Correlate metrics with the stress run you just executed. Capture screenshots or notes for onboarding validation.

**Next stop:** learn where design decisions are captured so you can justify the architecture.

---

## 14. Documentation & ADR Trail

Use the documentation map to branch into detail:

- `docs/en/maps/DOCUMENTATION_MAP.md` — topic-by-topic navigation.
- Architecture deep dives (`docs/en/architecture/*.md`):
  - `OVERVIEW.md`
  - `CQRS_PATTERN.md`
  - `DECORATOR_PATTERN.md`
  - `PURE_FUNCTIONAL_ARCHITECTURE.md`
- Decision records (`docs/en/adr`) — start with `016-testing-strategy-all-pilots.md`.
- Standards and guides (`docs/en/standards`, `docs/en/guides`).

Take notes of at least two ADRs you read; the team expects knowledge of rationale, not just implementation.

**Next stop:** verify security posture and governance automation.

---

## 15. Security & Governance Checks

Review GitHub Actions workflows in `.github/workflows` (CodeQL, SBOM generation, coverage). Confirm you can download artifacts from recent runs:

1. Open the repository in GitHub > Actions.
2. Inspect `codeql.yml` and `sbom.yml` runs.
3. Download SARIF and SBOM artifacts.

Revisit `docs/en/guides/SECURITY_CI.md` for pipeline hardening details. Also read `docs/en/provenance/PROVENANCE.md` to understand compliance stance.

**Next stop:** align on your first contribution or learning path.

---

## 16. Plan Your Next Contributions

Suggested follow-up actions once onboarding completes:

- Add a new benchmark or expand Artillery scenarios (`tests/artillery`).
- Draft improvements in documentation, especially the forthcoming Spanish version of this tour.
- Pick an ADR to propose (follow `docs/en/adr/README.md` guidelines if present).
- Coordinate with the team on backlog items; knowing both pilots allows informed trade-offs.

Finally, validate completion with your mentor by sharing:

1. Summary of each pilot’s strengths/weaknesses.
2. Screenshots or notes from Grafana.
3. Test results (at least once per pilot).
4. Documentation pages you studied (architecture, ADRs, standards).

Congratulations—your environment, knowledge, and tooling now cover 100% of the project surface.
