# ADR-011: Express Framework for Node.js Pilots

**Status:** Accepted

**Date:** 2024-09-05

**Deciders:** Architecture team

**Technical Story:** Web framework selection for Node.js implementations (Pilot-0 and piloto-NodeJs)

---

## Context

Both Node.js implementations (Pilot-0 and piloto-NodeJs) require a web framework to:

- Handle HTTP routing and middleware
- Parse request bodies (JSON)
- Manage CORS for frontend integration
- Provide error handling infrastructure
- Expose metrics for Prometheus scraping
- Support health check endpoints

Requirements:

- Lightweight and flexible (not opinionated)
- Mature ecosystem with extensive middleware
- Good performance for REST APIs
- Compatible with both JavaScript (Pilot-0) and TypeScript (piloto-NodeJs)
- Easy integration with observability stack (Prometheus, OpenTelemetry)

The framework should not impose heavy architectural patterns (like NestJS's decorators/modules), as:

- Pilot-0 prioritizes simplicity for rapid prototyping
- piloto-NodeJs uses explicit CQRS pattern, not framework-driven architecture

---

## Decision

Use **Express.js 4.x** as the web framework for both Node.js pilots:

- **Version:** Express 4.18+ (proven stable release)
- **Middleware Stack:**
  - `express.json()` for body parsing
  - `cors()` for cross-origin requests
  - `helmet()` for security headers
  - `prom-client` middleware for metrics
- **Routing:** Explicit route definitions in endpoint modules
- **Error Handling:** Centralized error middleware

```javascript
// Example Express setup
import express from 'express';
import cors from 'cors';
import helmet from 'helmet';
import { register } from 'prom-client';

const app = express();

// Middleware
app.use(helmet());
app.use(cors());
app.use(express.json());

// Routes
app.post('/requests/day', allocateDayHandler);
app.post('/requests/week', allocateWeekHandler);
app.get('/admin/stats', adminStatsHandler);

// Observability
app.get('/metrics', async (req, res) => {
  res.set('Content-Type', register.contentType);
  res.end(await register.metrics());
});

app.get('/health', (req, res) => res.json({ status: 'ok' }));

// Error handling
app.use((err, req, res, next) => {
  console.error(err);
  res.status(500).json({ error: 'Internal server error' });
});

app.listen(3000);
```

---

## Consequences

### Positive Consequences

- **Simplicity**: Minimal abstraction, close to Node.js http module
- **Flexibility**: No enforced architecture, works with any pattern (CQRS, layered, etc.)
- **Huge Ecosystem**: 14k+ middleware packages on npm
- **Battle-Tested**: Used by millions, mature and stable (v4 since 2014)
- **Performance**: Lightweight, ~10k req/s on single core for simple routes
- **Documentation**: Extensive guides and community resources

### Negative Consequences

- **No Batteries Included**: Must wire up validation, DI, error handling manually
- **Boilerplate**: More setup code compared to opinionated frameworks (NestJS, Fastify)
- **No Built-in Validation**: Requires separate library (joi, zod, express-validator)
- **Async Error Handling**: Requires explicit `try-catch` or wrapper utilities
- **No Native TypeScript Support**: Works with TypeScript but types come from `@types/express`

### Neutral Consequences

- **Learning Investment**: Simple to learn, but mastering middleware composition takes time
- **Convention Over Configuration**: Requires team discipline to maintain consistent patterns
- **Migration Path**: Can evolve toward Fastify (drop-in compatible) if performance becomes critical

---

## Alternatives Considered

### Alternative 1: Fastify

**Pros:**

- 2-3x faster than Express in benchmarks
- Schema-based validation built-in (JSON Schema)
- Better TypeScript support
- Modern async/await first design
- Lower overhead per request

**Cons:**

- Smaller ecosystem than Express
- Different middleware model (not Express-compatible)
- Less team familiarity
- More opinionated about validation

**Why rejected:** Express's maturity and ecosystem outweigh Fastify's performance gains for this project. Vacation allocation is not latency-critical enough to justify learning curve. Fastify is worth considering for future high-throughput APIs.

### Alternative 2: NestJS

**Pros:**

- Full-featured framework (batteries included)
- Built-in dependency injection
- Decorator-based routing (like Spring Boot)
- TypeScript-first design
- Excellent CLI tooling

**Cons:**

- Heavy abstraction layer (learning curve)
- Enforces specific architecture (modules, providers, controllers)
- Overkill for simple REST APIs
- Slower development for prototypes
- More complex to understand control flow

**Why rejected:** NestJS's opinionated architecture conflicts with explicit CQRS pattern used in piloto-NodeJs. For Pilot-0, NestJS is too heavyweight for rapid prototyping. The framework would obscure architectural decisions we want to demonstrate explicitly.

### Alternative 3: Koa

**Pros:**

- From Express creators (evolution of Express)
- Async/await native (no callbacks)
- Cleaner middleware composition (context object)
- Smaller core footprint

**Cons:**

- Smaller ecosystem than Express
- Less mature middleware selection
- Team unfamiliar with `ctx` pattern
- Migration from Express requires learning

**Why rejected:** Koa's benefits are marginal compared to Express for this project. Express's larger ecosystem and team familiarity make it the safer choice. Koa's advantages (async/await, context) can be achieved with Express + modern patterns.

---

## Implementation Notes

### Pilot-0 (JavaScript)

```javascript
// piloto-0/src/index.js
import express from 'express';
import { workerRoutes } from './routes/worker.js';
import { adminRoutes } from './routes/admin.js';

const app = express();
app.use(express.json());
app.use('/requests', workerRoutes);
app.use('/admin', adminRoutes);
app.listen(3001);
```

### piloto-NodeJs (TypeScript)

```typescript
// piloto-NodeJs/api/src/app.ts
import express, { Application } from 'express';
import { VacationEndpoints } from './endpoints/VacationEndpoints';
import { AdminEndpoints } from './endpoints/AdminEndpoints';

export function createApp(): Application {
  const app = express();

  app.use(express.json());
  app.use(cors({ origin: process.env.FRONTEND_URL }));

  // Explicit endpoint registration
  VacationEndpoints.register(app);
  AdminEndpoints.register(app);

  return app;
}
```

### Key Middleware Packages

- `helmet@7.x` - Security headers
- `cors@2.x` - CORS handling
- `express-async-errors@3.x` - Automatic async error catching
- `prom-client@14.x` - Prometheus metrics
- `express-rate-limit@6.x` - Rate limiting (optional)

**Timeline:**

- 2024-09-01: Express chosen for Pilot-0
- 2024-11-15: Decision codified after piloto-NodeJs starts
- 2024-12-01: Both pilots using Express successfully
- 2025-01-15: Express patterns documented in ADR

---

## Related Decisions

- [ADR-020](020-nodejs-platform-pilot0.md) - Node.js platform choice for Pilot-0
- [ADR-011](011-typescript-nodejs-pilot.md) - TypeScript in piloto-NodeJs, JavaScript in Pilot-0
- [ADR-024](024-minimal-apis-dotnet.md) - Contrasts with .NET Minimal APIs approach
- [ADR-015](015-adopt-cqrs-pattern.md) - CQRS pattern layered on top of Express

---

## References

- [Express.js Official Guide](https://expressjs.com/en/guide/routing.html)
- [Express Best Practices](https://expressjs.com/en/advanced/best-practice-performance.html)
- [Fastify vs Express Comparison](https://github.com/fastify/benchmarks)
- [Express TypeScript Guide](https://blog.logrocket.com/how-to-set-up-node-typescript-express/)
- [Express Error Handling](https://expressjs.com/en/guide/error-handling.html)
