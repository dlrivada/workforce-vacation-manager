# Testing Guide

Last Updated: 2025-10-31

This guide covers comprehensive testing procedures for all vacation allocation pilots, with special emphasis on the advanced testing techniques implemented in the .NET pilot.

---

## Overview

The project demonstrates modern testing best practices across three implementations:

- **piloto-0** (Baseline): 14 passing tests, 2 pending - demonstrates pre-modern testing approaches
- **piloto-NodeJs**: 32 passing tests, ~48% coverage - conventional testing with Jest
- **piloto-Net**: ⭐ **258 passing tests, 84.1% coverage** - comprehensive testing with advanced techniques

## Table of Contents

- [Prerequisites](#prerequisites)
- [Unit Tests](#unit-tests)
- [Integration Tests](#integration-tests)
- [Property-Based Testing with FsCheck](#property-based-testing-with-fscheck)
- [Snapshot Testing with Verify](#snapshot-testing-with-verify)
- [Contract Testing](#contract-testing)
- [Mutation Testing with Stryker.NET](#mutation-testing-with-strykernet)
- [Performance Benchmarking with BenchmarkDotNet](#performance-benchmarking-with-benchmarkdotnet)
- [Load Testing](#load-testing)
- [Manual Testing](#manual-testing)
- [Test Results Storage and Reporting](#test-results-storage-and-reporting)

---

## Prerequisites

Before running tests, ensure you have:

- Development dependencies installed
- Test databases configured
- Docker running (for integration tests)
- Artillery installed (for load testing)

---

## Unit Tests

### Node.js Pilot

```bash
# Navigate to Node.js pilot
cd piloto-NodeJs/api

# Install dependencies
npm install

# Run all tests
npm test

# Run tests with coverage
npm run test:coverage

# Watch mode for development
npm run test:watch
```

### .NET Pilot

```bash
# Navigate to .NET solution
cd piloto-Net

# Restore dependencies
dotnet restore

# Run all tests
dotnet test

# Run tests with coverage
dotnet test /p:CollectCoverage=true

# Run specific test project
dotnet test src/Api.Tests/Api.Tests.csproj
```

---

## Integration Tests

Integration tests require running database containers.

### Setup Test Databases

```bash
# Start test databases
docker-compose -f docker-compose.test.yml up -d

# Verify databases are running
docker ps | grep -E "mysql|postgres"
```

### Run Integration Tests

**Node.js:**

```bash
# Set test environment
export NODE_ENV=test
export DB_HOST=localhost
export DB_PORT=3306

# Run integration tests
npm run test:integration
```

**.NET:**

```bash
# Set test environment
export ASPNETCORE_ENVIRONMENT=Test
export CONNECTIONSTRINGS__DEFAULTCONNECTION="Host=localhost;Database=vacations_test;Username=app;Password=app"

# Run integration tests
dotnet test --filter Category=Integration
```

---

## Property-Based Testing with FsCheck

### Overview

Property-based testing verifies that your code satisfies universal properties across a wide range of inputs, rather than testing specific examples.

**Goal**: Find edge cases that example-based tests miss.

### What is Property-Based Testing?

Instead of writing:

```csharp
// Example-based test
[Fact]
public void CalculateWeekDays_Returns7Days()
{
    var result = AllocationLogic.CalculateWeekDays(new DateOnly(2026, 1, 15));
    Assert.Equal(7, result.Count);
}
```

You write:

```csharp
// Property-based test
[Property]
public Property CalculateWeekDays_Always7Days()
{
    return Prop.ForAll(ValidDateOnly(), startDay =>
    {
        var result = AllocationLogic.CalculateWeekDays(startDay);
        return result.Count == 7;  // Property that must ALWAYS hold
    });
}
```

FsCheck generates hundreds of random `startDay` values and verifies the property holds for ALL of them.

### Running Property Tests

```bash
cd tests
dotnet test --filter "Category=Property"
```

### Benefits

1. **Finds edge cases**: Tests with random dates, years 1-9999, leap years, etc.
2. **Documents invariants**: Properties describe what should ALWAYS be true
3. **Higher confidence**: 100 random cases > 3 hand-picked examples
4. **Regression detection**: Catches bugs that slip through example-based tests

### Example Properties

**AllocationLogic**:

```csharp
[Property]
public Property CalculateWeekDays_ConsecutiveDays()
{
    return Prop.ForAll(ValidDateOnly(), startDay =>
    {
        var result = AllocationLogic.CalculateWeekDays(startDay);
        return result.Zip(result.Skip(1)).All(pair =>
            pair.First.AddDays(1) == pair.Second);
    });
}

[Property]
public Property IsDayFull_ReturnsFalseForLessThan3()
{
    return Prop.ForAll(
        Gen.Choose(0, 2),  // Generate 0, 1, or 2
        usedSlots => AllocationLogic.IsDayFull(usedSlots) == false
    );
}
```

**RequestValidation**:

```csharp
[Property]
public Property ValidDay_AcceptsCurrentAndFutureYears()
{
    return Prop.ForAll(FutureDateOnly(), day =>
    {
        var result = RequestValidation.ValidateDay(day);
        return result.IsRight;  // Should succeed for all future dates
    });
}
```

### Custom Generators

```csharp
public static Arbitrary<DateOnly> ValidDateOnly() =>
    Arb.From(Gen.Choose(1, 3000).SelectMany(year =>
        Gen.Choose(1, 12).SelectMany(month =>
            Gen.Choose(1, DateTime.DaysInMonth(year, month)).Select(day =>
                new DateOnly(year, month, day)))));

public static Arbitrary<DateOnly> FutureDateOnly() =>
    Arb.From(Gen.Choose(2026, 2099).SelectMany(year =>
        Gen.Choose(1, 12).SelectMany(month =>
            Gen.Choose(1, DateTime.DaysInMonth(year, month)).Select(day =>
                new DateOnly(year, month, day)))));
```

### Shrinking

When FsCheck finds a failing test case, it automatically **shrinks** the input to the simplest failing example:

```
Initial failure: CalculateWeekDays(DateOnly(2047, 8, 23)) failed
Shrinking...
Minimal failing case: CalculateWeekDays(DateOnly(2026, 1, 1)) failed
```

This makes debugging much easier.

### Best Practices

1. **Test invariants, not examples**: What must ALWAYS be true?
2. **Use custom generators**: Generate only valid domain values
3. **Start simple**: Begin with basic properties, add complex ones later
4. **Combine with unit tests**: Properties find edge cases, unit tests document specific examples

### References

- [FsCheck Documentation](https://fscheck.github.io/FsCheck/)
- [Property-Based Testing Guide](https://fsharpforfunandprofit.com/posts/property-based-testing/)

---

## Contract Testing

### Overview

Contract tests verify that all implementations of an interface behave consistently and correctly.

**Goal**: Ensure decorators and implementations honor the same contract.

### Example Contract Test

```csharp
[Fact]
public async Task AllDecorators_HonorIVacationServiceContract()
{
    var implementations = new List<IVacationService>
    {
        _realService,
        _auditingDecorator,
        _validationDecorator,
        _retryDecorator
    };

    foreach (var service in implementations)
    {
        // Contract: Valid request should succeed
        var result = await service.AllocateDayAsync(validRequest);
        Assert.True(result.IsRight);

        // Contract: Invalid request should return Left(Error)
        var invalidResult = await service.AllocateDayAsync(invalidRequest);
        Assert.True(invalidResult.IsLeft);
    }
}
```

### Benefits

- Catches decorator bugs that violate interface contracts
- Ensures consistent behavior across all implementations
- Documents expected interface behavior

---

## Performance Benchmarking with BenchmarkDotNet

### Overview

BenchmarkDotNet provides precise, statistically valid performance measurements of your code.

**Goal**: Measure performance, detect regressions, optimize hot paths.

### Running Benchmarks

```bash
cd Benchmarks
dotnet run -c Release
```

**IMPORTANT**: Always run benchmarks in Release mode (`-c Release`). Debug mode has different performance characteristics.

### Example Benchmark

```csharp
[MemoryDiagnoser]
[MarkdownExporter]
public class AllocationLogicBenchmarks
{
    private DateOnly _testDate;

    [GlobalSetup]
    public void Setup()
    {
        _testDate = new DateOnly(2026, 1, 15);
    }

    [Benchmark]
    public IReadOnlyList<DateOnly> CalculateWeekDays()
    {
        return AllocationLogic.CalculateWeekDays(_testDate);
    }

    [Benchmark]
    public bool IsDayFull()
    {
        return AllocationLogic.IsDayFull(2);
    }
}
```

### Benchmark Results

```
| Method            | Mean     | Error    | StdDev   | Allocated |
|------------------ |---------:|---------:|---------:|----------:|
| CalculateWeekDays | 45.23 ns | 0.123 ns | 0.098 ns |     176 B |
| IsDayFull         |  1.04 ns | 0.008 ns | 0.007 ns |       0 B |
```

### Interpreting Results

- **Mean**: Average execution time (lower is better)
- **Error/StdDev**: Statistical confidence (lower is better)
- **Allocated**: Memory allocations (lower is better)

### Use Cases

1. **Optimization validation**: Confirm optimizations actually improve performance
2. **Regression detection**: Detect performance degradations in CI
3. **Comparison**: Compare different implementation approaches
4. **Capacity planning**: Understand throughput limits

### Benchmark Categories

**Pure Function Benchmarks**:

- `AllocationLogicBenchmarks.cs` - Domain logic performance
- `RequestValidationBenchmarks.cs` - Validation performance

**Integration Benchmarks**:

- `IntegrationBenchmarks.cs` - Database operations, cache performance
- `DecoratorOverheadBenchmarks.cs` - Decorator pattern overhead

### Best Practices

1. **Run in Release mode**: Debug builds are 10-100X slower
2. **Warm-up iterations**: BenchmarkDotNet handles this automatically
3. **Stable environment**: Close other applications, disable power-saving
4. **Multiple runs**: BenchmarkDotNet runs each benchmark many times for statistical validity
5. **Memory diagnostics**: Use `[MemoryDiagnoser]` to track allocations

### CI Integration

```bash
# Run benchmarks and export results
dotnet run -c Release --exporters json html markdown

# Check for regressions (compare against baseline)
dotnet run -c Release --filter "*" --baseline my-baseline
```

### References

- [BenchmarkDotNet Documentation](https://benchmarkdotnet.org/)
- [Performance Testing Best Practices](https://benchmarkdotnet.org/articles/guides/good-practices.html)

---

## Load Testing

Load tests simulate high concurrency scenarios using Artillery.

### Prerequisites

```bash
# Install Artillery globally
npm install -g artillery

# Verify installation
artillery --version
```

### Run Load Tests

**Node.js Pilot:**

```bash
# Start Node.js API
docker-compose up -d vacation-nodejs

# Wait for service to be ready
sleep 5

# Run load test
artillery run tests/load/node-load-test.yml

# Generate HTML report
artillery run --output report.json tests/load/node-load-test.yml
artillery report report.json
```

**.NET Pilot:**

```bash
# Start .NET API
docker-compose up -d vacation-dotnet

# Wait for service to be ready
sleep 5

# Run load test
artillery run tests/load/dotnet-load-test.yml

# Generate HTML report
artillery run --output report.json tests/load/dotnet-load-test.yml
artillery report report.json
```

### Sample Artillery Configuration

```yaml
config:
  target: 'http://localhost:3000'
  phases:
    - duration: 60
      arrivalRate: 10
      name: "Warm up"
    - duration: 120
      arrivalRate: 50
      name: "Sustained load"
    - duration: 60
      arrivalRate: 100
      name: "Peak load"

scenarios:
  - name: "Allocate vacation day"
    flow:
      - post:
          url: "/requests/day"
          json:
            periodIdHex: "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"
            deptIdHex: "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb"
            employeeIdHex: "{{ $randomString() }}"
            day: "2025-12-25"
```

---

## Manual Testing

### API Endpoints Testing

Use curl or Postman to test API endpoints manually.

#### Allocate Single Day

```bash
curl -X POST http://localhost:3000/requests/day \
  -H "Content-Type: application/json" \
  -H "Idempotency-Key: test-key-123" \
  -d '{
    "periodIdHex": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
    "deptIdHex": "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
    "employeeIdHex": "cccccccccccccccccccccccccccccccc",
    "day": "2025-12-25"
  }'
```

**Expected Response:**

```json
{
  "status": "SUCCESS",
  "day": "2025-12-25",
  "slotId": 12345
}
```

#### Allocate Full Week

```bash
curl -X POST http://localhost:3000/requests/week \
  -H "Content-Type: application/json" \
  -d '{
    "periodIdHex": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
    "deptIdHex": "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
    "employeeIdHex": "cccccccccccccccccccccccccccccccc",
    "startDay": "2025-12-23"
  }'
```

**Expected Response:**

```json
{
  "status": "SUCCESS",
  "startDay": "2025-12-23",
  "slots": [
    {"day": "2025-12-23", "slotId": 100},
    {"day": "2025-12-24", "slotId": 101},
    {"day": "2025-12-25", "slotId": 102},
    {"day": "2025-12-26", "slotId": 103},
    {"day": "2025-12-27", "slotId": 104},
    {"day": "2025-12-28", "slotId": 105},
    {"day": "2025-12-29", "slotId": 106}
  ]
}
```

#### Health Check

```bash
# Node.js
curl http://localhost:3000/health

# .NET
curl http://localhost:5000/health
```

---

## Test Results Storage and Reporting

This section describes where test results are stored for different types of tests for later consultation and documentation.

### Test Types and Result Locations

#### 1. Unit and Integration Tests (xUnit)

**Command**: `dotnet test`

##### Default location

- Results are not persisted by default
- Results are only shown in console

##### Generating result files

```bash
# Generate TRX report (Visual Studio format)
dotnet test --logger "trx;LogFileName=test-results.trx"
# Result: tests/TestResults/test-results.trx

# Generate HTML report
dotnet test --logger "html;LogFileName=test-results.html"
# Result: tests/TestResults/test-results.html

# Generate JSON report
dotnet test --logger "json;LogFileName=test-results.json"
# Result: tests/TestResults/test-results.json

# Generate multiple formats at once
dotnet test --logger "trx" --logger "html" --logger "json"
```

##### Generated files

```
tests/
└── TestResults/
    ├── test-results.trx      # Visual Studio Test Results
    ├── test-results.html     # Readable HTML report
    └── test-results.json     # Structured JSON data
```

#### 2. Code Coverage Tests

**Command**: `dotnet test --collect:"XPlat Code Coverage"`

##### Location

```
tests/
└── TestResults/
    └── {guid}/
        └── coverage.cobertura.xml
```

##### Generate HTML coverage report

```bash
# Install ReportGenerator (only once)
dotnet tool install -g dotnet-reportgenerator-globaltool

# Generate HTML report
dotnet test --collect:"XPlat Code Coverage"
reportgenerator -reports:"tests/TestResults/*/coverage.cobertura.xml" \
                -targetdir:"tests/coverage-report" \
                -reporttypes:Html

# View report: tests/coverage-report/index.html
```

#### 3. Performance Benchmarks (BenchmarkDotNet)

**Command**: `dotnet run -c Release --project Benchmarks`

##### Location

```
Benchmarks/
└── BenchmarkDotNet.Artifacts/
    ├── results/
    │   ├── *.html                    # Individual HTML reports per benchmark
    │   ├── *.csv                     # Tabular CSV data
    │   ├── *.md                      # Markdown for documentation
    │   └── *-report.json             # Structured JSON data
    └── logs/
        └── *.log                     # Execution logs
```

##### Important files

- **HTML reports**: Interactive visualization of results
- **CSV files**: For analysis in Excel/spreadsheets
- **JSON files**: For programmatic processing
- **MD files**: For direct inclusion in documentation

##### Example command with specific output

```bash
cd Benchmarks
dotnet run -c Release --exporters json html markdown csv
```

#### 4. Mutation Testing (Stryker.NET)

**Command**: `dotnet stryker`

##### Location

```
tests/
└── StrykerOutput/
    └── {timestamp}/
        ├── reports/
        │   ├── mutation-report.html  # Main interactive report
        │   ├── mutation-report.json  # Structured data
        │   └── mutation-report.xml   # XML format
        └── logs/
            └── stryker.log          # Execution log
```

##### Key files

- **mutation-report.html**: Detailed visual report with surviving mutants
- **mutation-report.json**: Data for CI/CD integration
- **Scores**: High (>90%), Low (>70%), Break (<60%)

##### Command to execute

```bash
cd tests
dotnet stryker
```

#### 5. Snapshot Testing (Verify)

**Location**:

```
tests/
└── Snapshots/
    ├── *.verified.txt       # Approved snapshots (baseline)
    └── *.received.txt       # New snapshots (temporary)
```

##### Workflow

1. **First execution**: Generates `.received.txt` files
2. **Manual review**: Verify that content is correct
3. **Approval**: Copy `.received.txt` → `.verified.txt`
4. **Subsequent executions**: Compare against `.verified.txt`

##### Files to version in git

- ✅ `*.verified.txt` - **YES** commit (these are the baseline)
- ❌ `*.received.txt` - **NO** commit (these are temporary)

#### 6. Integration Benchmarks

Integration benchmarks are executed with BenchmarkDotNet and follow the same structure as normal benchmarks (see section 3).

### Complete Results Structure

```
piloto-Net/
├── Benchmarks/
│   └── BenchmarkDotNet.Artifacts/
│       ├── results/
│       │   ├── PureFunctionBenchmarks-report.html
│       │   ├── IntegrationBenchmarks-report.html
│       │   ├── *.csv
│       │   ├── *.json
│       │   └── *.md
│       └── logs/
│           └── *.log
│
└── tests/
    ├── TestResults/
    │   ├── test-results.trx          # xUnit results (TRX)
    │   ├── test-results.html         # xUnit results (HTML)
    │   ├── test-results.json         # xUnit results (JSON)
    │   └── {guid}/
    │       └── coverage.cobertura.xml # Coverage
    │
    ├── coverage-report/
    │   └── index.html                # HTML coverage report
    │
    ├── StrykerOutput/
    │   └── {timestamp}/
    │       ├── reports/
    │       │   ├── mutation-report.html
    │       │   ├── mutation-report.json
    │       │   └── mutation-report.xml
    │       └── logs/
    │           └── stryker.log
    │
    └── Snapshots/
        ├── *.verified.txt            # Approved snapshots
        └── *.received.txt            # New snapshots (temporary)
```

### Recommended Workflow for Documentation

#### 1. Execute all tests

```bash
# Unit/integration tests with reports
cd tests
dotnet test --logger "trx" --logger "html" --logger "json"

# Code coverage
dotnet test --collect:"XPlat Code Coverage"
reportgenerator -reports:"TestResults/*/coverage.cobertura.xml" \
                -targetdir:"coverage-report" \
                -reporttypes:Html

# Benchmarks
cd ../Benchmarks
dotnet run -c Release --exporters json html markdown csv

# Mutation testing
cd ../tests
dotnet stryker
```

#### 2. Collect results for documentation

```bash
# Copy key results to documentation folder
mkdir -p ../docs/test-results/{date}

cp TestResults/test-results.html ../docs/test-results/{date}/
cp coverage-report/index.html ../docs/test-results/{date}/coverage.html
cp ../Benchmarks/BenchmarkDotNet.Artifacts/results/*.html ../docs/test-results/{date}/
cp StrykerOutput/latest/reports/mutation-report.html ../docs/test-results/{date}/
```

#### 3. Add to README/documentation

Include links to HTML reports in project documentation.

### Files to Ignore in Git

Add to `.gitignore`:

```gitignore
# Test results
tests/TestResults/
tests/coverage-report/
tests/StrykerOutput/

# Benchmark results
Benchmarks/BenchmarkDotNet.Artifacts/

# Temporary snapshot tests
tests/Snapshots/*.received.txt

# But INCLUDE approved snapshots:
!tests/Snapshots/*.verified.txt
```

### Summary by Test Type

| Test Type | Command | Results Location | Main Format | Version Control |
|-----------|---------|------------------|-------------|-----------------|
| **Unit/Integration** | `dotnet test --logger trx` | `tests/TestResults/*.trx` | TRX, HTML, JSON | ❌ No |
| **Coverage** | `dotnet test --collect:"XPlat Code Coverage"` | `tests/TestResults/*/coverage.cobertura.xml` | Coverage XML | ❌ No |
| **Coverage HTML** | `reportgenerator` | `tests/coverage-report/index.html` | HTML | ❌ No |
| **Benchmarks** | `dotnet run -c Release` | `Benchmarks/BenchmarkDotNet.Artifacts/results/` | HTML, CSV, JSON, MD | ❌ No |
| **Mutation** | `dotnet stryker` | `tests/StrykerOutput/{timestamp}/reports/` | HTML, JSON, XML | ❌ No |
| **Snapshots** | `dotnet test` (automatic) | `tests/Snapshots/*.verified.txt` | TXT | ✅ **YES** |

### Quick Commands

#### Generate all reports

```bash
#!/bin/bash
# Script: generate-all-reports.sh

cd tests

# 1. Tests with reports
dotnet test --logger "trx" --logger "html" --collect:"XPlat Code Coverage"

# 2. HTML coverage
reportgenerator -reports:"TestResults/*/coverage.cobertura.xml" \
                -targetdir:"coverage-report" \
                -reporttypes:Html

# 3. Benchmarks
cd ../Benchmarks
dotnet run -c Release --exporters json html markdown

# 4. Mutation testing
cd ../tests
dotnet stryker

echo "✅ All reports generated!"
echo "📊 Tests: tests/TestResults/test-results.html"
echo "📈 Coverage: tests/coverage-report/index.html"
echo "⚡ Benchmarks: Benchmarks/BenchmarkDotNet.Artifacts/results/"
echo "🧬 Mutation: tests/StrykerOutput/latest/reports/mutation-report.html"
```

---

## Mutation Testing with Stryker.NET

### Overview

Mutation testing verifies the quality of your tests by introducing small changes (mutations) to your code and checking if your tests catch these bugs.

**Goal**: Ensure that tests actually detect bugs, not just pass with correct code.

### What is Mutation Testing?

Mutation testing creates **mutants** (modified versions of your code) and runs your tests against them:

- **Killed mutant** ✅: Tests detected the bug (good!)
- **Survived mutant** ❌: Tests didn't detect the bug (test gap!)
- **No coverage** ⚠️: No tests run for this code
- **Timeout** ⏱️: Mutant caused infinite loop
- **Compile error** 🔧: Mutant couldn't compile (skip)

### Mutation Score

```
Mutation Score = (Killed Mutants / Total Valid Mutants) × 100%
```

**Thresholds**:

- **90%+**: Excellent test quality
- **70-89%**: Good test quality
- **60-69%**: Acceptable (warning threshold)
- **<60%**: Poor test quality (build breaks)

### Configuration

See `../../piloto-Net/tests/stryker-config.json` for configuration.

**Key settings**:

- **Mutate only pure functions**: `Domain/Logic/**` and `Domain/Validation/**`
- **Exclude infrastructure**: No mutation of repositories, decorators, endpoints
- **Thresholds**: High 90%, Low 70%, Break 60%
- **Reporters**: HTML, JSON, Progress, ClearText

### Running Mutation Tests

#### Full mutation testing run

```bash
cd tests
dotnet stryker
```

This will:

1. Build the project
2. Discover all tests
3. Create mutants in pure function code
4. Run tests against each mutant
5. Generate HTML report

**Time**: ~5-15 minutes (depends on number of mutations and tests)

#### Quick run (baseline)

```bash
dotnet stryker --baseline
```

Uses cached results from previous run to only test changed code.

#### Specific file

```bash
dotnet stryker --mutate "**/AllocationLogic.cs"
```

#### With coverage analysis

```bash
dotnet stryker --with-coverage
```

Shows which tests cover which mutants.

### Understanding the Report

After running, open: `tests/StrykerOutput/[timestamp]/reports/mutation-report.html`

#### Mutation Types

**Arithmetic operators**:

```csharp
// Original
int sum = a + b;

// Mutant
int sum = a - b;  // Did tests catch this?
```

**Comparison operators**:

```csharp
// Original
if (count > 0)

// Mutant
if (count >= 0)  // Did tests catch this?
```

**Boolean literals**:

```csharp
// Original
return true;

// Mutant
return false;  // Did tests catch this?
```

**Conditional boundaries**:

```csharp
// Original
for (int i = 0; i < 7; i++)

// Mutant
for (int i = 0; i <= 7; i++)  // Did tests catch this?
```

**Return value mutations**:

```csharp
// Original
return result;

// Mutant
return null;  // Did tests catch this?
```

### Example: Good vs Bad Test Coverage

#### Bad Test (Survives Mutations)

```csharp
[Fact]
public void CalculateWeekDays_ReturnsSeq()
{
    var result = AllocationLogic.CalculateWeekDays(new DateOnly(2026, 1, 15));
    Assert.NotNull(result);  // Too weak!
}
```

**Survived mutants**:

- Changed 7 to 6 → Test still passes
- Changed AddDays(1) to AddDays(2) → Test still passes

#### Good Test (Kills Mutations)

```csharp
[Fact]
public void CalculateWeekDays_Returns7ConsecutiveDays()
{
    var startDay = new DateOnly(2026, 1, 15);
    var result = AllocationLogic.CalculateWeekDays(startDay);

    Assert.Equal(7, result.Count);  // Kills count mutations
    Assert.Equal(startDay, result[0]);  // Kills offset mutations
    Assert.Equal(startDay.AddDays(6), result[6]);  // Kills increment mutations

    // Verify consecutiveness
    for (int i = 0; i < result.Count - 1; i++)
    {
        Assert.Equal(result[i].AddDays(1), result[i + 1]);  // Kills logic mutations
    }
}
```

**Killed mutants**:

- ✅ Changed 7 to 6 → Assert.Equal(7, ...) fails
- ✅ Changed AddDays(1) to AddDays(2) → Consecutiveness check fails
- ✅ Changed i to 0 → Assert.Equal(startDay, result[0]) fails

### Improving Test Quality Based on Stryker Results

#### 1. Review Survived Mutants

Open HTML report → Click on file → See survived mutants highlighted in red.

#### 2. Add Assertions

For each survived mutant, ask:

- "Would my current tests catch this bug?"
- If NO → Add assertion

#### 3. Property-Based Tests Help

FsCheck property tests often kill more mutants because they test invariants:

```csharp
[Property]
public Property CalculateWeekDays_Always7Days()
{
    return Prop.ForAll(ValidDateOnly(), startDay =>
    {
        var result = AllocationLogic.CalculateWeekDays(startDay);
        return result.Count == 7;  // Kills all count-related mutants
    });
}
```

### CI/CD Integration

#### GitHub Actions Example

```yaml
- name: Run Mutation Tests
  run: |
    cd piloto-Net/tests
    dotnet stryker --reporter json --reporter html --reporter dashboard

- name: Upload Mutation Report
  uses: actions/upload-artifact@v3
  with:
    name: mutation-report
    path: piloto-Net/tests/StrykerOutput/**/reports/
```

#### Fail Build on Low Score

```yaml
- name: Check Mutation Score
  run: |
    cd piloto-Net/tests
    dotnet stryker --break-at 60
```

Build fails if mutation score < 60%.

### Expected Results for Pure Functions

Given our 100% unit test coverage and 36 property-based tests, we expect:

**AllocationLogic.cs**:

- Mutation score: **90%+** (excellent)
- Most mutants killed by unit + property tests
- Possible survivors: Edge cases in boundary conditions

**RequestValidation.cs**:

- Mutation score: **85%+** (very good)
- Most mutants killed by validation tests
- Possible survivors: Complex regex mutations

### Troubleshooting

#### "No mutants were created"

Check `mutate` patterns in `stryker-config.json`. Ensure paths match your project structure.

#### Timeouts

Increase `timeout-ms` in config or use `--timeout 20000` flag.

#### Out of memory

Reduce `max-concurrent-test-runners` or `concurrency` in config.

#### Slow performance

Use `--baseline` after first run to only test changed code.

### References

- [Stryker.NET Documentation](https://stryker-mutator.io/docs/stryker-net/introduction/)
- [Mutation Testing Best Practices](https://stryker-mutator.io/docs/General/best-practices/)
- [Understanding Mutation Testing](https://en.wikipedia.org/wiki/Mutation_testing)

### Summary

Mutation testing is the **final verification** that your tests are effective:

1. ✅ **Unit tests**: Verify correctness
2. ✅ **Property tests**: Verify invariants
3. ✅ **Contract tests**: Verify interface compliance
4. ✅ **Mutation tests**: Verify test effectiveness

**Goal**: 90%+ mutation score on pure functions (AllocationLogic + RequestValidation).

---

## Snapshot Testing with Verify

### Overview

Snapshot testing verifies that your API responses don't unexpectedly change structure, format, or content. It's like taking a "photograph" of your responses and comparing future responses against the approved photograph.

**Goal**: Detect unintended breaking changes in API contracts.

### What is Snapshot Testing?

Snapshot tests:

1. **First run**: Generate a `.verified.txt` file with the current response
2. **Subsequent runs**: Compare current response against the verified file
3. **If different**: Test fails and shows a diff
4. **Review diff**: Decide if change is intentional or a bug
5. **If intentional**: Approve the new snapshot

### How It Works

#### First Test Run

```bash
cd tests
dotnet test --filter "ResponseSnapshotTests"
```

**Result**: Tests fail because no verified files exist yet.

**Generated files**:

```
tests/Snapshots/
├── ResponseSnapshotTests.DayAllocation_SuccessResponse_MatchesSnapshot.received.txt
├── ResponseSnapshotTests.DayAllocation_ValidationError_MatchesSnapshot.received.txt
└── ...
```

#### Review and Approve Snapshots

1. **Review each `.received.txt` file** - Ensure response structure is correct
2. **Approve snapshots** - Rename `.received.txt` to `.verified.txt` or use DiffEngine tool
3. **Commit `.verified.txt` files** to version control

#### Manual Approval

```bash
# Windows PowerShell
Get-ChildItem -Recurse -Filter "*.received.txt" | ForEach-Object {
    $verified = $_.FullName -replace "\.received\.txt$", ".verified.txt"
    Move-Item $_.FullName $verified -Force
}

# Linux/Mac
find tests/Snapshots -name "*.received.txt" -exec bash -c 'mv "$0" "${0/.received.txt/.verified.txt}"' {} \;
```

#### Automatic Approval with DiffEngine

DiffEngine automatically opens a diff tool when snapshots don't match:

- **Windows**: Uses KDiff3, WinMerge, or other installed diff tools
- **Mac**: Uses Kaleidoscope, Beyond Compare, or other diff tools
- **Linux**: Uses Meld, KDiff3, or other diff tools

You can accept changes directly in the diff tool.

### Example Snapshot File

**File**: `ResponseSnapshotTests.DayAllocation_SuccessResponse_MatchesSnapshot.verified.txt`

```txt
{
  Case: Right,
  IsRight: true,
  IsLeft: false,
  _right: {
    Success: true,
    Status: SUCCESS,
    SlotId: 12345
  }
}
```

### When Test Fails

If someone changes the response structure:

```csharp
// Before
public record AllocationResult(bool Success, string Status, int SlotId);

// After (BREAKING CHANGE!)
public record AllocationResult(bool Success, string StatusCode, long SlotId);
```

**Test output**:

```
Test Failed: DayAllocation_SuccessResponse_MatchesSnapshot
Expected: Status: SUCCESS
Actual:   StatusCode: SUCCESS
```

DiffEngine will show visual diff highlighting the changes.

### Verify Configuration

#### Global Setup (Optional)

Create `tests/ModuleInitializer.cs`:

```csharp
using System.Runtime.CompilerServices;

public static class ModuleInitializer
{
    [ModuleInitializer]
    public static void Initialize()
    {
        // Customize snapshot output
        VerifierSettings.DontScrubDateTimes();  // Keep actual dates in snapshots
        VerifierSettings.DontScrubGuids();       // Keep actual GUIDs in snapshots

        // Add custom scrubbers
        VerifierSettings.AddScrubber(s => s.Replace(
            "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
            "{PERIOD_ID}"));
    }
}
```

#### Per-Test Customization

```csharp
[Fact]
public async Task CustomSnapshot()
{
    var result = await _service.AllocateDayAsync(request);

    await Verifier.Verify(result)
        .ScrubMember("CreatedAt")  // Remove timestamp from snapshot
        .ScrubMember("UpdatedAt")
        .UseDirectory("CustomSnapshots");  // Custom snapshot directory
}
```

### Best Practices

#### 1. Scrub Non-Deterministic Values

```csharp
await Verifier.Verify(result)
    .ScrubMember("CreatedAt")      // Timestamps change every run
    .ScrubMember("RequestId")      // Random IDs change every run
    .ScrubMember("TraceId");       // Trace IDs change every run
```

#### 2. Name Tests Descriptively

```csharp
// Good ✅
DayAllocation_SuccessResponse_MatchesSnapshot
DayAllocation_ValidationError_MatchesSnapshot
DayAllocation_NoSlotsAvailable_MatchesSnapshot

// Bad ❌
Test1
TestDayAllocation
```

Descriptive names make it clear what scenario each snapshot represents.

#### 3. One Scenario Per Test

```csharp
// Good ✅
[Fact]
public async Task DayAllocation_SuccessResponse_MatchesSnapshot() { ... }

[Fact]
public async Task DayAllocation_ValidationError_MatchesSnapshot() { ... }

// Bad ❌
[Fact]
public async Task AllDayAllocationScenarios_MatchesSnapshot()
{
    await Verifier.Verify(new[] { scenario1, scenario2, scenario3 });
}
```

One scenario per test makes it easier to identify which scenario broke.

#### 4. Review Diffs Carefully

When a snapshot test fails:

1. **Read the diff** - What changed?
2. **Is it intentional?**
   - YES → Approve the new snapshot
   - NO → Fix the bug causing the change
3. **Update API docs** if structure changed

#### 5. Commit Verified Files

Always commit `.verified.txt` files to version control:

```gitignore
# .gitignore
*.received.*    # Don't commit received files
!*.verified.*   # DO commit verified files
```

### CI/CD Integration

#### GitHub Actions

```yaml
- name: Run Snapshot Tests
  run: dotnet test --filter "ResponseSnapshotTests"

- name: Check for Unapproved Snapshots
  run: |
    if git ls-files --others --exclude-standard | grep -q "\.received\.txt$"; then
      echo "ERROR: Unapproved snapshots found"
      git ls-files --others --exclude-standard | grep "\.received\.txt$"
      exit 1
    fi
```

#### Preventing Accidental Approvals

In CI, snapshot tests should **always fail** if snapshots don't match. Never auto-approve in CI.

### When to Use Snapshot Testing

#### Good Use Cases ✅

- **API response structures** - Ensure backward compatibility
- **JSON/XML serialization** - Detect format changes
- **Error messages** - Ensure error formats don't change
- **Complex objects** - When manual assertions are tedious

#### Bad Use Cases ❌

- **Frequently changing data** - E.g., dynamic timestamps without scrubbing
- **Non-deterministic output** - E.g., random IDs without scrubbing
- **Large binary files** - Snapshots work best with text

### Example: Catching Breaking Changes

#### Scenario

A developer changes `AllocationResult`:

```csharp
// Before
public record AllocationResult(
    bool Success,
    string Status,
    int SlotId);

// After (BREAKING CHANGE!)
public record AllocationResult(
    bool IsSuccessful,  // Changed property name
    string Status,
    int SlotId);
```

#### Test Fails

```
Test Failed: DayAllocation_SuccessResponse_MatchesSnapshot

Diff:
- Success: true
+ IsSuccessful: true
```

#### Review

- ❌ **Breaking change**: External clients depend on `Success` property
- **Action**: Revert the change or provide migration guide for clients

### Comparison with Other Testing

| Type | Purpose | Example |
|------|---------|---------|
| **Unit Test** | Verify behavior | `Assert.Equal(true, result.Success)` |
| **Snapshot Test** | Detect unintended changes | `await Verifier.Verify(result)` |
| **Integration Test** | Verify end-to-end flow | Test with real database |
| **Contract Test** | Verify interface contracts | Ensure all implementations work |

### Troubleshooting

#### "No verified file exists"

**Solution**: Run tests once to generate `.received.txt`, review, and approve.

#### DiffEngine doesn't open automatically

**Solution**: Install a diff tool:

- Windows: WinMerge, KDiff3
- Mac: Kaleidoscope, Beyond Compare
- Linux: Meld, KDiff3

#### Snapshots fail in CI but pass locally

**Cause**: Line ending differences (CRLF vs LF)

**Solution**: Configure git:

```bash
git config core.autocrlf true
```

#### Too many snapshot changes

**Cause**: Non-deterministic values (timestamps, IDs)

**Solution**: Use scrubbers:

```csharp
await Verifier.Verify(result)
    .ScrubMember("CreatedAt")
    .ScrubMember("RequestId");
```

### References

- [Verify Documentation](https://github.com/VerifyTests/Verify)
- [Snapshot Testing Best Practices](https://github.com/VerifyTests/Verify/blob/main/docs/naming.md)
- [DiffEngine](https://github.com/VerifyTests/DiffEngine)

### Summary

Snapshot testing is a **safety net** for API contracts:

1. ✅ Detects unintended breaking changes
2. ✅ Ensures backward compatibility
3. ✅ Documents expected response structures
4. ✅ Reduces manual assertion writing

**Goal**: Catch breaking changes before they reach production.

---

For more information, see:

- [Deployment Guide](./DEPLOYMENT.md)
- [Architecture Overview](../architecture/OVERVIEW.md)
