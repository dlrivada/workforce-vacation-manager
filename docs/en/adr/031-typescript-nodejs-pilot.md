# ADR-031: TypeScript Migration for piloto-NodeJs

**Status:** Accepted

**Date:** 2024-11-08

**Deciders:** Tech Lead, Node.js Team

**Technical Story:** Improve code quality, maintainability, and catch errors at compile-time in piloto-NodeJs

---

## Context

The piloto-NodeJs was initially prototyped in plain JavaScript for rapid development. As the codebase grew, several pain points emerged:

**Problems with Plain JavaScript:**

- **No Type Safety**: Runtime errors from typos, wrong types, undefined properties
- **Poor IDE Support**: Limited autocomplete, refactoring, and navigation
- **Documentation Burden**: JSDoc comments inconsistent and often out of sync
- **Refactoring Risk**: No compiler to catch breaking changes
- **Integration Issues**: Hard to verify contracts between modules

**Example JavaScript Bug:**

```javascript
// Bug: dept_id is string, but code expects number
function allocateDay(empId, deptId, day) {
  if (deptId > 100) {  // Always true if deptId is "042"!
    // ...
  }
}
```

This bug compiles fine but fails at runtime.

Forces at play:

- **Business requirements**: System must be reliable and maintainable
- **Team capabilities**: Team familiar with JavaScript, learning TypeScript is incremental
- **Technical constraints**: Need better tooling for refactoring and code navigation
- **Comparison goal**: Piloto-Net uses C# (strongly typed), fair comparison requires TypeScript
- **Maintainability**: Codebase growing, type safety reduces bugs

---

## Decision

Migrate piloto-NodeJs from JavaScript to TypeScript with strict configuration:

**TypeScript Configuration:**

```json
{
  "compilerOptions": {
    "target": "ES2022",
    "module": "commonjs",
    "lib": ["ES2022"],
    "strict": true,
    "esModuleInterop": true,
    "skipLibCheck": true,
    "forceConsistentCasingInFileNames": true,
    "resolveJsonModule": true,
    "noImplicitAny": true,
    "strictNullChecks": true,
    "strictFunctionTypes": true,
    "strictPropertyInitialization": true,
    "noUnusedLocals": true,
    "noUnusedParameters": true,
    "noImplicitReturns": true,
    "noFallthroughCasesInSwitch": true
  }
}
```

**Migration Strategy:**

1. Install TypeScript and type definitions (`@types/node`, `@types/express`)
2. Rename `.js` files to `.ts` progressively (not all at once)
3. Fix type errors incrementally
4. Enable stricter compiler options as code improves
5. Add type definitions for domain models
6. Configure build pipeline to compile TypeScript → JavaScript

**Type Definitions for Domain:**

```typescript
// src/models/types.ts
export interface Employee {
  id: string;
  name: string;
  dept_id: string;
  email: string;
}

export interface DaySlot {
  id: number;
  day: Date;
  dept_id: string;
  allocated_count: number;
  capacity: number;
}

export interface AllocationRequest {
  emp_id: string;
  dept_id: string;
  day: Date;
  correlation_id: string;
  idempotency_key: string;
}
```

**Benefits:**

- Compile-time error detection
- Better IDE autocomplete and refactoring
- Self-documenting code (types as documentation)
- Easier onboarding for new team members
- Catch integration issues early

---

## Consequences

### Positive Consequences

- **Caught 12 Bugs During Migration**: Type errors revealed hidden bugs before they reached production
- **Better IDE Support**: VSCode autocomplete, go-to-definition, refactoring tools work perfectly
- **Faster Development**: Less time debugging runtime type errors
- **Self-Documenting**: Function signatures show expected types clearly
- **Refactoring Confidence**: Compiler catches breaking changes immediately
- **Team Satisfaction**: Developers prefer TypeScript after learning curve

**Bugs Found:**

1. Department ID sometimes string, sometimes number (inconsistent)
2. Date parameter typed as string but used as Date object
3. Missing null checks caused "Cannot read property of undefined" errors
4. Callback function had wrong signature
5. Configuration object had typo in property name
6. Array method returned wrong type
7-12. Various similar type mismatches

### Negative Consequences

- **Build Step Required**: Need to compile TypeScript → JavaScript (mitigated by automated build)
- **Learning Curve**: 1-2 weeks for team to learn TypeScript basics (mitigated by incremental adoption)
- **Initial Migration Time**: 3-4 days to migrate codebase (one-time cost)
- **Type Definitions**: Some npm packages lack type definitions (mitigated by community @types packages)

### Neutral Consequences

- **Boilerplate**: Some type annotations feel verbose (but provide value)
- **Build Time**: ~2 seconds compilation time (negligible)

---

## Alternatives Considered

### Alternative 1: Stay with JavaScript + JSDoc

**Pros:**

- No migration required
- No build step
- Familiar to all developers
- Smaller bundle size

**Cons:**

- JSDoc is optional and often out of sync
- No compile-time checking
- Poor IDE support compared to TypeScript
- Runtime errors remain problem
- Manual type checking is error-prone

**Why rejected:** TypeScript provides much better type safety and tooling

### Alternative 2: Flow (Facebook's Type System)

**Pros:**

- Similar to TypeScript
- Gradual typing like TypeScript
- Good IDE support

**Cons:**

- Smaller community than TypeScript
- Less tooling support
- Fewer type definitions available
- Facebook is phasing out Flow in favor of TypeScript

**Why rejected:** TypeScript has better ecosystem and community support

### Alternative 3: ReasonML/ReScript

**Pros:**

- Even stronger type system than TypeScript
- OCaml-based (functional programming)
- Excellent type inference

**Cons:**

- Different syntax from JavaScript (steep learning curve)
- Much smaller ecosystem
- Harder to hire developers
- Overkill for this project

**Why rejected:** Too different from JavaScript, team would need months to learn

### Alternative 4: Keep JavaScript, Add Runtime Validation

**Pros:**

- No migration
- Runtime validation catches errors
- Libraries like Joi, Yup, Zod available

**Cons:**

- Only catches errors at runtime (too late)
- Performance overhead of validation
- Still no IDE support
- Validation code is extra boilerplate

**Why rejected:** Compile-time checking is much better than runtime validation

---

## Implementation Notes

- Installed TypeScript: `npm install --save-dev typescript @types/node @types/express`
- Created `tsconfig.json` with strict settings
- Migrated files incrementally over 4 days:
  - Day 1: Models and types
  - Day 2: Controllers
  - Day 3: Services
  - Day 4: Tests and utilities
- Updated `package.json` scripts:

  ```json
  {
    "scripts": {
      "build": "tsc",
      "dev": "ts-node-dev src/index.ts",
      "start": "node dist/index.js"
    }
  }
  ```

- Configured Docker to build TypeScript during image creation
- All 32 tests updated to TypeScript

**Timeline:**

- Day 1: Install TypeScript, configure tsconfig.json
- Day 2-3: Migrate existing code to TypeScript
- Day 4: Fix type errors and bugs found
- Day 5: Update tests and CI/CD

**Dependencies:**

- Node.js 20+
- TypeScript 5.0+
- ts-node-dev for development

---

## Related Decisions

- [ADR-015](015-jest-testing-framework.md) - Jest works seamlessly with TypeScript
- [ADR-013](013-split-typeorm-for-nodejs.md) - TypeORM provides excellent TypeScript support
- [ADR-012](012-split-mysql-for-nodejs.md) - MySQL + TypeScript integration

---

## References

- [TypeScript Documentation](https://www.typescriptlang.org/docs/)
- [TypeScript Handbook](https://www.typescriptlang.org/docs/handbook/intro.html)
- [ts-node-dev for Development](https://github.com/wclr/ts-node-dev)
- [DefinitelyTyped (@types packages)](https://github.com/DefinitelyTyped/DefinitelyTyped)
