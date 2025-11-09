# ADR-004: Adopt 3-Tier Monolithic Architecture

**Status:** ✅ Accepted

**Date:** 2024-09-15

**Deciders:** Technical Team

**Technical Story:** Architectural pattern analysis for vacation allocation system

---

## Context

The vacation allocation system requires a clear architectural pattern that:

- Separates concerns effectively
- Enables rapid development and iteration
- Provides adequate performance for expected load
- Is maintainable by a small team
- Fits the problem domain (slot allocation with concurrency control)

The system's core requirements:

- **Single bounded context**: Vacation slot allocation
- **Performance critical**: Must handle concurrent requests efficiently
- **Moderate complexity**: Business logic is straightforward (allocation rules, availability checks)
- **Small team**: 1-3 developers maintaining the codebase
- **No microservices need**: No independent scaling or team autonomy requirements

Several architectural patterns were evaluated:

- 3-Tier (3-Layer) Monolithic Architecture
- Clean Architecture / Hexagonal Architecture
- Domain-Driven Design (DDD)
- Microservices Architecture
- Vertical Slice Architecture
- CQRS (Command Query Responsibility Segregation)

---

## Decision

We adopt a **3-Tier (3-Layer) Monolithic Architecture** for all three pilots, with the following structure:

```mermaid
graph TB
    Client[Client/HTTP Request]

    subgraph Presentation["PRESENTATION LAYER"]
        Routes[Routes/Endpoints]
        Controllers[Controllers]
        Validation[Input Validation]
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

### Layer Responsibilities

**1. Presentation Layer (HTTP API)**

- Route definitions and path mapping
- HTTP request/response handling
- Input validation (Zod schemas, Data Annotations)
- Middleware pipeline (logging, metrics, correlation IDs)

**2. Business Logic Layer**

- Core business rules and validations
- Transaction orchestration
- Idempotency management
- Concurrency control
- Audit trail logic

**3. Data Access Layer**

- Database connection management
- Entity/model definitions (ORM mappings)
- Query execution
- Repository pattern (explicit or implicit via ORM)

### Implementation per Pilot

**Piloto-0 (Legacy - Demonstration of Anti-patterns):**

- Flat structure with all layers collapsed into `app.js`
- Intentionally demonstrates what NOT to do

**Piloto-NodeJs (Node.js + TypeScript + MySQL):**

- `routes/` + `controllers/` + `middleware/` → Presentation
- `services/` → Business Logic
- `entities/` + `data-source.ts` → Data Access

**Piloto-Net (.NET 9 + C# + PostgreSQL):**

- `Endpoints/` + `Models/` → Presentation
- `Services/` → Business Logic
- `Data/` + `Entities/` → Data Access

---

## Consequences

### Positive Consequences

- **✅ Simplicity**: Easy to understand and navigate for new developers
- **✅ Development Speed**: Fast feature implementation, no architectural overhead
- **✅ Performance**: Single process, no network latency between layers
- **✅ Maintainability**: Clear boundaries, predictable code locations
- **✅ Deployment**: Single deployment unit, easy containerization
- **✅ Testability**: Good enough for most scenarios (unit + integration tests)
- **✅ Perfect Fit**: Architecture matches problem complexity

### Negative Consequences

- **❌ Infrastructure Coupling**: Tied to specific database technology per pilot
  - **Mitigation**: Acceptable trade-off; databases are stable, rarely changed

- **❌ Less Testable than Clean Architecture**: No dependency inversion at architecture level
  - **Mitigation**: ORM abstractions provide sufficient testability; can mock repositories

- **❌ Not as Flexible for Swapping Infrastructure**: Can't easily switch databases without code changes
  - **Mitigation**: Not a requirement; each pilot demonstrates a specific database

### Neutral Consequences

- **⚖️ Anemic Domain Models**: Entities are mostly data holders, logic in services
  - Acceptable for CRUD-heavy applications

- **⚖️ Horizontal Layers**: Shared by all features (vs. vertical slices per feature)
  - Appropriate for small-to-medium applications

---

## Alternatives Considered

### Alternative 1: Clean Architecture / Hexagonal Architecture

**Pros:**

- Maximum testability via dependency inversion
- Infrastructure can be swapped easily
- Domain logic completely isolated from infrastructure

**Cons:**

- More complex folder structure (4-5 layers instead of 3)
- More abstractions (ports, adapters, use cases, interfaces)
- Slower development for simple CRUD operations
- Overkill for straightforward business logic

**Why rejected:** The problem domain doesn't require this level of abstraction. We're not swapping databases frequently, and business logic is moderate complexity. The added complexity slows down development without clear benefits.

---

### Alternative 2: Domain-Driven Design (DDD)

**Pros:**

- Rich domain models with encapsulated behavior
- Ubiquitous language across team and stakeholders
- Aggregates enforce business invariants
- Well-suited for complex domains

**Cons:**

- Significant upfront modeling effort
- Requires deep domain expertise
- Overkill for simple allocation rules
- More code for same functionality

**Why rejected:** The domain is straightforward (slot availability and allocation). We don't have multiple bounded contexts, complex aggregates, or intricate business rules that justify DDD's complexity.

---

### Alternative 3: Microservices Architecture

**Pros:**

- Independent scaling of services
- Team autonomy per service
- Technology diversity (different stack per service)
- Independent deployments

**Cons:**

- Network latency between services
- Distributed transaction complexity
- Service discovery overhead
- Multiple databases to manage
- Operational complexity

**Why rejected:** We have a single bounded context (vacation allocation). No need for independent scaling or team autonomy. Performance is critical, so monolith's lack of network overhead is advantageous.

---

### Alternative 4: Vertical Slice Architecture

**Pros:**

- Features organized by use case, cutting across all layers
- Each feature is self-contained
- Easy to add/remove features

**Cons:**

- Code duplication across slices
- Harder to enforce shared patterns
- Not well-suited for shared resources (like slot allocation)

**Why rejected:** Our features share significant logic (slot locking, availability checks, audit trail). Vertical slices would lead to duplication. Horizontal layers provide better code reuse.

---

### Alternative 5: CQRS (Command Query Responsibility Segregation)

**Pros:**

- Optimized read and write models
- Better scalability when read/write loads differ
- Natural fit for event sourcing

**Cons:**

- Eventual consistency complexity
- Separate models to maintain
- Overkill for simple CRUD

**Why rejected:** Our read and write patterns are similar. Same model works for both. No need for event sourcing or separate read/write stores.

---

## Implementation Notes

### Patterns Used Within 3-Tier Structure

Even though we adopt 3-tier, we employ additional patterns:

1. **Dependency Injection**
   - Piloto-NodeJs: Manual DI via function parameters
   - Piloto-Net: Built-in .NET DI container

2. **Repository/Data Access Pattern**
   - Piloto-NodeJs: TypeORM repositories
   - Piloto-Net: Direct SQL via Dapper (no DbContext)

3. **Service Layer Pattern**
   - Thin controllers/endpoints (HTTP handling only)
   - Services encapsulate all business logic

4. **DTO Pattern**
   - Separate request/response models from entities
   - Prevents over-posting attacks

5. **Middleware Pipeline**
   - Cross-cutting concerns (logging, metrics, correlation)
   - Request processing pipeline

6. **Transaction Script Pattern**
   - Each service method = one use case
   - Imperative, step-by-step transaction logic

### Anti-Patterns Avoided

- ✅ NOT Smart UI (logic in controllers)
- ✅ NOT God Service (one service for everything)
- ✅ NOT Spaghetti Code (unstructured dependencies)
- ✅ NOT Direct DB Access from Controllers

### When to Evolve

Consider evolving to a different architecture if:

**→ Clean Architecture / Hexagonal:**

- Need to support multiple databases easily
- Infrastructure swapping becomes frequent
- Business logic becomes significantly more complex

**→ Domain-Driven Design:**

- Domain complexity increases dramatically
- Multiple bounded contexts emerge
- Rich business rules require domain model encapsulation

**→ Microservices:**

- Different features need independent scaling
- Multiple teams work on different parts
- Independent deployments become critical

**→ CQRS:**

- Read and write loads become very different
- Event sourcing provides clear benefits
- Separate models optimize performance significantly

---

## Related Decisions

- [ADR-009](009-database-selection.md) - Database Selection (supports single DB per pilot)
- [ADR-010](010-orm-vs-micro-orm.md) - ORM Strategy (data access layer implementation)
- [ADR-003](003-api-contract-design.md) - API Contract Design (presentation layer)
- [ADR-001](001-docker-deployment.md) - Docker Deployment (single deployment unit)

---

## References

- [Architecture Pattern Documentation](../architecture/ARCHITECTURE_PATTERN.md) - Full analysis
- [Architecture Overview](../architecture/OVERVIEW.md) - High-level architecture
- [Pilot-0 Problems](../architecture/PILOT0_PROBLEMS.md) - Anti-patterns demonstrated
- [Martin Fowler - Patterns of Enterprise Application Architecture](https://martinfowler.com/books/eaa.html)
- [3-Tier Architecture Pattern](https://en.wikipedia.org/wiki/Multitier_architecture)
