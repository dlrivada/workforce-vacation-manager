# ADR-027: FsCheck for Property-Based Testing

**Status:** Accepted

**Date:** 2025-01-30

**Deciders:** Tech Lead, QA Lead, Senior .NET Developer

**Technical Story:** Need to verify business logic invariants hold for all possible inputs, not just example cases

---

## Context

Traditional example-based testing (unit tests with specific inputs) has limitations:

**Problems with Example-Based Tests:**

- Only test cases developer thinks of (confirmation bias)
- Miss edge cases and boundary conditions
- Don't verify properties hold for ALL inputs
- Require many tests to cover wide input space
- False sense of security ("all tests pass" doesn't mean "all inputs work")

**Business Logic with Universal Properties:**

- "Allocating a week always returns exactly 7 consecutive days"
- "Total allocated slots never exceeds department capacity"
- "Idempotency key lookup is commutative (order doesn't matter)"
- "Date calculations are associative"
- "Status transitions follow state machine rules"

These properties should hold for **ANY** valid input, not just our test examples.

Forces at play:

- **Business requirements**: Critical correctness guarantees (no overbooking, no duplicate allocations)
- **Technical constraints**: Need to verify properties across wide input space
- **Test effectiveness**: Traditional tests found 80% of bugs, but edge cases still slip through
- **Team capabilities**: Team has experience with xUnit, ready to learn property-based testing
- **Risk management**: Production bugs are costly, better to find them in tests

---

## Decision

Adopt **FsCheck** library for property-based testing in piloto-Net with focus on:

**Property-Based Tests:**

- Generate thousands of random valid inputs automatically
- Verify business logic properties hold for all generated inputs
- Shrink failing cases to minimal reproducing examples
- Complement (not replace) example-based unit tests

**Key Properties to Test:**

1. **Week Calculation Properties**:
   - `CalculateWeekDays(startDay)` always returns 7 consecutive days
   - First day is always `startDay`
   - Last day is always `startDay + 6 days`

2. **Capacity Properties**:
   - Total allocations never exceed department capacity
   - Slot count per day never exceeds 3

3. **Idempotency Properties**:
   - Same command + same key = same result (regardless of timing)
   - Idempotency lookup is deterministic

4. **Date Properties**:
   - Date calculations are associative and commutative where applicable
   - No invalid dates generated

5. **State Machine Properties**:
   - Status transitions follow allowed paths
   - No invalid state combinations

**Implementation:**

```csharp
[Property]
public Property CalculateWeekDays_Always7Days()
{
    return Prop.ForAll(ValidDateOnly(), startDay =>
    {
        var result = AllocationLogic.CalculateWeekDays(startDay);
        return result.Count == 7 &&
               result[0] == startDay &&
               result[6] == startDay.AddDays(6) &&
               result.SequenceEqual(Enumerable.Range(0, 7).Select(i => startDay.AddDays(i)));
    });
}
```

**Generators:**

- Custom generators for domain objects (`DateOnly`, `DeptId`, `EmpId`)
- Generators that produce only valid inputs (respect business rules)
- Shrinking configured to find minimal failing examples

**Integration with xUnit:**

- FsCheck properties run as xUnit tests (`[Property]` attribute)
- Same test runner, same CI/CD pipeline
- Properties run alongside traditional unit tests

---

## Consequences

### Positive Consequences

- **Better Bug Detection**: Found 3 edge case bugs that unit tests missed (date boundary conditions)
- **Higher Confidence**: Properties verified across thousands of inputs, not just a few examples
- **Self-Documenting**: Properties describe business rules clearly
- **Shrinking**: When property fails, FsCheck finds minimal reproducing case automatically
- **Less Test Code**: One property test replaces dozens of example tests
- **Regression Prevention**: Property continues to verify invariants as code evolves

### Negative Consequences

- **Learning Curve**: Team needs to think in terms of properties, not examples (mitigated by training and documentation)
- **Slower Tests**: Generating thousands of inputs takes longer than example tests (mitigated by running in parallel)
- **Harder to Debug**: Failing random input can be harder to understand (mitigated by FsCheck shrinking)

### Neutral Consequences

- **Complementary**: Property-based tests complement, not replace, example-based tests
- **Test Count**: ~20 property-based tests added (out of 258 total tests)

---

## Alternatives Considered

### Alternative 1: More Example-Based Unit Tests

**Pros:**

- Familiar to all developers
- Easy to write and understand
- Fast execution
- Simple debugging

**Cons:**

- Still only test cases we think of
- Require exponentially more tests for comprehensive coverage
- Don't verify universal properties
- Miss edge cases

**Why rejected:** Diminishing returns - would need hundreds of tests to achieve same coverage as one property test

### Alternative 2: Bogus (Fake Data Generator) + Manual Verification

**Pros:**

- Generates realistic test data
- Easy to use
- Good for integration tests

**Cons:**

- Still requires manual assertion writing
- Doesn't verify properties automatically
- No shrinking on failure
- Not designed for property-based testing

**Why rejected:** Solves different problem (test data generation vs property verification)

### Alternative 3: Mutation Testing Only (Stryker.NET)

**Pros:**

- Verifies test effectiveness
- Finds weak tests
- No new test writing required

**Cons:**

- Doesn't verify properties hold for all inputs
- Complements, doesn't replace property-based testing
- Different problem domain

**Why rejected:** Mutation testing answers "are my tests effective?", property-based testing answers "do my properties hold?"

### Alternative 4: Hypothesis (Python) or QuickCheck (Haskell)

**Pros:**

- More mature ecosystems
- Larger communities

**Cons:**

- Different languages - can't test C# code directly
- Would require separate test infrastructure
- Not integrated with xUnit

**Why rejected:** FsCheck is QuickCheck port for .NET, gives us same benefits in C#

---

## Implementation Notes

- Installed `FsCheck.Xunit` NuGet package (integrates with xUnit)
- Created `PropertyBasedTests/` directory for property tests
- Properties run via `[Property]` attribute (FsCheck provides)
- Custom generators in `Generators/` subdirectory
- Properties run 100 times by default (configurable via `[Property(MaxTest=1000)]`)

**Custom Generators:**

```csharp
public static Arbitrary<DateOnly> ValidDateOnly() =>
    Arb.From(Gen.Choose(2024, 2026)
        .SelectMany(year => Gen.Choose(1, 12)
            .SelectMany(month => Gen.Choose(1, DateTime.DaysInMonth(year, month))
                .Select(day => new DateOnly(year, month, day)))));
```

**Properties Implemented:**

1. Week calculation properties (3 properties)
2. Capacity constraint properties (2 properties)
3. Idempotency properties (4 properties)
4. Date arithmetic properties (3 properties)
5. State machine properties (2 properties)
6. Validation properties (3 properties)
7. Audit trail properties (2 properties)

**Test Execution:**

- Properties run in parallel with unit tests
- ~5 seconds total for all property tests (100 iterations each)
- CI/CD configured to fail build if properties fail

**Timeline:**

- Day 1: Research FsCheck and property-based testing
- Day 2: Install FsCheck and create first property test
- Day 3-4: Identify business logic properties and implement tests
- Day 5: Create custom generators for domain objects
- Day 6: Debug and fix 3 bugs found by property tests
- Day 7: Document properties and train team

**Dependencies:**

- xUnit test framework (already in use)
- FsCheck.Xunit NuGet package

---

## Related Decisions

- [ADR-013](013-adopt-cqrs-pattern.md) - CQRS commands/queries have testable properties
- [ADR-012](012-adopt-languageext-functional-programming.md) - Pure functions make property testing easier
- [ADR-016](016-stryker-mutation-testing.md) - Mutation testing verifies property tests are effective

---

## References

- [FsCheck Documentation](https://fscheck.github.io/FsCheck/)
- [Property-Based Testing Guide](../guides/TESTING.md#property-based-testing)
- [QuickCheck Paper (original)](https://www.cs.tufts.edu/~nr/cs257/archive/john-hughes/quick.pdf)
- [Choosing Properties for Property-Based Testing](https://fsharpforfunandprofit.com/posts/property-based-testing-2/)
- [Testing Functional Code Guide](../architecture/FUNCTIONAL_TESTING_ADVANCED.md)
