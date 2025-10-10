# Provenance (Clean-room) — Record

Last updated: 2025-10-08
Owner: Repository Author

## 0) Purpose and scope

- Purpose: demonstrate that the design and implementation of this repository are based on public principles, neutral specification, and original work, without incorporating third-party materials.
- Repository scope: comparative pilots (.NET and Node.js) for a vacation allocation system with concurrency control, idempotency, observability, and auditing; includes example front-ends and a shared observability stack.

---

## 1) Neutral specification (working base)

Problem description (abstract, without third-party details):

- Domain: allocation of scarce resources (vacations) by day/department/period.
- Main invariants:
  - Maximum 3 slots per day/period/department.
  - Idempotency via Idempotency-Key header in bookings.
  - Transactional consistency and isolation to prevent overbooking.
  - Audit of changes and significant events.
  - Observability with metrics/logs/traces.
- Business rules (general):
  - Reject the 4th request for the same day (HTTP 409) when 3 confirmed bookings exist.
  - Client retries with the same Idempotency-Key must return the same result.
  - Configurable opening window (Artillery test `tests/artillery/opening-window.yml`).
- API contracts:
  - Node.js: `piloto-NodeJs/api-specification.json`
  - .NET: `piloto-Net/api-specification.json`
- Exclusions: no replication of design, names, or structures of any third-party system.

Public sources supporting the specification (examples):

- ACID and pessimistic locking (documentation from MySQL/PostgreSQL/SQLite)
- HTTP idempotency patterns (vendor blogs, API guides)
- Observability (Prometheus, Grafana, Loki, Jaeger, OpenTelemetry)
- Official Node.js/.NET and ORMs documentation (TypeORM, Dapper; EF Core used only for comparison in docs)

Public references table:

- MySQL InnoDB Locks/Transactions — <https://dev.mysql.com/doc/refman/8.0/en/innodb-transaction-model.html> — Reason: isolation/locks.
- PostgreSQL Concurrency/Transactions — <https://www.postgresql.org/docs/current/mvcc.html> — Reason: isolation/locks.
- HTTP Idempotency Keys (Stripe) — <https://stripe.com/docs/idempotency> — Reason: idempotency contract.
- HTTP Idempotent Methods (MDN) — <https://developer.mozilla.org/en-US/docs/Glossary/Idempotent> — Reason: general context.
- OpenTelemetry — <https://opentelemetry.io/docs/> — Reason: tracing/metrics.
- Prometheus — <https://prometheus.io/docs/introduction/overview/> — Reason: metrics.
- Grafana — <https://grafana.com/docs/> — Reason: dashboards.

---

## 2) Decision traceability (ADRs)

Relevant ADRs:

- `docs/es/adr/001-use-pessimistic-locking.md` — Use of pessimistic locking.
- `docs/es/adr/002-implement-idempotency-pattern.md` — Idempotency pattern.
- `docs/es/adr/003-two-phase-commit-for-weeks.md` — Orchestration for weeks.
- `docs/es/adr/004-complete-audit-trail.md` — Full audit trail.
- `docs/es/adr/005-database-selection.md` — DB selection (MySQL/PostgreSQL/SQLite).
- `docs/es/adr/006-orm-vs-micro-orm.md` — ORM choice.
- `docs/es/adr/007-http3-support-dotnet.md` — HTTP/3 support in .NET.
- `docs/es/adr/008-observability-stack.md` — Observability stack.
- `docs/es/adr/009-api-contract-design.md` — API contract design.
- `docs/es/adr/010-docker-deployment.md` — Docker deployment.
- `docs/es/adr/011-3-tier-monolithic-architecture.md` — 3-tier monolithic.

Each ADR includes context, alternatives, decision, and references.

---

## 3) AI-assisted contributions

- Tool(s): coding assistant AI.
- Usage mode: generation from repository neutral specification + human review, without providing third-party code or confidential materials.
- Evidence: prompts available upon request; commits with descriptive messages; design docs (ADRs and guides) in `docs/es`.
- Human review process (applied):
  - Validate no unique third-party names/structures are introduced.
  - Align with repo standards (`docs/es/CODE_DOCUMENTATION_STANDARDS.md`).
  - Testing and documentation (`docs/es/TESTING.md`).

---

## 4) Dependencies and licenses

- Repo license: MIT (see `LICENSE`).
- Main dependencies and SBOM (exact inventory pending):

| Component | Manager | Suggested inventory | SBOM (optional) |
|---|---|---|---|
| Node (piloto-NodeJs) | npm | `npm ls --json` | `npx @cyclonedx/cyclonedx-npm --json` |
| .NET (piloto-Net) | dotnet | `dotnet list package --include-transitive` | `dotnet CycloneDX` |

- Status (pending CI):
  - [ ] Dependencies audited.
  - [ ] Licenses compatibility verified.
  - [ ] SBOM generated.

---

## 5) Automated scans and security

- Recommended in CI:
  - CodeQL (.NET and Node code).
  - Secret scanning (avoid accidental keys/credentials).
  - Dependabot (npm, NuGet, Docker images).
- Status (pending public CI configuration):
  - [ ] CodeQL enabled.
  - [ ] Secret scanning enabled.
  - [ ] Dependabot enabled.

---

## 6) Naming and data controls

- Names/schemas: generic domain identifiers are used (e.g., `day_slots`, `audit_event`, `idempotency_key`), not unique third-party names.
- Data: no real data or proprietary examples; synthetic test data (`tests/`, `scripts/`).

---

## 7) Author statements

I declare that:

- I have not used, copied, transcribed, or adapted code, documentation, or data from previous employers or third parties.
- I do not possess artifacts from the system that inspired the problem; the work is based on public practices and general experience.
- I can justify each decision with public sources and technical reasoning.

Signature: ____________________
Name: __________________
Date: ____________________

---

## 8) External review (optional)

Reviewer without exposure to original system:

- Name/Role: __________________
- Review scope: [docs, contracts, code, licenses]
- Findings:
  - [ ] No references to third-party materials.
  - [ ] Consistent neutral specification.
  - [ ] Licenses and dependencies OK.
- Date and outcome: __________________

---

## 9) Attached evidence (index)

- `docs/es/adr/` — Architecture decision records.
- `docs/es/` — Specifications, guides, and comparisons.
- `piloto-NodeJs/api-specification.json` — Node API contract.
- `piloto-Net/api-specification.json` — .NET API contract.
- `tests/` — Tests and scenarios (includes Artillery: `tests/artillery/opening-window.yml`).
- CI/Reports — (pending) links to CodeQL/Dependabot if configured.

### How to view SBOMs (when the repo is on GitHub)

1. Go to the repository “Actions” tab.
2. Open the latest run of the “Generate SBOMs” workflow.
3. Download the “sboms” artifact containing:

- `piloto-NodeJs/sbom-node.json`
- `piloto-Net/sbom-dotnet/*.json`

---

## 10) Maintenance and changes

- Review frequency: at feature closures or monthly.
- Provenance changelog:
  - 2025-10-08 — First version of the provenance record.
