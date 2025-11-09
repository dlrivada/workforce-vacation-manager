# ADR-010: Node.js 18 Platform for Pilot-0

**Status:** Accepted

**Date:** 2024-09-01

**Deciders:** Architecture team

**Technical Story:** Platform selection for baseline implementation

---

## Context

For the baseline implementation (Pilot-0), we need a platform that:

- Enables rapid prototyping and iteration
- Has strong ecosystem support for REST APIs
- Integrates well with MongoDB
- Is familiar to the development team
- Allows quick validation of business requirements

The baseline serves as a reference implementation to:

1. Validate the vacation allocation domain model
2. Demonstrate basic functionality
3. Document architectural problems arising from pre-modern patterns
4. Provide a comparison point for modern implementations (piloto-NodeJs, piloto-Net)

Team context:

- Strong JavaScript/Node.js experience
- Limited initial understanding of vacation allocation domain
- Need for fast feedback loops during requirements discovery

---

## Decision

Use **Node.js 18 LTS** with **plain JavaScript** (ES6+) for Pilot-0:

- **Runtime:** Node.js 18.x LTS (long-term support)
- **Language:** JavaScript (not TypeScript) to minimize initial setup
- **Module System:** ES modules (`"type": "module"` in package.json)
- **Web Framework:** Express.js 4.x for HTTP routing
- **Database Driver:** Native MongoDB driver 4.x
- **Testing:** Mocha + Chai for unit/integration tests
- **Process Management:** Docker with node:18-alpine base image

```javascript
// Example endpoint structure
import express from 'express';
import { allocateDay } from './services/allocation.js';

const app = express();

app.post('/requests/day', async (req, res) => {
  const { deptIdHex, day, empIdHex } = req.body;
  const result = await allocateDay(deptIdHex, day, empIdHex);
  res.json(result);
});

app.listen(3001, () => console.log('Pilot-0 API on port 3001'));
```

---

## Consequences

### Positive Consequences

- **Rapid Development**: Minimal boilerplate, fast iteration cycles
- **Large Ecosystem**: npm provides mature packages for all needs (express, mongodb, prometheus)
- **Async I/O**: Non-blocking event loop handles concurrent requests efficiently
- **Low Learning Curve**: Team familiar with JavaScript patterns
- **Docker Integration**: Lightweight containers with node:18-alpine (~100MB)
- **Observability Ready**: prom-client for Prometheus metrics, winston for logging

### Negative Consequences

- **No Type Safety**: Untyped JavaScript leads to runtime errors that TypeScript would catch at compile time
- **Error-Prone Refactoring**: Renaming, moving functions risky without IDE support
- **Implicit Contracts**: API contracts not enforced by type system
- **Runtime Surprises**: `undefined` propagation, dynamic typing issues discovered late
- **Limited IDE Support**: Auto-completion and refactoring less reliable than statically typed languages

### Neutral Consequences

- **Migration Path**: piloto-NodeJs uses TypeScript, addressing type safety concerns
- **Documentation Value**: Pilot-0's JavaScript limitations become teaching moments about value of type systems
- **Performance Baseline**: Single-threaded event loop performance establishes comparison point

---

## Alternatives Considered

### Alternative 1: TypeScript + Node.js

**Pros:**

- Type safety catches errors at compile time
- Better IDE support (auto-completion, refactoring)
- Self-documenting code with interfaces
- Easier maintenance and refactoring

**Cons:**

- Additional build step (tsc compilation)
- Longer initial setup (tsconfig.json, type definitions)
- Slower iteration during requirements discovery phase
- Learning curve for team members new to TypeScript

**Why rejected:** Pilot-0 prioritizes speed of initial development. Type safety is critical for production but adds overhead during prototyping. piloto-NodeJs uses TypeScript to demonstrate benefits once requirements are stable.

### Alternative 2: Python + Flask

**Pros:**

- Concise, readable syntax
- Strong data processing libraries
- Good MongoDB integration (pymongo)
- Dynamic typing like JavaScript

**Cons:**

- Team less experienced with Python
- Slower HTTP performance than Node.js in async workloads
- Different async model (asyncio) requires learning
- Less mature observability ecosystem for Prometheus

**Why rejected:** Team expertise in Node.js outweighs Python's benefits. Node.js async I/O model better suited for high-concurrency API workloads.

### Alternative 3: .NET + C #

**Pros:**

- Strong type system
- High performance
- Excellent tooling (Visual Studio, Rider)
- LINQ for data queries

**Cons:**

- Much slower prototyping phase
- Heavier runtime and container images
- Team unfamiliar with C# and .NET ecosystem
- Overkill for baseline implementation

**Why rejected:** .NET's strengths (performance, type safety) are unnecessary for baseline and slow down prototyping. piloto-Net leverages .NET for production-grade implementation.

---

## Implementation Notes

- **Dockerfile:**

  ```dockerfile
  FROM node:18-alpine
  WORKDIR /app
  COPY package*.json ./
  RUN npm ci --only=production
  COPY . .
  CMD ["node", "src/index.js"]
  ```

- **Key Dependencies:**
  - `express@4.18.x` - Web framework
  - `mongodb@4.17.x` - Database driver
  - `prom-client@14.x` - Prometheus metrics
  - `winston@3.x` - Structured logging

- **Development Workflow:**

  ```bash
  npm install          # Install dependencies
  npm test             # Run Mocha tests
  npm start            # Start server (port 3001)
  ```

- **Docker Compose Integration:**
  - Depends on MongoDB container
  - Exposes port 3001
  - Connects to observability stack (Prometheus, Loki)

**Timeline:**

- 2024-09-01: Node.js 18 selected, Express app initialized
- 2024-09-10: All core endpoints implemented
- 2024-10-01: Tests passing, race conditions documented
- 2024-11-15: Comparison with piloto-NodeJs (TypeScript) begins

---

## Related Decisions

- [ADR-019](019-mongodb-for-pilot0.md) - MongoDB database choice complements Node.js
- [ADR-021](021-express-framework-nodejs.md) - Express.js web framework selection
- [ADR-011](011-typescript-nodejs-pilot.md) - TypeScript adoption in piloto-NodeJs addresses Pilot-0 limitations
- [ADR-012](012-jest-testing-framework.md) - Jest testing in piloto-NodeJs vs Mocha in Pilot-0

---

## References

- [Node.js 18 Documentation](https://nodejs.org/docs/latest-v18.x/api/)
- [Node.js Best Practices](https://github.com/goldbergyoni/nodebestpractices)
- [Express.js Guide](https://expressjs.com/en/guide/routing.html)
- [MongoDB Node.js Driver](https://mongodb.github.io/node-mongodb-native/)
- [Pilot-0 Implementation](../../../piloto-0/src/)
