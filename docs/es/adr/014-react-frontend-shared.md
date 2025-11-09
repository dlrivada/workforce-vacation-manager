# ADR-014: Framework Frontend React + Vite

**Estado:** Aceptado

**Fecha:** 2024-11-25

**Decisores:** Frontend Lead, Tech Lead

**Historia Técnica:** Seleccionar un framework frontend moderno basado en componentes para interfaces web de solicitud de vacaciones

---

## Contexto

El sistema de gestión de vacaciones necesita interfaces web modernas para tres roles de usuario:

- **Workers**: Solicitar días individuales o semanas completas de vacaciones
- **HR**: Ver asignaciones para días y departamentos específicos
- **Admin**: Ver estadísticas, auditoría, detectar duplicados y violaciones de restricciones

Fuerzas en juego:

- **Experiencia de usuario**: UI moderna y responsiva esperada por usuarios
- **Productividad del desarrollador**: Framework con buen tooling y ecosistema
- **Capacidades del equipo**: Equipo familiarizado con JavaScript pero no expertos en frameworks
- **Reutilización cross-piloto**: Tanto piloto-NodeJs como piloto-Net necesitan frontends web
- **Rendimiento**: Carga inicial rápida e interacciones responsivas
- **Mantenibilidad**: Arquitectura basada en componentes para mantenimiento a largo plazo

Necesidades actuales de frontend:

- **piloto-NodeJs**: UI web principal (puerto 5173)
- **piloto-Net**: UI web alternativa junto con Blazor WebAssembly (puerto 5174)
- **Pilot-0**: Sin frontend (solo API)

---

## Decisión

Adoptar React 18 con Vite como herramienta de build para frontends web en piloto-NodeJs y piloto-Net (alternativa):

**Stack Tecnológico:**

- **React 18**: Librería de componentes con hooks y componentes funcionales
- **Vite**: Herramienta de build ultrarrápida con HMR (Hot Module Replacement)
- **TypeScript**: Seguridad de tipos para codebase grande (opcional pero recomendado)
- **React Router**: Enrutamiento client-side para navegación multi-página
- **Fetch API**: Cliente HTTP para llamadas a API backend

**Estructura del Proyecto:**

```
frontend/
├── src/
│   ├── components/       # Componentes UI reutilizables
│   ├── pages/            # Componentes nivel página (Home, Worker, HR, Admin)
│   ├── services/         # Wrappers de cliente API
│   ├── types/            # Definiciones de tipos TypeScript
│   └── App.tsx           # Componente principal de aplicación
├── public/               # Assets estáticos
├── vite.config.ts        # Configuración de Vite
└── package.json
```

**Páginas Requeridas:**

1. **Home**: Landing page con descripción de características y navegación
2. **Worker**: Formularios para solicitar día individual o semana completa
3. **HR**: Consultar asignaciones por día y departamento
4. **Admin**: Ver stats, duplicados, restricciones, auditoría

**Deployment:**

- **piloto-NodeJs**: App React en puerto 5173 via servidor dev Vite (dev) o nginx (prod)
- **piloto-Net**: App React en puerto 5174 como alternativa a Blazor (misma config nginx)

**Potencial de Código Compartido:**

- Servicios de cliente API pueden compartirse entre pilotos (diferencias menores de URL API)
- Componentes UI pueden reutilizarse (date pickers, formularios, tablas)
- Definiciones de tipos reflejan DTOs del backend

---

## Consecuencias

### Consecuencias Positivas

- **Ecosistema enorme**: npm tiene miles de componentes y librerías React
- **Productividad del equipo**: UI declarativa reduce boilerplate comparado con JS vanilla
- **Hot reload**: HMR de Vite proporciona feedback instantáneo durante desarrollo
- **Reutilización de componentes**: Construir una vez, reutilizar entre pilotos con ajustes menores
- **Soporte de comunidad**: Comunidad masiva, tutoriales y respuestas en Stack Overflow
- **Developer tools**: React DevTools para debugging de estado de componentes
- **Integración con TypeScript**: Excelente verificación de tipos y soporte de IDE

### Consecuencias Negativas

- **Build step requerido**: No se puede simplemente abrir `index.html` (mitigado por velocidad de Vite)
- **JavaScript fatigue**: El ecosistema React cambia frecuentemente (mitigado por versiones LTS)
- **Tamaño de bundle**: React + dependencias añaden ~40KB gzipped (aceptable para web moderna)
- **Curva de aprendizaje**: Hooks y gestión de estado tienen curva de aprendizaje (mitigado por buena documentación)

### Consecuencias Neutrales

- **Gestión de estado**: Puede necesitar Redux/Zustand para estado complejo (no necesario aún)
- **SEO**: Rendering client-side no ideal para SEO (no es una preocupación para herramientas internas)

---

## Alternativas Consideradas

### Alternativa 1: Vue.js 3

**Pros:**

- Curva de aprendizaje más fácil que React (sintaxis más simple)
- Documentación excelente
- Componentes de archivo único (template + script + style)
- Tamaño de bundle menor

**Contras:**

- Ecosistema más pequeño que React
- Menor demanda en mercado laboral (preocupación por crecimiento del equipo)
- Menos librerías de componentes reutilizables

**Por qué se rechazó:** El ecosistema más grande de React y conocimiento existente de JavaScript del equipo lo hacen mejor opción

### Alternativa 2: Angular 17

**Pros:**

- Framework completo (enrutamiento, cliente HTTP, formularios incluidos)
- Fuerte integración con TypeScript desde el inicio
- Estructura opinada (menos fatiga de decisiones)

**Contras:**

- Curva de aprendizaje más pronunciada (conceptos complejos como RxJS, inyección de dependencias)
- Tamaño de bundle mucho mayor (~60KB+ para Hello World)
- Sintaxis verbosa comparada con React/Vue
- Excesivo para UIs pequeñas-medianas

**Por qué se rechazó:** Demasiado pesado y complejo para las necesidades de este proyecto

### Alternativa 3: Svelte/SvelteKit

**Pros:**

- Sin virtual DOM (compila a JS vanilla)
- Tamaños de bundle más pequeños
- Sintaxis más simple (verdaderamente reactiva)
- Rendimiento runtime más rápido

**Contras:**

- Ecosistema más pequeño (menos librerías)
- Menos maduro que React/Vue
- Más difícil encontrar desarrolladores con experiencia en Svelte
- Menos adopciones enterprise

**Por qué se rechazó:** Demasiado nuevo y ecosistema más pequeño es un riesgo

### Alternativa 4: JavaScript Vanilla (Sin Framework)

**Pros:**

- Sin build step necesario
- Sin dependencias (bundle más pequeño posible)
- Control total sobre todo

**Contras:**

- Manipulación manual del DOM (verbosa y propensa a errores)
- Sin reutilización de componentes
- Difícil de mantener a medida que crece la UI
- Sin developer tooling

**Por qué se rechazó:** No productivo para desarrollo web moderno

---

## Notas de Implementación

**Configuración React piloto-NodeJs:**

```bash
cd piloto-NodeJs/frontend
npm install
npm run dev    # Servidor de desarrollo en puerto 5173
npm run build  # Build de producción a dist/
```

**Alternativa React piloto-Net:**

```bash
cd piloto-Net/frontend-react
npm install
npm run dev    # Servidor de desarrollo en puerto 5174
npm run build  # Build de producción (nginx sirve desde dist/)
```

**Ejemplo de Cliente API:**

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

**Configuración Docker:**

```dockerfile
# Development (servidor dev Vite)
FROM node:20-alpine
WORKDIR /app
COPY package*.json ./
RUN npm install
COPY . .
CMD ["npm", "run", "dev", "--", "--host", "0.0.0.0"]

# Production (nginx sirviendo build estático)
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

**Cronograma:**

- Día 1: Configurar estructura de proyecto Vite + React
- Día 2-3: Implementar página Worker (formularios solicitud día/semana)
- Día 4: Implementar página HR (consultar asignaciones)
- Día 5-6: Implementar página Admin (stats, duplicados, restricciones, auditoría)
- Día 7: Añadir enrutamiento, navegación, manejo de errores
- Día 8: Dockerizar e integrar con backend

**Dependencias:**

- [ADR-003](003-api-contract-design.md) - Los contratos API definen interfaz frontend-backend
- [ADR-029](029-blazor-wasm-dotnet.md) - Blazor es preferido para piloto-Net, React es alternativa

---

## Decisiones Relacionadas

- [ADR-029](029-blazor-wasm-dotnet.md) - Blazor WebAssembly como frontend preferido para piloto-Net
- [ADR-003](003-api-contract-design.md) - Diseño de contrato API para comunicación frontend-backend
- [ADR-004](004-3-tier-monolithic-architecture.md) - Frontend es la capa de presentación

---

## Referencias

- [Documentación de React](https://react.dev/)
- [Documentación de Vite](https://vitejs.dev/)
- [Documentación de React Router](https://reactrouter.com/)
- [README de Frontend](../../piloto-NodeJs/frontend/README.md)
