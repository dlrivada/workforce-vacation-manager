# Architecture Pattern: 3-Tier Monolith

**Date:** October 6, 2025
**Status:** ✅ Complete

---

## Summary

All three pilots implement a **3-tier (3-layer) monolithic architecture**, also known as **layered architecture** or **N-tier architecture**. This is a classic, well-established pattern that separates concerns into three distinct layers.

---

## What This Architecture IS

### ✅ 3-Tier Monolithic Architecture

**Definition:** A layered architecture where each layer has a specific responsibility and communicates only with adjacent layers.

**Characteristics:**
- **Single deployment unit** - One application, one process
- **Horizontal layers** - Presentation → Business Logic → Data Access
- **Top-down dependencies** - Upper layers depend on lower layers, never the reverse
- **Database-centric** - Data model often drives the design

**Layers:**

```mermaid
graph TB
    Client[Client/HTTP Request]

    subgraph Presentation["PRESENTATION LAYER"]
        Routes[Routes/Endpoints]
        Controllers[Controllers]
        Validation[Validation]
    end

    subgraph Business["BUSINESS LOGIC LAYER"]
        Services[Services]
        Logic[Core Business Logic]
        Transactions[Transaction Management]
    end

      subgraph Data["DATA ACCESS LAYER"]
            Repositories[Repositories/Data Access]
        Entities[Entities/Models]
      ORM[ORM - TypeORM/Dapper]
    end

    Database[(Database<br/>MySQL/PostgreSQL/MongoDB)]

    Client --> Routes
    Routes --> Controllers
    Controllers --> Validation
    Validation --> Services
    Services --> Logic
    Logic --> Transactions
    Transactions --> Repositories
    Repositories --> Entities
    Entities --> ORM
    ORM --> Database

    style Presentation fill:#e1f5ff
    style Business fill:#fff4e1
    style Data fill:#e8f5e9
```

---

## What This Architecture IS NOT

### ❌ NOT Microservices
- **Microservices:** Multiple independent services, each with its own database
- **This project:** Single monolithic application with one database per pilot

### ❌ NOT Clean Architecture / Hexagonal (Ports & Adapters)
- **Clean/Hexagonal:** Domain at the center, dependencies point inward, infrastructure adapters at edges
- **This project:** Traditional layered approach, dependencies flow downward (top → bottom)

### ❌ NOT Domain-Driven Design (DDD)
- **DDD:** Ubiquitous language, aggregates, bounded contexts, rich domain models
- **This project:** Anemic domain models (entities are mostly data holders), logic in services

### ❌ NOT Vertical Slice Architecture
- **Vertical Slices:** Features organized by use case, cutting across all layers
- **This project:** Horizontal layers shared by all features

### ❌ NOT CQRS (Command Query Responsibility Segregation)
- **CQRS:** Separate models/paths for reads and writes
- **This project:** Same models and services for both reads and writes

---

## Architecture Comparison by Pilot

### Piloto-0 (Legacy - Node.js + MongoDB)

**Structure:**
```
piloto-0/
├── app.js                    # Presentation Layer (routes + controllers merged)
├── observability-metrics.js  # Cross-cutting: Metrics
└── views/                    # Presentation: Pug templates
```

**Characteristics:**
- **Flat structure** - All code in one file (`app.js`)
- **No clear separation** - Routes, controllers, and business logic mixed
- **Direct MongoDB access** - No data access abstraction
- **Anemic architecture** - Minimal structure, intentional for demonstration

**Layer Breakdown:**
1. **Presentation:** Express routes directly in `app.js`
2. **Business Logic:** Inline in route handlers (no service layer)
3. **Data Access:** Direct MongoDB collection access (`db.collection('slots')`)

**Anti-patterns demonstrated:**
- ❌ Mixing concerns in one file
- ❌ No dependency injection
- ❌ Hardcoded configuration
- ❌ No transaction management

---

### Piloto-NodeJs (Node.js + TypeScript + MySQL)

**Structure:**
```
piloto-NodeJs/api/src/
├── routes/                   # Presentation Layer: Route definitions
│   └── allocation.routes.ts
├── controllers/              # Presentation Layer: Request handling
│   └── allocation.controller.ts
├── middleware/               # Cross-cutting: Logging, metrics, correlation
│   ├── logging.middleware.ts
│   ├── metrics.middleware.ts
│   └── correlation.middleware.ts
├── validation/               # Presentation Layer: Input validation
│   └── request.schemas.ts
├── services/                 # Business Logic Layer
│   ├── allocation.service.ts
│   ├── allocate-day.ts
│   └── audit.service.ts
├── entities/                 # Data Access Layer: ORM models
│   ├── day-slot.entity.ts
│   ├── idempotency-key.entity.ts
│   └── audit-event.entity.ts
├── data-source.ts            # Data Access Layer: Database connection
├── config/                   # Configuration
│   └── app.config.ts
└── utils/                    # Utilities (bootstrap data)
    └── bootstrap.util.ts
```

**Layer Breakdown:**

1. **Presentation Layer (API/HTTP):**
   - `routes/` - Route definitions and path mapping
   - `controllers/` - HTTP request/response handling
   - `validation/` - Zod schemas for input validation
   - `middleware/` - Request processing pipeline

2. **Business Logic Layer:**
   - `services/` - Core business rules
     - `allocation.service.ts` - Main allocation logic
     - `allocate-day.ts` - Day-specific logic
     - `audit.service.ts` - Audit trail management
   - **Transactions** - Managed via TypeORM QueryRunner
   - **Idempotency** - Implemented in service layer
   - **Concurrency control** - `SELECT FOR UPDATE SKIP LOCKED`

3. **Data Access Layer:**
   - `entities/` - TypeORM entities (mapping to database tables)
   - `data-source.ts` - Database connection configuration
   - **ORM:** TypeORM for MySQL
   - **Repositories:** Built-in TypeORM repository pattern

**Cross-cutting Concerns:**
- Logging (Pino)
- Metrics (Prometheus)
- Correlation IDs
- OpenTelemetry tracing

---

### Piloto-Net (.NET 9 + C# + PostgreSQL)

**Structure:**
```
piloto-Net/src/Api/
├── Endpoints/                # Presentation Layer: Minimal APIs
│   ├── VacationEndpoints.cs
│   ├── HealthEndpoints.cs
│   └── AdminEndpoints.cs
├── Models/                   # Presentation Layer: DTOs & Validation
│   ├── DayAllocationRequest.cs
│   ├── WeekAllocationRequest.cs
│   └── ValidationAttributes.cs
├── Services/                 # Business Logic Layer
│   ├── AllocationService.cs
│   ├── AuditService.cs
│   └── IdempotencyService.cs
├── Data/                     # Data Access Layer
│   ├── Entities/
│   │   ├── DaySlot.cs
│   │   ├── IdempotencyKey.cs
│   │   └── AuditEvent.cs
│   ├── DatabaseInitializer.cs
│   └── Migrations/
├── Configuration/            # Dependency Injection & Config
│   ├── ServiceConfiguration.cs
│   ├── TelemetryConfiguration.cs
│   └── PerformanceConfiguration.cs
└── Program.cs                # Application entry point
```

**Layer Breakdown:**

1. **Presentation Layer (API/HTTP):**
   - `Endpoints/` - .NET Minimal API endpoints
   - `Models/` - Request/Response DTOs
     - Data annotations for validation
     - Custom validation attributes
   - `Program.cs` - Middleware pipeline configuration

2. **Business Logic Layer:**
   - `Services/` - Core business logic
     - `AllocationService.cs` - Main allocation orchestration
     - `AuditService.cs` - Audit trail with cryptographic hashing
     - `IdempotencyService.cs` - Idempotency key management
   - **Transactions** - Managed via explicit transaction scopes (Dapper + Npgsql)
   - **Pessimistic locking** - Database-level locks
   - **Multi-threading** - ThreadPool optimization

   - `Data/DatabaseInitializer.cs` - Schema and index creation
   - `Data/Entities/` - Entity models (POCOs)
   - **ORM:** Dapper (micro-ORM) for PostgreSQL
   - **Repository pattern:** Not used; direct SQL via Dapper

**Cross-cutting Concerns:**
- OpenTelemetry (tracing, metrics)
- Prometheus.NET (metrics export)
- ASP.NET Core logging
- Response compression
- HTTP/3 support (QUIC)

---

## Why 3-Tier Architecture?

### ✅ Advantages for This Project

1. **Simplicity:**
   - Easy to understand
   - Low learning curve
   - Straightforward folder structure

2. **Productivity:**
   - Fast development
   - Clear separation of concerns
   - Easy to navigate codebase

3. **Performance:**
   - Single process, no network overhead
   - Direct database access
   - No distributed system complexity

4. **Deployment:**
   - Single deployment unit
   - Easy to containerize
   - Simple scaling (horizontal or vertical)

5. **Maintainability:**
   - Clear boundaries between layers
   - Easy to locate code
   - Predictable structure

6. **Perfect fit for the problem:**
   - Single-purpose API (vacation allocation)
   - No complex domain logic requiring DDD
   - No need for microservices complexity
   - Performance is critical (monolith is faster)

---

## Architectural Patterns Used WITHIN the 3-Tier Structure

While the overall structure is 3-tier, both modern pilots employ additional patterns:

### 1. **Dependency Injection (DI)**

**Piloto-NodeJs:**
- Not explicit DI container
- Dependencies passed to constructors/functions
- Singletons for services

**Piloto-Net:**
- Built-in .NET DI container
- Service registration in `Configuration/ServiceConfiguration.cs`
- Scoped/Singleton/Transient lifetimes

### 2. **Repository/Data Access Pattern**

**Piloto-NodeJs:**
- TypeORM repositories
- `AppDataSource.getRepository(Entity)`

**Piloto-Net:**
- No repository abstraction; direct SQL via Dapper
- Parameterized queries mapped to POCOs

### 3. **Service Layer Pattern**

Both pilots:
- Services encapsulate business logic
- Controllers/Endpoints are thin (just HTTP handling)
- Services can call other services

### 4. **Middleware Pipeline**

Both pilots:
- Request processing pipeline
- Logging, metrics, correlation IDs
- Error handling

### 5. **DTO Pattern (Data Transfer Objects)**

Both pilots:
- Request/Response models separate from entities
- Validation on DTOs, not entities
- Prevent over-posting attacks

### 6. **Transaction Script Pattern**

Both pilots:
- Services orchestrate transactions
- Each service method = one use case
- Imperative, step-by-step logic

---

## Why NOT Other Architectures?

### Clean Architecture / Hexagonal

**Not needed because:**
- ✅ No complex domain logic
- ✅ Single infrastructure (database type per pilot)
- ✅ No need to swap implementations
- ✅ Overkill for this use case

**Would add:**
- ❌ More folders/files (infrastructure, application, domain, presentation)
- ❌ More abstractions (ports, adapters, use cases)
- ❌ Slower development
- ❌ Harder to navigate for simple logic

### Domain-Driven Design (DDD)

**Not needed because:**
- ✅ Simple domain (just slot allocation)
- ✅ No complex business rules
- ✅ No bounded contexts
- ✅ No ubiquitous language needed

**Would add:**
- ❌ Aggregates, value objects, domain events
- ❌ Rich domain models (anemic is fine here)
- ❌ Repository abstractions
- ❌ Complexity without benefit

### Microservices

**Not needed because:**
- ✅ Single bounded context (vacation allocation)
- ✅ No independent scaling needs
- ✅ No team autonomy requirements
- ✅ Performance critical (monolith is faster)

**Would add:**
- ❌ Network latency
- ❌ Distributed transactions complexity
- ❌ Service discovery overhead
- ❌ Multiple databases to manage

### CQRS

**Not needed because:**
- ✅ Simple read/write patterns
- ✅ Same model works for both
- ✅ No read/write scalability mismatch

**Would add:**
- ❌ Separate read/write models
- ❌ Event sourcing complexity
- ❌ Eventual consistency issues

---

## Comparison: 3-Tier vs. Alternatives

| Aspect | 3-Tier (This Project) | Clean/Hexagonal | DDD | Microservices |
|--------|----------------------|------------------|-----|---------------|
| **Complexity** | ⭐ Low | ⭐⭐⭐ Medium | ⭐⭐⭐⭐ High | ⭐⭐⭐⭐⭐ Very High |
| **Learning Curve** | ⭐ Easy | ⭐⭐⭐ Moderate | ⭐⭐⭐⭐ Steep | ⭐⭐⭐⭐⭐ Very Steep |
| **Development Speed** | ⭐⭐⭐⭐⭐ Fast | ⭐⭐⭐ Moderate | ⭐⭐ Slow | ⭐ Very Slow |
| **Performance** | ⭐⭐⭐⭐⭐ Excellent | ⭐⭐⭐⭐ Good | ⭐⭐⭐⭐ Good | ⭐⭐ Fair (network overhead) |
| **Scalability** | ⭐⭐⭐ Good (vertical/horizontal) | ⭐⭐⭐ Good | ⭐⭐⭐ Good | ⭐⭐⭐⭐⭐ Excellent (independent) |
| **Maintainability** | ⭐⭐⭐⭐ Good | ⭐⭐⭐⭐⭐ Excellent | ⭐⭐⭐⭐⭐ Excellent | ⭐⭐⭐ Moderate (distributed) |
| **Testability** | ⭐⭐⭐ Good | ⭐⭐⭐⭐⭐ Excellent | ⭐⭐⭐⭐⭐ Excellent | ⭐⭐⭐⭐ Good |
| **Best For** | Simple-to-moderate apps | Complex apps, multiple infra | Complex domains | Large systems, teams |

---

## Anti-Patterns Avoided

Even with 3-tier, we avoid common anti-patterns:

### ✅ NOT Smart UI Anti-Pattern
- **Anti-pattern:** All logic in controllers/endpoints
- **This project:** Thin controllers, logic in services

### ✅ NOT Anemic Domain Model (mostly)
- **Anti-pattern:** Entities with zero behavior
- **This project:** Entities have some behavior (though limited)
- **Note:** Anemic is acceptable for CRUD-heavy apps

### ✅ NOT Spaghetti Code
- **Anti-pattern:** No structure, dependencies everywhere
- **This project:** Clear layers, controlled dependencies

### ✅ NOT God Service
- **Anti-pattern:** One service does everything
- **This project:** Multiple focused services (allocation, audit, idempotency)

### ✅ NOT Direct Database Access from Controllers
- **Anti-pattern:** Controllers query database directly
- **This project:** Controllers → Services → Repositories/Data Access

---

## When to Evolve This Architecture

Consider moving to a different architecture if:

### → Clean Architecture / Hexagonal
- Need to support multiple databases easily
- Need to swap infrastructure frequently
- Business logic becomes very complex
- Want to delay infrastructure decisions

### → Domain-Driven Design
- Domain becomes significantly more complex
- Multiple bounded contexts emerge
- Need ubiquitous language across teams
- Rich business rules appear

### → Microservices
- Different parts need independent scaling
- Multiple teams working on different features
- Need independent deployments
- Different data storage requirements per feature

### → CQRS
- Read and write loads become very different
- Need different models for reads vs. writes
- Event sourcing becomes beneficial
- Audit trail requires full event history

---

## Recommendations

### For Small-to-Medium APIs (like this project):

✅ **Keep 3-tier architecture**
- Simple, fast, productive
- Adequate separation of concerns
- Easy to understand and maintain
- Performance is excellent

### If complexity grows:

**Step 1:** Add more patterns within 3-tier
- Use repository pattern explicitly
- Add more service boundaries
- Introduce domain events (in-process)
- Add specification pattern for queries

**Step 2:** Consider Clean Architecture
- Only if infrastructure swapping is needed
- Keep 3-tier folder structure, add dependency inversion
- Gradual migration possible

**Step 3:** DDD (if truly needed)
- Only if domain complexity justifies it
- Don't force DDD on CRUD operations

**❌ Don't jump to microservices prematurely**
- Most monoliths never need to become microservices
- Microservices are for organizational scaling, not technical

---

## Summary

**Architecture Style:** 3-Tier (3-Layer) Monolithic Architecture

**Why this choice:**
- ✅ Appropriate for the problem size
- ✅ Fast development and high performance
- ✅ Clear separation of concerns
- ✅ Easy to understand and maintain
- ✅ Adequate for production use

**What it's not:**
- ❌ NOT microservices
- ❌ NOT clean/hexagonal architecture
- ❌ NOT DDD
- ❌ NOT vertical slice architecture
- ❌ NOT CQRS

**Trade-offs accepted:**
- ⚖️ Less infrastructure flexibility (acceptable - single database per pilot)
- ⚖️ Not as testable as Clean Architecture (still good enough)
- ⚖️ Couples to database technology (acceptable - PostgreSQL/MySQL are stable)

**Result:** A pragmatic, production-ready architecture that fits the problem perfectly.

---

**Last Updated:** October 6, 2025
