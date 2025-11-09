# ADR-022: .http Files for Manual API Testing

**Status:** Accepted

**Date:** 2025-01-20

**Deciders:** Architecture team

**Technical Story:** Developer tooling for manual API testing and documentation

---

## Context

Developers need a way to:

- Manually test API endpoints during development
- Document API request/response examples
- Share API usage patterns with team members
- Quickly iterate on endpoint behavior without writing integration tests
- Version control API test cases alongside code

Requirements:

- Simple, text-based format (no binary collections)
- Works in multiple IDEs (Visual Studio, VS Code, Rider)
- Supports variables (base URL, auth tokens)
- Can include headers, request bodies, query parameters
- Fast to write and execute

Alternatives:

- Postman collections (JSON format, requires Postman app)
- curl scripts (not easily shareable or documented)
- Integration tests (too heavyweight for quick manual testing)
- Swagger UI (generated, not customizable for specific test cases)

---

## Decision

Use **.http files** for manual API testing and documentation in piloto-Net:

- **Format:** HTTP Request in Editor format (RFC-compliant HTTP syntax)
- **Location:** `piloto-Net/api-requests.http` (one file per pilot)
- **IDE Support:**
  - VS Code: REST Client extension
  - Visual Studio: Native HTTP Editor (built-in since VS 2022)
  - Rider: HTTP Client (built-in)
- **Variables:** Define in `http-client.env.json` or inline comments
- **Version Control:** Committed to git (part of documentation)

```http
### Variables
@baseUrl = https://localhost:5000
@deptId = aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa
@empId = bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb

###############################################################################
# Worker Endpoints
###############################################################################

### Allocate Day - Success Case
POST {{baseUrl}}/requests/day
Content-Type: application/json

{
  "deptIdHex": "{{deptId}}",
  "day": "2026-12-25",
  "empIdHex": "{{empId}}"
}

### Allocate Day - Invalid Date
POST {{baseUrl}}/requests/day
Content-Type: application/json

{
  "deptIdHex": "{{deptId}}",
  "day": "invalid-date",
  "empIdHex": "{{empId}}"
}

### Allocate Week - 5 Business Days
POST {{baseUrl}}/requests/week
Content-Type: application/json

{
  "deptIdHex": "{{deptId}}",
  "weekStartDay": "2026-08-03",
  "empIdHex": "{{empId}}"
}

###############################################################################
# Admin Endpoints
###############################################################################

### Get Stats
GET {{baseUrl}}/admin/stats

### Check Duplicates
GET {{baseUrl}}/admin/check-duplicates

### Get Day Allocations - Filter by Department and Day
GET {{baseUrl}}/admin/day-allocations?day=2026-12-25&deptIdHex={{deptId}}

### Audit Trail - All Events
GET {{baseUrl}}/admin/audit-trail

### Audit Trail - Filter by Correlation ID
GET {{baseUrl}}/admin/audit-trail?correlationId=abc123

### Audit Trail - Filter by Day
GET {{baseUrl}}/admin/audit-trail?day=2026-12-25

### Bootstrap Database (Create Slots for 2 Years)
POST {{baseUrl}}/admin/bootstrap
Content-Type: application/json

###############################################################################
# Observability Endpoints
###############################################################################

### Health Check
GET {{baseUrl}}/health

### Prometheus Metrics
GET {{baseUrl}}/metrics
```

---

## Consequences

### Positive Consequences

- **Version Controlled**: Lives in git alongside code, changes tracked over time
- **Simple Format**: Plain text HTTP syntax, human-readable
- **No External Tools**: Works in VS Code (REST Client), Visual Studio, Rider natively
- **Fast Iteration**: Execute requests with keyboard shortcut (Ctrl+Alt+R in VS Code)
- **Documentation**: Serves as living examples of API usage
- **Shareable**: Team members can clone repo and run requests immediately

### Negative Consequences

- **No Test Automation**: Not suitable for CI/CD (use xUnit integration tests instead)
- **No Assertions**: Cannot verify response body/status codes (manual inspection only)
- **Limited Scripting**: No pre-request scripts, test scripts like Postman
- **IDE Dependency**: Requires REST Client extension in VS Code (not built-in)
- **No Collections**: Less organization than Postman folders (use comments/sections instead)

### Neutral Consequences

- **Postman Alternative**: Team can still use Postman for complex workflows if needed
- **Integration Test Complement**: .http files for quick manual tests, xUnit for automated tests
- **OpenAPI Overlap**: Swagger UI also documents API, but .http files show specific test cases

---

## Alternatives Considered

### Alternative 1: Postman Collections

**Pros:**

- Rich UI (history, collections, environments)
- Pre-request scripts and tests (JavaScript)
- Can run in CI with newman CLI
- Team collaboration features (Postman Cloud)
- Auto-generate code snippets (curl, C#, etc.)

**Cons:**

- Binary JSON format (not human-readable)
- Requires Postman desktop app or web app
- Not easily version controlled (large JSON diffs)
- Vendor lock-in (Postman-specific format)
- Overkill for simple REST API testing

**Why rejected:** Postman is powerful but heavyweight. .http files are simpler, version-control friendly, and work in any IDE. For complex testing scenarios (auth flows, chained requests), we use xUnit integration tests instead.

### Alternative 2: curl Scripts (Bash/PowerShell)

**Pros:**

- Universal (works on any platform with curl)
- Scriptable (can chain requests, parse responses)
- No IDE dependency

**Cons:**

- Hard to read and maintain (escaping quotes, line continuations)
- Not self-documenting (no structured format)
- Difficult to share (requires copying/pasting commands)
- No IDE integration (no syntax highlighting, execution shortcuts)

**Example:**

```bash
curl -k -X POST https://localhost:5000/requests/day \
  -H "Content-Type: application/json" \
  -d '{"deptIdHex":"aaa...","day":"2026-12-25","empIdHex":"bbb..."}'
```

**Why rejected:** curl is great for one-off commands but poor for documentation and sharing. .http files are more readable and better integrated with IDEs.

### Alternative 3: Swagger UI (Auto-Generated)

**Pros:**

- Auto-generated from OpenAPI spec
- Interactive (execute requests in browser)
- No manual maintenance (stays in sync with code)
- Good for external API consumers

**Cons:**

- Generic (no custom test scenarios)
- Cannot commit specific test cases to git
- Requires running server to use
- Less flexible than custom .http files

**Why rejected:** Swagger UI complements .http files (for external docs) but doesn't replace them. .http files allow developers to create specific test scenarios and commit them to version control.

---

## Implementation Notes

### VS Code Setup (REST Client Extension)

1. Install extension: `humao.rest-client`
2. Open `api-requests.http`
3. Click "Send Request" above each `###` section or press `Ctrl+Alt+R`
4. Response appears in split pane

### Visual Studio 2022+ (Built-in HTTP Editor)

1. Open `.http` file in Visual Studio
2. Click green play button next to each request
3. Response appears in Output window

### Rider (Built-in HTTP Client)

1. Open `.http` file in Rider
2. Click play icon next to each request
3. Response appears in HTTP Response tab

### Environment Variables (http-client.env.json)

```json
{
  "dev": {
    "baseUrl": "https://localhost:5000",
    "deptId": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
    "empId": "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb"
  },
  "docker": {
    "baseUrl": "http://localhost:5000",
    "deptId": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
    "empId": "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb"
  }
}
```

**Usage in .http file:**

```http
@baseUrl = {{$dotenv baseUrl}}
```

### Organizing Requests

Use `###` to separate requests and `#` comments for documentation:

```http
###############################################################################
# Authentication (Future)
###############################################################################

# Login and obtain JWT token
### Login
POST {{baseUrl}}/auth/login
Content-Type: application/json

{
  "username": "admin",
  "password": "admin123"
}

###############################################################################
# Worker Requests (Authenticated)
###############################################################################

### Allocate Day with JWT
POST {{baseUrl}}/requests/day
Authorization: Bearer {{jwt_token}}
Content-Type: application/json

{
  "deptIdHex": "{{deptId}}",
  "day": "2026-12-25",
  "empIdHex": "{{empId}}"
}
```

---

## Related Decisions

- [ADR-024](024-minimal-apis-dotnet.md) - Minimal APIs endpoints documented in .http files
- [ADR-023](023-xunit-testing-framework-dotnet.md) - xUnit for automated tests, .http for manual tests
- [ADR-003](003-api-contract-design.md) - API contract design documented in OpenAPI and .http files

---

## References

- [VS Code REST Client Extension](https://marketplace.visualstudio.com/items?itemName=humao.rest-client)
- [Visual Studio HTTP Editor](https://learn.microsoft.com/en-us/aspnet/core/test/http-files)
- [Rider HTTP Client](https://www.jetbrains.com/help/rider/Http_client_in__product__code_editor.html)
- [HTTP Request Syntax (RFC 7230)](https://tools.ietf.org/html/rfc7230)
- [.http File Format Examples](https://github.com/jetbrains/http-request-in-editor-spec/blob/master/spec.md)
