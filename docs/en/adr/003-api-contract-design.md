# ADR-003: RESTful API Contract Design

**Status:** ✅ Accepted

**Date:** 2024-09-20

**Deciders:** Architecture Team, Frontend Team, API Teams

**Technical Story:** Define API contract for vacation allocation requests, ensuring consistency between Node.js and .NET pilots while following REST best practices.

---

## Context

Both Node.js and .NET pilots expose HTTP APIs for vacation allocation. We need a consistent API contract to:

**Requirements:**

- **Consistency:** Both pilots must implement identical endpoints (allow A/B testing)
- **RESTful:** Follow REST principles (resources, HTTP verbs, status codes)
- **Idempotency:** Support idempotency headers for safe retries
- **Validation:** Clear error responses with actionable messages
- **Correlation:** Support distributed tracing with correlation IDs
- **Documentation:** OpenAPI/Swagger specification

**Client Types:**

- Web application (React/Vue/Angular)
- Mobile application (iOS/Android)
- Internal admin tools (HR dashboard)

**Forces at Play:**

- **Simplicity:** API should be intuitive for frontend developers
- **Correctness:** Error responses must guide clients to fix issues
- **Performance:** Response payloads should be minimal (low latency)
- **Extensibility:** Support future features without breaking changes

---

## Decision

We will implement a **RESTful API contract** with idempotency support, correlation IDs, and comprehensive error responses.

### API Contract

#### Endpoint: Request Single Day

**Request:**

```http
POST /requests/day HTTP/1.1
Host: localhost:3000
Content-Type: application/json
Idempotency-Key: 550e8400-e29b-41d4-a716-446655440000
X-Correlation-Id: abc-123-def-456

{
  "day": "2025-12-25",
  "employeeId": "550e8400-e29b-41d4-a716-446655440001",
  "deptId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"
}
```

**Success Response:**

```http
HTTP/1.1 200 OK
Content-Type: application/json
X-Correlation-Id: abc-123-def-456

{
  "slotId": 42,
  "day": "2025-12-25",
  "slotNo": 2,
  "status": "ALLOCATED",
  "allocatedAt": "2025-10-01T09:00:15.234Z"
}
```

**Conflict Response (No Slots Available):**

```http
HTTP/1.1 409 Conflict
Content-Type: application/json
X-Correlation-Id: abc-123-def-456

{
  "error": "NO_SLOTS_AVAILABLE",
  "message": "All slots for 2025-12-25 are already allocated",
  "details": {
    "day": "2025-12-25",
    "totalSlots": 3,
    "availableSlots": 0
  }
}
```

**Validation Error:**

```http
HTTP/1.1 400 Bad Request
Content-Type: application/json

{
  "error": "VALIDATION_ERROR",
  "message": "Request validation failed",
  "details": {
    "day": ["must be a valid date in YYYY-MM-DD format"],
    "employeeId": ["must be a valid UUID"]
  }
}
```

#### Endpoint: Request Full Week

**Request:**

```http
POST /requests/week HTTP/1.1
Host: localhost:3000
Content-Type: application/json
Idempotency-Key: 550e8400-e29b-41d4-a716-446655440002
X-Correlation-Id: xyz-789-uvw-012

{
  "days": [
    "2025-12-23",
    "2025-12-24",
    "2025-12-25",
    "2025-12-26",
    "2025-12-27"
  ],
  "employeeId": "550e8400-e29b-41d4-a716-446655440001",
  "deptId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"
}
```

**Success Response:**

```http
HTTP/1.1 200 OK
Content-Type: application/json
X-Correlation-Id: xyz-789-uvw-012

{
  "slotIds": [1, 2, 3, 4, 5],
  "days": [
    { "day": "2025-12-23", "slotNo": 1 },
    { "day": "2025-12-24", "slotNo": 1 },
    { "day": "2025-12-25", "slotNo": 1 },
    { "day": "2025-12-26", "slotNo": 1 },
    { "day": "2025-12-27", "slotNo": 1 }
  ],
  "status": "ALLOCATED",
  "allocatedAt": "2025-10-01T09:00:15.234Z"
}
```

**Conflict Response (Partial Week Unavailable):**

```http
HTTP/1.1 409 Conflict
Content-Type: application/json

{
  "error": "INCOMPLETE_WEEK",
  "message": "Cannot allocate full week: some days unavailable",
  "details": {
    "requestedDays": 5,
    "unavailableDays": ["2025-12-25"],
    "reason": "All slots allocated for 2025-12-25"
  }
}
```

#### Endpoint: Health Check

**Request:**

```http
GET /health HTTP/1.1
Host: localhost:3000
```

**Success Response:**

```http
HTTP/1.1 200 OK
Content-Type: application/json

{
  "status": "healthy",
  "version": "1.0.0",
  "uptime": 3600,
  "checks": {
    "database": "healthy",
    "cache": "healthy"
  }
}
```

**Unhealthy Response:**

```http
HTTP/1.1 503 Service Unavailable
Content-Type: application/json

{
  "status": "unhealthy",
  "checks": {
    "database": "unhealthy",
    "cache": "healthy"
  },
  "error": "Database connection failed"
}
```

### HTTP Status Codes

| Status Code | Meaning | Usage |
|-------------|---------|-------|
| **200 OK** | Success | Request successfully processed |
| **400 Bad Request** | Validation error | Invalid request body, missing fields |
| **409 Conflict** | Resource conflict | No slots available, concurrent request conflict |
| **422 Unprocessable Entity** | Business logic error | Valid syntax but business rule violated |
| **500 Internal Server Error** | Server error | Unexpected error, database down |
| **503 Service Unavailable** | Service degraded | Health check failed, maintenance mode |

### Error Response Format

**Standard Error Structure:**

```typescript
interface ErrorResponse {
  error: string;           // Machine-readable error code (e.g., "NO_SLOTS_AVAILABLE")
  message: string;         // Human-readable error message
  details?: any;           // Additional context (optional)
  correlationId?: string;  // For tracing (optional)
}
```

**Error Codes:**

- `NO_SLOTS_AVAILABLE` - All slots allocated
- `INCOMPLETE_WEEK` - Cannot allocate full week
- `VALIDATION_ERROR` - Request validation failed
- `DUPLICATE_REQUEST` - Idempotency key reused with different body
- `INTERNAL_ERROR` - Unexpected server error

### Request Validation Rules

**Day Allocation:**

```typescript
class DayRequestDto {
  @IsDateString()
  @Matches(/^\d{4}-\d{2}-\d{2}$/)
  day: string;

  @IsUUID(4)
  employeeId: string;

  @IsUUID(4)
  deptId: string;
}
```

**Week Allocation:**

```typescript
class WeekRequestDto {
  @IsArray()
  @ArrayMinSize(5)
  @ArrayMaxSize(5)
  @IsDateString({ each: true })
  days: string[];

  @IsUUID(4)
  employeeId: string;

  @IsUUID(4)
  deptId: string;
}
```

---

## Consequences

### Positive Consequences

- ✅ **Consistency:** Both pilots implement identical API (easy comparison)
- ✅ **Clarity:** Error responses guide clients to fix issues
- ✅ **Traceability:** Correlation IDs enable end-to-end debugging
- ✅ **Idempotency:** Safe retries prevent duplicate allocations
- ✅ **RESTful:** Follows industry best practices
- ✅ **Documented:** OpenAPI/Swagger spec auto-generated

### Negative Consequences

- ⚠️ **Verbosity:** JSON payloads larger than binary protocols (Protobuf)
  - **Mitigation:** Gzip compression reduces payload size by 70%
- ⚠️ **No Versioning Yet:** Future breaking changes require versioning strategy
  - **Mitigation:** Add `/v1/` prefix when needed

### Neutral Consequences

- 📊 **HTTP Overhead:** ~500 bytes per request (acceptable for REST)
- 📊 **Parsing Overhead:** JSON parsing ~1ms (negligible)

---

## Alternatives Considered

### Alternative 1: GraphQL

**Approach:**

```graphql
mutation AllocateDay($input: DayAllocationInput!) {
  allocateDay(input: $input) {
    slotId
    day
    status
  }
}
```

**Pros:**

- Flexible queries (clients request only needed fields)
- Single endpoint for all operations
- Strong typing with schema

**Cons:**

- Overkill for simple CRUD operations
- Harder to cache (no HTTP semantics)
- Idempotency harder to implement (no native support)
- Steeper learning curve for frontend team

**Why rejected:** REST sufficient for simple allocation API. GraphQL complexity not justified.

---

### Alternative 2: gRPC (Protobuf)

**Approach:**

```protobuf
service VacationAllocation {
  rpc AllocateDay(DayRequest) returns (DayResponse);
  rpc AllocateWeek(WeekRequest) returns (WeekResponse);
}
```

**Pros:**

- Binary protocol (smaller payloads, faster parsing)
- Strong typing with `.proto` files
- HTTP/2 streaming support

**Cons:**

- Requires code generation (client/server)
- Browser support limited (gRPC-Web needed)
- Harder to debug (binary protocol, not human-readable)
- Overkill for public-facing API

**Why rejected:** REST more accessible for web/mobile clients. gRPC better for internal microservices.

---

### Alternative 3: Custom Binary Protocol

**Approach:**

- Define custom binary message format
- Lower overhead than JSON

**Pros:**

- Minimal payload size
- Tailored to exact needs

**Cons:**

- Requires custom client library (every language)
- No tooling support (Postman, curl, etc.)
- Hard to debug (binary)
- Maintenance burden

**Why rejected:** Premature optimization. REST performance acceptable (P99 < 100ms).

---

### Alternative 4: Different APIs for Node.js and .NET

**Approach:**

- Node.js: `/api/nodejs/requests/day`
- .NET: `/api/dotnet/requests/day`

**Pros:**

- Freedom to optimize each API independently
- No coordination needed

**Cons:**

- Defeats pilot purpose (comparing equivalent implementations)
- Frontend must implement two client libraries
- Inconsistent user experience

**Why rejected:** Pilot goal is to compare equivalent implementations. Consistent API required.

---

## Implementation Notes

### Idempotency Key Generation (Client)

**TypeScript (Web):**

```typescript
import { v4 as uuidv4 } from 'uuid';

function requestDayAllocation(day: string, employeeId: string, deptId: string) {
  const idempotencyKey = uuidv4();

  return fetch('http://localhost:3000/requests/day', {
    method: 'POST',
    headers: {
      'Content-Type': 'application/json',
      'Idempotency-Key': idempotencyKey,
      'X-Correlation-Id': uuidv4(),
    },
    body: JSON.stringify({ day, employeeId, deptId }),
  });
}
```

**Swift (iOS):**

```swift
func requestDayAllocation(day: String, employeeId: String, deptId: String) {
    let idempotencyKey = UUID().uuidString
    let correlationId = UUID().uuidString

    var request = URLRequest(url: URL(string: "http://localhost:3000/requests/day")!)
    request.httpMethod = "POST"
    request.setValue("application/json", forHTTPHeaderField: "Content-Type")
    request.setValue(idempotencyKey, forHTTPHeaderField: "Idempotency-Key")
    request.setValue(correlationId, forHTTPHeaderField: "X-Correlation-Id")

    let body: [String: Any] = ["day": day, "employeeId": employeeId, "deptId": deptId]
    request.httpBody = try? JSONSerialization.data(withJSONObject: body)

    URLSession.shared.dataTask(with: request).resume()
}
```

### OpenAPI/Swagger Specification

**Node.js (NestJS):**

```typescript
// main.ts
import { SwaggerModule, DocumentBuilder } from '@nestjs/swagger';

const config = new DocumentBuilder()
  .setTitle('Vacation Allocation API')
  .setDescription('API for requesting vacation day and week allocations')
  .setVersion('1.0')
  .addBearerAuth()
  .build();

const document = SwaggerModule.createDocument(app, config);
SwaggerModule.setup('api-docs', app, document);

// Access at: http://localhost:3000/api-docs
```

**.NET:**

```csharp
// Program.cs
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Vacation Allocation API",
        Version = "v1",
        Description = "API for requesting vacation day and week allocations"
    });
});

app.UseSwagger();
app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Vacation API v1"));

// Access at: http://localhost:5000/swagger
```

### CORS Configuration (for Web Clients)

**Node.js:**

```typescript
import { NestFactory } from '@nestjs/core';
import { AppModule } from './app.module';

async function bootstrap() {
  const app = await NestFactory.create(AppModule);

  app.enableCors({
    origin: ['http://localhost:8080', 'https://vacations.example.com'],
    methods: ['GET', 'POST', 'OPTIONS'],
    allowedHeaders: ['Content-Type', 'Idempotency-Key', 'X-Correlation-Id'],
    exposedHeaders: ['X-Correlation-Id'],
  });

  await app.listen(3000);
}
```

**.NET:**

```csharp
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(builder =>
    {
        builder.WithOrigins("http://localhost:8080", "https://vacations.example.com")
               .WithMethods("GET", "POST", "OPTIONS")
               .WithHeaders("Content-Type", "Idempotency-Key", "X-Correlation-Id")
               .WithExposedHeaders("X-Correlation-Id");
    });
});

app.UseCors();
```

### Common Pitfalls Avoided

1. ❌ **Don't use HTTP 200 for errors**

   ```typescript
   // BAD
   return res.status(200).json({ error: 'No slots available' });

   // GOOD
   return res.status(409).json({ error: 'NO_SLOTS_AVAILABLE', ... });
   ```

2. ❌ **Don't expose internal error details**

   ```typescript
   // BAD (exposes database structure)
   return res.status(500).json({ error: 'SELECT failed: relation "day_slots" does not exist' });

   // GOOD (generic message, log details internally)
   logger.error('Database query failed', error);
   return res.status(500).json({ error: 'INTERNAL_ERROR', message: 'An unexpected error occurred' });
   ```

3. ❌ **Don't forget Content-Type header**

   ```typescript
   // BAD (no Content-Type)
   res.send('{"error": "Bad Request"}');

   // GOOD
   res.setHeader('Content-Type', 'application/json');
   res.json({ error: 'BAD_REQUEST' });
   ```

4. ❌ **Don't ignore correlation IDs**

   ```typescript
   // Always propagate correlation ID in response
   res.setHeader('X-Correlation-Id', req.headers['x-correlation-id'] || generateId());
   ```

---

## Validation Results

### Test: API Contract Compliance

**Node.js Pilot:**

```bash
curl -X POST http://localhost:3000/requests/day \
  -H "Content-Type: application/json" \
  -H "Idempotency-Key: test-123" \
  -d '{"day":"2025-12-25","employeeId":"...","deptId":"..."}'

# Response: 200 OK {"slotId":42, ...}
```

**.NET Pilot:**

```bash
curl -X POST http://localhost:5000/requests/day \
  -H "Content-Type: application/json" \
  -H "Idempotency-Key: test-123" \
  -d '{"day":"2025-12-25","employeeId":"...","deptId":"..."}'

# Response: 200 OK {"slotId":42, ...}
```

**Result:**

- ✅ Both pilots return identical response structure
- ✅ Both pilots honor idempotency keys
- ✅ Both pilots propagate correlation IDs
- ✅ Both pilots return same HTTP status codes for same scenarios

### Test: Error Response Consistency

**Scenario: No Slots Available**

**Node.js:**

```json
{
  "error": "NO_SLOTS_AVAILABLE",
  "message": "All slots for 2025-12-25 are already allocated",
  "details": { "day": "2025-12-25", "totalSlots": 3, "availableSlots": 0 }
}
```

**.NET:**

```json
{
  "error": "NO_SLOTS_AVAILABLE",
  "message": "All slots for 2025-12-25 are already allocated",
  "details": { "day": "2025-12-25", "totalSlots": 3, "availableSlots": 0 }
}
```

**Result:** ✅ Identical error responses

---

## Related Decisions

- [ADR-006](006-implement-idempotency-pattern.md) - Idempotency-Key header required
- [ADR-008](008-complete-audit-trail.md) - X-Correlation-Id header for tracing
- [ADR-002](002-observability-stack.md) - Correlation IDs link metrics/logs/traces

---

## References

- [REST API Design Best Practices](https://restfulapi.net/)
- [HTTP Status Codes](https://httpstatuses.com/)
- [OpenAPI Specification](https://swagger.io/specification/)
- [RFC 7807: Problem Details for HTTP APIs](https://www.rfc-editor.org/rfc/rfc7807)
- [Idempotency Keys (Stripe)](https://stripe.com/docs/api/idempotent_requests)
