# Testing Guide

This guide covers testing procedures for both Node.js and .NET vacation allocation pilots.

---

## Table of Contents

- [Prerequisites](#prerequisites)
- [Unit Tests](#unit-tests)
- [Integration Tests](#integration-tests)
- [Load Testing](#load-testing)
- [Manual Testing](#manual-testing)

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

For more information, see:
- [Deployment Guide](./DEPLOYMENT.md)
- [Architecture Overview](../architecture/OVERVIEW.md)
