# Project Leadership Playbook

> Audience: project leads or engineering managers who need a fast yet thorough orientation to the Vacation Management Pilot comparison. Read this document sequentially; each section ends with suggested next actions so you can guide your team with confidence.

## 1. Frame the Mission

- **Business trigger**: multiple business units reported that vacation allocations were colliding under high demand; the existing tooling could not guarantee fairness or consistency.
- **Goal**: study the problem end-to-end, propose corrective actions, and document the journey so the wider organisation can reuse the learnings.
- **Leadership takeaway**: keep reminding the team that this repository is a *research lab*—evidence, not assumptions, drives decisions.

**Next:** communicate the mission to stakeholders using the [Executive Summary](EXECUTIVE_SUMMARY.md).

## 2. Reproduce the Incident Safely

- We built `piloto-0`, a **baseline implementation** that isolates the original behaviour in a controlled dockerised environment (Node.js + MongoDB).
- Purpose: prove that race conditions, missing transactions, and lack of idempotency are real and measurable.
- Validation steps:
  1. Deploy with `docker-compose up -d`.
  2. Seed sample data via `scripts/initialize-test-data.cs` (baseline option).
  3. Run load (`tests/artillery/opening-window.yml`) to observe overbooking.
- Leadership value: you now have a reproducible testcase to discuss with Ops, QA, or executives without touching production.

**Next:** capture findings in a short memo or ADR (`docs/en/adr` template) before discussing solutions.

## 3. Prototype a Fix with Existing Stack

- `piloto-NodeJs` mirrors the organisation’s current technology (Node.js 20, TypeScript, MySQL).
- Objectives:
  - Introduce pessimistic locking, idempotency keys, and auditing while staying within the familiar stack.
  - Keep operations comfortable with the known toolchain.
- Quality gates:
  - Jest unit/integration tests: `npm test`, `npm run test:integration`.
  - Artillery scenarios: `stress-controlled.yml`, `opening-window.yml`.
  - Linting/formatting: `npm run lint`, `npm run format:check`.
- Leadership note: this shows “how we would patch production today” and gives stakeholders reassurance that the problem is solvable without new technology.

**Next:** review metrics in Grafana to confirm latency and error improvements over `piloto-0`.

## 4. Engineer a Strategic Upgrade

- `piloto-Net` explores a modernised stack (ASP.NET Core 10, PostgreSQL, Redis) optimised for concurrency.
- Rationale: after validating the fix, leadership evaluated long-term scalability and determined the current stack would struggle beyond ~50 concurrent users.
- Enhancements include CQRS, Dapper micro-ORM, LanguageExt functional patterns, advisory locks, and multi-channel frontends (Blazor + React).
- Quality strategy:
  - 290+ xUnit tests, property-based checks, mutation testing (Stryker.NET), Verify snapshots.
  - BenchmarkDotNet suites to measure decorator overhead and service latency.
  - Stress comparison script `scripts/EXTREME-load-test.cs` to juxtapose Node.js vs .NET behaviour.
- Leadership insight: investing in a second pilot was a deliberate move to future-proof the platform and collect comparative data before any migration decision.

**Next:** present the comparative metrics using [Performance Results](../benchmarks/PERFORMANCE_RESULTS.md).

## 5. Institutionalise Testing & Validation

- Baseline tests document what *must never regress* (even if behaviour is flawed).
- Node.js tests confirm the short-term fix is solid.
- .NET tests set the bar for the future state.
- Cross-cutting scripts (`scripts/test-api.cs`, `test-api-extended.cs`) provide reproducible smoke suites.
- Leadership task: make running these suites a prerequisite for approvals or demos.

**Next:** integrate key scripts into your team’s onboarding using the [Onboarding Tour](../guides/ONBOARDING_TOUR.md).

## 6. Operate with Observability from Day One

- Shared observability stack (`docker-compose.observability.yml`) delivers Prometheus, Grafana, Loki, Jaeger.
- APIs expose metrics (`/metrics`), logs stream into Loki, traces flow to Jaeger.
- There is a dedicated Grafana dashboard named **“Node.js vs .NET Comparative Analysis”** that leadership can use in reviews.
- Leadership best practice: keep the dashboard on a big screen during test runs; invite Ops to critique the signals.

**Next:** codify runbooks or alerts after reviewing `docs/en/observability/overview.md`.

## 7. Govern Through Documentation

- Documentation is bilingual and structured: architecture, guides, ADRs, standards, benchmarks, observability, provenance.
- Leadership responsibility: ensure every significant decision lands in an ADR (`docs/en/adr`).
- Critical references:
  - [Architecture Overview](../architecture/OVERVIEW.md)
  - [Pilot-0 Problems](../architecture/PILOT0_PROBLEMS.md)
  - [CQRS Pattern](../architecture/CQRS_PATTERN.md)
  - [Testing Guide](../guides/TESTING.md)
  - [Security CI](../guides/SECURITY_CI.md)
  - [Documentation Map](../maps/DOCUMENTATION_MAP.md)
- Playbook tip: during steering meetings, keep the map open to quickly jump to the right dossier.

**Next:** assign documentation sections to deputies so updates never bottleneck on one person.

## 8. Enforce Quality & Workflow Standards

- Templates and automation in use:
  - ADR format (`docs/en/adr` skeleton) for decisions.
  - `CLAUDE.md` for contribution rules (parity EN/ES, lint expectations).
  - Coding style & linting configs (ESLint, Prettier, .editorconfig).
  - Badges for coverage, CodeQL, SBOM, Conventional Commits, private repo flag.
  - GitHub Actions: coverage, CodeQL, SBOM generation—all green builds are artefacted.
- Leadership checklist before sign-off:
  1. Lint/tests passing locally and in CI.
  2. Documentation map updated (EN + ES).
  3. ADR logged if a decision affects architecture or process.
  4. Security artefacts (CodeQL SARIF, SBOM) archived.

**Next:** schedule periodic reviews of `.github/workflows` to keep automation aligned with policy.

## 9. Coach the Team on the Narrative

- Story the journey clearly:
  1. Understand the business pain.
  2. Reproduce the issue safely (`piloto-0`).
  3. Fix it with current tech (`piloto-NodeJs`).
  4. Optimise for the future (`piloto-Net`).
  5. Validate relentlessly (tests, benchmarks, observability).
  6. Capture knowledge (docs, ADRs, templates).
- Leadership action: use this narrative in onboarding, retrospectives, and executive briefings to align everyone on the why, what, and how.

**Next:** adapt this playbook into your local wiki or leadership training.

## 10. Immediate To-Do List for the New Lead

1. **Read** the Executive Summary and this playbook end-to-end.
2. **Run** the three pilots sequentially, executing the smoke scripts in each.
3. **Inspect** Grafana during `scripts/EXTREME-load-test.cs` and capture screenshots.
4. **Review** at least two ADRs and plan future decision records.
5. **Meet** with QA and Ops to align on the observability stack and testing cadence.
6. **Assess** current CI workflows; note any additional gates you need for your projects.
7. **Share** a one-page briefing with leadership citing evidence gathered.

> With these steps complete, you will not only understand the technical solution but also model the governance and documentation standards expected from a project lead in this organisation.
