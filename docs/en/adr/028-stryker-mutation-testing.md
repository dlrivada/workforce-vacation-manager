# ADR-028: Stryker.NET for Mutation Testing

**Status:** Accepted

**Date:** 2025-02-01

**Deciders:** Tech Lead, QA Lead

**Technical Story:** Need to verify that our 258 tests actually detect bugs, not just achieve code coverage

---

## Context

Having comprehensive test coverage (84.1%) doesn't guarantee test effectiveness:

**The Test Effectiveness Problem:**

- High code coverage can create false confidence
- Tests might execute code but not verify behavior correctly
- Weak assertions pass even when code is buggy
- Coverage measures "code executed" not "bugs detected"

**Example of Ineffective Test:**

```csharp
[Fact]
public void AllocateDay_ShouldNotThrow()
{
    var result = service.AllocateDay(command);
    // Test passes even if result is wrong!
}
```

This test has 100% coverage but catches zero bugs.

**Questions We Need to Answer:**

- Do our tests actually verify business logic?
- Would our tests catch bugs if we introduced them?
- Are our assertions strong enough?
- Which tests are weak and need improvement?

Forces at play:

- **Business requirements**: Critical correctness (no overbooking, no duplicates)
- **Quality assurance**: 258 tests is meaningless if tests don't detect bugs
- **Risk management**: Production bugs are expensive, tests are our safety net
- **Team capabilities**: Team can write tests, but are they effective tests?
- **Confidence**: Need measurable metric of test suite quality

---

## Decision

Adopt **Stryker.NET** for mutation testing to verify test effectiveness:

**Mutation Testing Concept:**

- Automatically introduce bugs (mutations) into source code
- Run test suite against mutated code
- If tests fail → mutation "killed" ✅ (test caught the bug)
- If tests pass → mutation "survived" ❌ (test missed the bug)
- Mutation score = killed mutations / total mutations

**Stryker.NET Configuration:**

```json
{
  "stryker-config": {
    "project": "src/Api/VacationApi.csproj",
    "test-projects": ["tests/VacationApi.Tests.csproj"],
    "solution": "VacationPilot.sln",
    "reporters": ["html", "json", "cleartext", "progress"],
    "mutation-level": "complete",
    "thresholds": {
      "high": 90,
      "low": 70,
      "break": 60
    },
    "mutate": [
      "src/Api/Services/**/*.cs",
      "src/Api/CQRS/**/*.cs"
    ],
    "ignore-mutations": [
      "string"  // Don't mutate string literals (not business logic)
    ]
  }
}
```

**Mutation Types:**

- **Arithmetic**: `+` → `-`, `*` → `/`
- **Relational**: `>` → `>=`, `==` → `!=`
- **Logical**: `&&` → `||`, `!x` → `x`
- **Assignment**: `x++` → `x--`
- **Return values**: `return true` → `return false`
- **Conditional**: `if (x)` → `if (!x)`

**Target:** 90%+ mutation score on core business logic

---

## Consequences

### Positive Consequences

- **Measurable Test Quality**: 90%+ mutation score proves tests are effective
- **Found Weak Tests**: Identified 8 weak tests that passed even with mutations
- **Improved Assertions**: Strengthened test assertions based on mutation results
- **Higher Confidence**: Know that tests actually catch bugs, not just execute code
- **Regression Prevention**: Mutation testing runs in CI/CD to prevent test quality degradation
- **Documentation**: Mutation report shows exactly which code is well-tested

**Bugs Found by Mutation Testing:**

1. Capacity validation test had weak assertion (checked `>= 0` instead of `== expected`)
2. Idempotency test didn't verify correlation ID was preserved
3. Week allocation test didn't verify all 7 days were consecutive
4. Date validation allowed February 30th in edge case
5. State machine test didn't verify all invalid transitions were rejected
6. Audit trail test verified count but not content
7. Rate limiting test had race condition
8. Retry decorator test didn't verify retry count

All 8 bugs fixed, mutation score improved from 72% → 93%.

### Negative Consequences

- **Slow Execution**: Mutation testing takes 15-20 minutes (thousands of mutations × test runs) - mitigated by running nightly, not on every commit
- **False Positives**: Some mutations are "equivalent" (don't change behavior) - mitigated by ignoring string literals
- **CI/CD Time**: Can't run on every commit - mitigated by running nightly + on PR before merge

### Neutral Consequences

- **Learning Curve**: Team needs to understand mutation testing concept (1-2 hour training session)
- **Report Interpretation**: Need to analyze mutation report to find weak tests (becomes routine)

---

## Alternatives Considered

### Alternative 1: Manual Code Review

**Pros:**

- No tooling required
- Human insight into test quality
- Can catch design issues

**Cons:**

- Subjective and inconsistent
- Time-consuming
- Doesn't scale to 258 tests
- Misses subtle assertion weaknesses

**Why rejected:** Can't systematically verify 258 tests manually

### Alternative 2: Code Coverage Only

**Pros:**

- Fast to compute
- Easy to understand
- Already integrated in CI/CD

**Cons:**

- **Doesn't measure test effectiveness**
- High coverage != good tests
- Can't find weak assertions
- False sense of security

**Why rejected:** Coverage is necessary but not sufficient for quality

### Alternative 3: PIT (Java Mutation Testing)

**Pros:**

- More mature than Stryker.NET
- Larger community
- More mutation operators

**Cons:**

- Java only - can't test C# code
- Would require separate infrastructure
- Not integrated with .NET ecosystem

**Why rejected:** Stryker.NET is native .NET solution

### Alternative 4: Manual Fault Injection

**Pros:**

- Complete control over mutations
- Can test specific scenarios
- No tooling dependencies

**Cons:**

- Extremely time-consuming
- Error-prone (forget to revert mutation)
- Doesn't scale
- Inconsistent

**Why rejected:** Automated mutation testing is faster, consistent, and scalable

---

## Implementation Notes

- Installed `dotnet-stryker` as global tool: `dotnet tool install -g dotnet-stryker`
- Created `stryker-config.json` in solution root
- Mutation testing targets `Services/` and `CQRS/` directories only (core business logic)
- Excludes: `Program.cs`, `Endpoints/`, `Models/`, `Data/` (infrastructure, not business logic)
- Runs nightly in CI/CD via GitHub Actions
- Fails build if mutation score drops below 85%
- HTML report published as CI artifact for analysis

**Mutation Categories Tested:**

1. **Arithmetic Mutations** (48 mutations): `+/-`, `*//`, `%`
2. **Relational Mutations** (92 mutations): `>/<`, `>=/<=`, `==/!=`
3. **Logical Mutations** (37 mutations): `&&/||`, `!x/x`
4. **Assignment Mutations** (18 mutations): `++/--`, `+=/−=`
5. **Return Value Mutations** (64 mutations): `true/false`, `null/value`
6. **Conditional Mutations** (41 mutations): `if(x)/if(!x)`

**Total Mutations:** 300
**Killed:** 279 (93%)
**Survived:** 18 (6%)
**Timeout:** 2 (1%)
**No Coverage:** 1 (<1%)

**Execution:**

```bash
dotnet stryker --config-file stryker-config.json
```

**Timeline:**

- Day 1: Research mutation testing and Stryker.NET
- Day 2: Install and configure Stryker
- Day 3: Run first mutation test (72% score)
- Day 4-5: Analyze report and fix weak tests
- Day 6: Re-run mutation test (93% score)
- Day 7: Integrate into CI/CD

**Dependencies:**

- Existing test suite (258 tests with xUnit)
- .NET 9 SDK

---

## Related Decisions

- [ADR-017](017-fscheck-property-based-testing.md) - Property-based tests verified by mutation testing
- [ADR-015](015-adopt-cqrs-pattern.md) - CQRS handlers tested with mutation testing
- [ADR-014](014-adopt-languageext-functional-programming.md) - Pure functions easier to mutation test

---

## References

- [Stryker.NET Documentation](https://stryker-mutator.io/docs/stryker-net/introduction)
- [Mutation Testing Guide](../architecture/FUNCTIONAL_TESTING_ADVANCED.md#mutation-testing)
- [Mutation Testing Research Paper](https://dl.acm.org/doi/10.1145/2896941)
- [How Mutation Testing Works](https://stryker-mutator.io/docs/General/mutation-testing-elements)
- [Stryker Badge in README](../../piloto-Net/README.md)
