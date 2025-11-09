# ADR-014: React + Vite Frontend Framework

**Status:** Accepted

**Date:** 2024-11-25

**Deciders:** Frontend Lead, Tech Lead

**Technical Story:** Selecting a modern, component-based frontend framework for vacation request web interfaces

---

## Context

The vacation management system needs modern web interfaces for three user roles:

- **Workers**: Request individual days or full weeks of vacation
- **HR**: View allocations for specific days and departments
- **Admin**: View statistics, audit trail, detect duplicates and constraint violations

Forces at play:

- **User experience**: Modern, responsive UI expected by users
- **Developer productivity**: Framework with good tooling and ecosystem
- **Team capabilities**: Team familiar with JavaScript but not framework experts
- **Cross-pilot reuse**: Both piloto-NodeJs and piloto-Net need web frontends
- **Performance**: Fast initial load and responsive interactions
- **Maintainability**: Component-based architecture for long-term maintenance

Current frontend needs:

- **piloto-NodeJs**: Primary web UI (port 5173)
- **piloto-Net**: Alternative web UI alongside Blazor WebAssembly (port 5174)
- **Pilot-0**: No frontend (API only)

---

## Decision

Adopt React 18 with Vite as the build tool for web frontends in piloto-NodeJs and piloto-Net (alternative):

**Technology Stack:**

- **React 18**: Component library with hooks and functional components
- **Vite**: Lightning-fast build tool with HMR (Hot Module Replacement)
- **TypeScript**: Type safety for larger codebase (optional but recommended)
- **React Router**: Client-side routing for multi-page navigation
- **Fetch API**: HTTP client for backend API calls

**Project Structure:**

```
frontend/
├── src/
│   ├── components/       # Reusable UI components
│   ├── pages/            # Page-level components (Home, Worker, HR, Admin)
│   ├── services/         # API client wrappers
│   ├── types/            # TypeScript type definitions
│   └── App.tsx           # Main application component
├── public/               # Static assets
├── vite.config.ts        # Vite configuration
└── package.json
```

**Required Pages:**

1. **Home**: Landing page with feature description and navigation
2. **Worker**: Forms to request single day or full week
3. **HR**: Query allocations by day and department
4. **Admin**: View stats, duplicates, constraints, audit trail

**Deployment:**

- **piloto-NodeJs**: React app on port 5173 via Vite dev server (dev) or nginx (prod)
- **piloto-Net**: React app on port 5174 as alternative to Blazor (same nginx config)

**Shared Code Potential:**

- API client services can be shared across pilots (minor API URL differences)
- UI components can be reused (date pickers, forms, tables)
- Type definitions mirror backend DTOs

---

## Consequences

### Positive Consequences

- **Huge ecosystem**: npm has thousands of React components and libraries
- **Team productivity**: Declarative UI reduces boilerplate compared to vanilla JS
- **Hot reload**: Vite HMR provides instant feedback during development
- **Component reuse**: Build once, reuse across pilots with minor tweaks
- **Community support**: Massive community, tutorials, and Stack Overflow answers
- **Developer tools**: React DevTools for debugging component state
- **TypeScript integration**: Excellent type checking and IDE support

### Negative Consequences

- **Build step required**: Can't just open `index.html` (mitigated by Vite's speed)
- **JavaScript fatigue**: React ecosystem changes frequently (mitigated by LTS versions)
- **Bundle size**: React + dependencies add ~40KB gzipped (acceptable for modern web)
- **Learning curve**: Hooks and state management have learning curve (mitigated by good docs)

### Neutral Consequences

- **State management**: May need Redux/Zustand for complex state (not needed yet)
- **SEO**: Client-side rendering not ideal for SEO (not a concern for internal tools)

---

## Alternatives Considered

### Alternative 1: Vue.js 3

**Pros:**

- Easier learning curve than React (simpler syntax)
- Excellent documentation
- Single-file components (template + script + style)
- Smaller bundle size

**Cons:**

- Smaller ecosystem than React
- Less job market demand (team growth concern)
- Fewer reusable component libraries

**Why rejected:** React's larger ecosystem and team's existing JavaScript knowledge make it a better fit

### Alternative 2: Angular 17

**Pros:**

- Full-featured framework (routing, HTTP client, forms included)
- Strong TypeScript integration out of the box
- Opinionated structure (less decision fatigue)

**Cons:**

- Steeper learning curve (complex concepts like RxJS, dependency injection)
- Much larger bundle size (~60KB+ for Hello World)
- Verbose syntax compared to React/Vue
- Overkill for small-to-medium UIs

**Why rejected:** Too heavy and complex for this project's needs

### Alternative 3: Svelte/SvelteKit

**Pros:**

- No virtual DOM (compiles to vanilla JS)
- Smallest bundle sizes
- Simplest syntax (truly reactive)
- Fastest runtime performance

**Cons:**

- Smaller ecosystem (fewer libraries)
- Less mature than React/Vue
- Harder to find developers with Svelte experience
- Fewer enterprise adoptions

**Why rejected:** Too new and smaller ecosystem is a risk

### Alternative 4: Vanilla JavaScript (No Framework)

**Pros:**

- No build step needed
- No dependencies (smallest possible bundle)
- Full control over everything

**Cons:**

- Manual DOM manipulation (verbose and error-prone)
- No component reusability
- Hard to maintain as UI grows
- No developer tooling

**Why rejected:** Not productive for modern web development

---

## Implementation Notes

**piloto-NodeJs React Setup:**

```bash
cd piloto-NodeJs/frontend
npm install
npm run dev    # Development server on port 5173
npm run build  # Production build to dist/
```

**piloto-Net React Alternative:**

```bash
cd piloto-Net/frontend-react
npm install
npm run dev    # Development server on port 5174
npm run build  # Production build (nginx serves from dist/)
```

**API Client Example:**

```typescript
// services/vacationApi.ts
const API_BASE = import.meta.env.VITE_API_URL || 'http://localhost:3000';

export async function requestDay(employeeId: string, day: string, deptIdHex: string) {
  const response = await fetch(`${API_BASE}/requests/day`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ employeeId, day, deptIdHex })
  });
  if (!response.ok) throw new Error(await response.text());
  return response.json();
}
```

**Docker Configuration:**

```dockerfile
# Development (Vite dev server)
FROM node:20-alpine
WORKDIR /app
COPY package*.json ./
RUN npm install
COPY . .
CMD ["npm", "run", "dev", "--", "--host", "0.0.0.0"]

# Production (nginx serving static build)
FROM node:20-alpine AS build
WORKDIR /app
COPY package*.json ./
RUN npm ci
COPY . .
RUN npm run build

FROM nginx:alpine
COPY --from=build /app/dist /usr/share/nginx/html
COPY nginx.conf /etc/nginx/conf.d/default.conf
```

**Timeline:**

- Day 1: Set up Vite + React project structure
- Day 2-3: Implement Worker page (request day/week forms)
- Day 4: Implement HR page (query allocations)
- Day 5-6: Implement Admin page (stats, duplicates, constraints, audit)
- Day 7: Add routing, navigation, error handling
- Day 8: Dockerize and integrate with backend

**Dependencies:**

- [ADR-003](003-api-contract-design.md) - API contracts define frontend-backend interface
- [ADR-029](029-blazor-wasm-dotnet.md) - Blazor is preferred for piloto-Net, React is alternative

---

## Related Decisions

- [ADR-029](029-blazor-wasm-dotnet.md) - Blazor WebAssembly as preferred frontend for piloto-Net
- [ADR-003](003-api-contract-design.md) - API contract design for frontend-backend communication
- [ADR-004](004-3-tier-monolithic-architecture.md) - Frontend is presentation tier

---

## References

- [React Documentation](https://react.dev/)
- [Vite Documentation](https://vitejs.dev/)
- [React Router Documentation](https://reactrouter.com/)
- [Frontend README](../../piloto-NodeJs/frontend/README.md)
