# Security in CI: CodeQL, Dependabot, and SBOM (CycloneDX)

Version: 1.0
Date: October 2025
Status: Ready

> **Note added when the project was frozen (December 2026):** this guide describes the pipeline as it ran while the project was active. Since then Dependabot is switched off, CodeQL no longer runs on a schedule and leaves `piloto-0` out, and the SBOM tools are pinned to fixed versions. See [SECURITY.md](../../../SECURITY.md).

---

## Overview

This guide explains how we secure the repository using:
- CodeQL for static application security testing (SAST)
- Dependabot for automated dependency updates
- CycloneDX SBOM generation to inventory components

These controls activate automatically once the repository is pushed to GitHub with the provided workflows.

---

## CodeQL (SAST)

- Scope: Node.js/TypeScript and .NET projects in this repo
- Triggers: Weekly schedule and on push/PR to default branches
- Findings: Vulnerabilities, insecure patterns, dataflow issues

How to review findings:
1. Go to GitHub → Security → Code scanning alerts
2. Filter by language (JavaScript/TypeScript or C#)
3. Open an alert to see code locations and dataflow traces
4. Fix, ignore with justification, or mark as false positive

Best practices:
- Triage weekly; no long-lived critical/high alerts
- Add tests with regression checks when fixing vulnerabilities
- Document suppressions with rationale and a follow-up issue if needed

---

## Dependabot (Dependency Updates)

- Ecosystems: npm, NuGet, Docker
- Schedule: Daily for security updates, weekly for version bumps
- Output: Pull Requests with changelogs and compatibility notes

Workflow:
1. Review the PR description (risk, changelog, release notes)
2. Run CI; ensure build/tests pass
3. Merge or pin versions if breaking changes are detected

Best practices:
- Prefer minor/patch updates promptly; plan majors
- Keep lockfiles committed
- Use version ranges consistent with your release policy

---

## SBOM (CycloneDX)

- Purpose: Inventory of components, licenses, and hashes
- Output: CycloneDX JSON files for Node.js and .NET
- Storage: Uploaded as GitHub Actions build artifacts

How to access SBOM artifacts:
1. Go to GitHub → Actions → SBOM workflow
2. Open the latest run and check the “Artifacts” section
3. Download the SBOM files (one per project) for audits or tooling

Best practices:
- Include SBOMs in release assets
- Scan SBOMs with policy tools (license compliance, vulnerabilities)
- Keep consistent artifact naming per project/module

---

## Policy and Governance

- Severity SLAs: Critical/High issues triaged within 2 business days
- PR gates: CI must be green; CodeQL must not introduce new critical alerts
- Audit trail: Link PRs to tracked vulnerabilities and close with references

---

## Troubleshooting

- Missing badges: Replace OWNER/REPO placeholders in README badges
- No CodeQL results: Ensure default branch matches the workflow’s branches
- SBOM empty: Verify package managers restore dependencies before generation

---

## References

- CodeQL: https://docs.github.com/code-security/code-scanning
- Dependabot: https://docs.github.com/code-security/dependabot
- CycloneDX: https://cyclonedx.org
