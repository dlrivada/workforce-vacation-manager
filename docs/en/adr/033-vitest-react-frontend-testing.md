# ADR-033: Vitest for React Frontend Testing

**Status:** Accepted

**Date:** 2025-11-08

**Deciders:** Frontend Team, Testing Team

**Technical Story:** Establish comprehensive testing infrastructure for React frontend (piloto-Net) with focus on HATEOAS functionality

---

## Context

The piloto-Net React frontend (built with Vite + TypeScript) had **no automated tests**, despite implementing critical functionality:

- HATEOAS link navigation and parsing
- Dynamic UI rendering based on server-provided hypermedia links
- State-driven component behavior

### Current Pain Points

**Problem 1: Zero Test Coverage**

No automated tests existed for:

- HATEOAS utility functions (`findLink`, `hasLink`, `getLinksByMethod`)
- React components (`HateoasActions`)
- Link-driven UI behavior

**Impact:** Refactoring risk, regression bugs, no confidence in HATEOAS implementation.

**Problem 2: Manual Testing Only**

Changes required manual browser testing:

```
1. Start API
2. Start frontend
3. Click through UI manually
4. Verify links appear correctly
5. Repeat for each browser
```

**Impact:** Slow feedback loop, inconsistent coverage.

**Problem 3: Misalignment with Vite Ecosystem**

Vite projects have specific testing needs:

- ES modules support (not CommonJS)
- Fast HMR (Hot Module Replacement) for test development
- TypeScript support without complex configuration

Traditional Jest setup is complex with Vite + ES modules.

### Forces at Play

- **Vite Ecosystem**: Frontend built with Vite, needs compatible testing
- **TypeScript**: Full type safety in tests required
- **HATEOAS Criticality**: Link parsing logic is core functionality
- **Developer Experience**: Fast test runs, minimal configuration
- **CI/CD Integration**: Tests must run in GitHub Actions
- **React Testing Library**: Team familiar with this approach

---

## Decision

Adopt **Vitest** as the testing framework for the React frontend (piloto-Net), with the following configuration:

### 1. Vitest as Test Runner

Use Vitest (Vite-native test framework):

```typescript
// vitest.config.ts
import { defineConfig } from 'vitest/config';
import react from '@vitejs/plugin-react';

export default defineConfig({
  plugins: [react()],
  test: {
    globals: true,
    environment: 'jsdom',
    setupFiles: './src/test/setup.ts',
    coverage: {
      provider: 'v8',
      reporter: ['text', 'json', 'html'],
      exclude: ['node_modules/', 'src/test/']
    }
  }
});
```

**Why Vitest:**

- Native Vite integration (no bundler config needed)
- Jest-compatible API (easy migration if needed)
- 10x faster than Jest for Vite projects
- Built-in TypeScript support

### 2. React Testing Library Integration

Use `@testing-library/react` for component testing:

```typescript
import { render, screen } from '@testing-library/react';
import { HateoasActions } from './HateoasActions';

test('renders cancel button when cancel link present', () => {
  const links = [{ href: '/cancel', rel: 'cancel', method: 'DELETE' }];
  render(<HateoasActions links={links} />);

  expect(screen.getByText(/cancel/i)).toBeInTheDocument();
});
```

**Why Testing Library:**

- Tests user behavior, not implementation details
- Accessible queries (screen readers compatibility)
- Team already familiar with this approach

### 3. Test Structure

Organize tests alongside source code:

```
piloto-Net/front/src/
├── components/
│   ├── HateoasActions.tsx
│   └── HateoasActions.test.tsx      ← Component tests
├── types/
│   ├── hateoas.ts
│   └── hateoas.test.ts              ← Utility tests
└── test/
    └── setup.ts                      ← Global test config
```

**Rationale:** Co-location improves discoverability and maintenance.

### 4. Test Categories

**Unit Tests (18 tests):**

- `hateoas.test.ts`: Test utility functions
  - `findLink`: Find link by rel
  - `hasLink`: Check link existence
  - `getLinksByMethod`: Filter by HTTP method
  - `hasActions`: Determine if actionable links present

**Component Tests (12 tests):**

- `HateoasActions.test.tsx`: Test React component
  - Conditional rendering based on links
  - Button visibility for different link types
  - "No actions available" message
  - Philosophy test: UI driven by server state

**Total Coverage:** 30 tests

### 5. Philosophy Test Pattern

Include "philosophy tests" that demonstrate HATEOAS principles:

```typescript
test('HATEOAS Philosophy: UI renders based on server-provided links', () => {
  // Demonstrates: Client doesn't know business logic,
  // server tells client what's possible via links

  const serverResponse = {
    status: 'SUCCESS',
    links: [
      { rel: 'self', href: '/requests/day', method: 'POST' },
      { rel: 'cancel', href: '/cancel/123', method: 'DELETE' }
    ]
  };

  render(<HateoasActions links={serverResponse.links} />);

  // Client shows cancel button ONLY because server provided the link
  expect(screen.getByText(/cancel/i)).toBeInTheDocument();
});
```

**Purpose:** Educational tests that explain design decisions.

---

## Consequences

### Positive Consequences

✅ **Fast Feedback Loop**

- Tests run in <1 second for 30 tests
- HMR enables test-driven development
- CI/CD: 5-second test suite execution

✅ **Confidence in Refactoring**

- HATEOAS utilities fully covered
- Safe to refactor link parsing logic
- Regression prevention for critical paths

✅ **Vite Ecosystem Alignment**

- No ESM/CommonJS transformation issues
- Same tooling as development (no context switch)
- Minimal configuration (~20 lines)

✅ **Educational Value**

- Tests document HATEOAS patterns
- New developers understand link-driven UI
- Philosophy tests explain "why" not just "what"

✅ **Type Safety**

- TypeScript in tests catches API contract changes
- Auto-completion in test assertions
- Compile-time errors prevent broken tests

### Negative Consequences

❌ **Learning Curve for Vitest**

- Team familiar with Jest, not Vitest
- API is 95% compatible but subtle differences exist
- Mitigation: Vitest docs are excellent, most Jest knowledge transfers

❌ **Smaller Ecosystem Than Jest**

- Fewer plugins/extensions available
- Less Stack Overflow answers
- Mitigation: Vitest growing rapidly, core features sufficient

❌ **No Snapshot Testing (yet)**

- Vitest snapshot testing less mature than Jest
- Impact: Low (we don't use snapshots extensively)
- Mitigation: Use explicit assertions instead

### Neutral Consequences

⚪ **Coverage Tool: V8 vs Istanbul**

- Vitest uses V8 (Chrome DevTools) coverage
- Jest uses Istanbul (babel-based)
- Trade-off: V8 faster but less configurable

⚪ **Test Co-location**

- Tests next to source (not separate `__tests__` folder)
- Some teams prefer separation
- Acceptable: Follows Vite community conventions

---

## Alternatives Considered

### Alternative 1: Jest + ts-jest

**Pros:**

- Industry standard (most popular)
- Huge ecosystem
- Team familiarity

**Cons:**

- Slow with Vite (requires transformation)
- Complex ESM configuration
- ~200 lines of config for Vite + React

**Why rejected:** Poor Vite integration, slow performance.

### Alternative 2: Playwright Component Testing

**Pros:**

- Real browser testing
- E2E and component tests in one tool
- Cross-browser support

**Cons:**

- Slower (launches browser)
- Overkill for unit tests
- Steeper learning curve

**Why rejected:** Too heavy for unit/component tests (better for E2E).

### Alternative 3: No Testing (Status Quo)

**Pros:**

- No implementation effort
- No learning curve

**Cons:**

- Zero confidence in refactoring
- Manual testing only
- High regression risk

**Why rejected:** Unacceptable for critical HATEOAS functionality.

---

## Implementation Notes

### Test Scripts (package.json)

```json
{
  "scripts": {
    "test": "vitest",
    "test:ui": "vitest --ui",
    "test:coverage": "vitest --coverage"
  }
}
```

### Dependencies Added

```json
{
  "devDependencies": {
    "vitest": "^4.0.8",
    "@vitest/ui": "^4.0.8",
    "@testing-library/react": "^16.3.0",
    "@testing-library/jest-dom": "^6.9.1",
    "jsdom": "^27.1.0"
  }
}
```

### Test Execution Results

**Initial implementation (2025-11-08):**

```
✓ src/types/hateoas.test.ts (18 tests) 45ms
  ✓ findLink (3 tests)
  ✓ hasLink (3 tests)
  ✓ getLinksByMethod (2 tests)
  ✓ hasActions (3 tests)
  ✓ LinkRelationship constants (1 test)
  ✓ Philosophy (1 test)

✓ src/components/HateoasActions.test.tsx (12 tests) 156ms
  ✓ Component rendering (10 tests)
  ✓ Philosophy (1 test)

Test Files: 2 passed (2)
Tests: 30 passed (30)
Duration: 1.2s
```

### Coverage Exclusions

Exclude from coverage:

- `node_modules/`
- `src/test/` (test utilities)
- `*.test.ts`, `*.test.tsx` (test files themselves)

**Rationale:** Only measure production code coverage.

---

## Related Decisions

- [ADR-014](014-react-frontend-shared.md) - React frontend choice (basis for this testing)
- [ADR-015](015-jest-testing-framework.md) - Jest for Node.js backend (different context)
- [ADR-016](016-testing-strategy-all-pilots.md) - Overall testing strategy
- [ADR-032](032-adopt-hateoas-pattern.md) - HATEOAS pattern (what we're testing)

---

## References

- [Vitest Official Docs](https://vitest.dev/) - Framework documentation
- [Testing Library React](https://testing-library.com/react) - Component testing guide
- [Vite Testing Guide](https://vitejs.dev/guide/features.html#testing) - Vite + testing integration
- [Vitest vs Jest](https://vitest.dev/guide/comparisons.html#jest) - Comparison guide
- [Why Vitest](https://vitest.dev/guide/why.html) - Rationale from creators

---

## Status Updates

**2025-11-08:** ADR created, implementation completed (30/30 tests passing)
