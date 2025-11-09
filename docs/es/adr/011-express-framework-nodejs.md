# ADR-011: Framework Express para Pilotos Node.js

**Estado:** Aceptado

**Fecha:** 2024-09-05

**Decisores:** Equipo de arquitectura

**Historia Técnica:** Selección de framework web para implementaciones Node.js (Pilot-0 y piloto-NodeJs)

---

## Contexto

Ambas implementaciones Node.js (Pilot-0 y piloto-NodeJs) requieren un framework web para:

- Manejar enrutamiento HTTP y middleware
- Parsear cuerpos de petición (JSON)
- Gestionar CORS para integración con frontend
- Proporcionar infraestructura de manejo de errores
- Exponer métricas para scraping de Prometheus
- Soportar endpoints de health check

Requisitos:

- Ligero y flexible (no opinionado)
- Ecosistema maduro con middleware extenso
- Buen rendimiento para APIs REST
- Compatible con JavaScript (Pilot-0) y TypeScript (piloto-NodeJs)
- Fácil integración con stack de observabilidad (Prometheus, OpenTelemetry)

El framework no debería imponer patrones arquitectónicos pesados (como decoradores/módulos de NestJS), ya que:

- Pilot-0 prioriza simplicidad para prototipado rápido
- piloto-NodeJs usa patrón CQRS explícito, no arquitectura dirigida por framework

---

## Decisión

Usar **Express.js 4.x** como framework web para ambos pilotos Node.js:

- **Versión:** Express 4.18+ (release estable probado)
- **Stack de Middleware:**
  - `express.json()` para parseo de cuerpo
  - `cors()` para peticiones cross-origin
  - `helmet()` para headers de seguridad
  - middleware `prom-client` para métricas
- **Enrutamiento:** Definiciones de ruta explícitas en módulos de endpoint
- **Manejo de Errores:** Middleware de error centralizado

```javascript
// Ejemplo de configuración Express
import express from 'express';
import cors from 'cors';
import helmet from 'helmet';
import { register } from 'prom-client';

const app = express();

// Middleware
app.use(helmet());
app.use(cors());
app.use(express.json());

// Rutas
app.post('/requests/day', allocateDayHandler);
app.post('/requests/week', allocateWeekHandler);
app.get('/admin/stats', adminStatsHandler);

// Observabilidad
app.get('/metrics', async (req, res) => {
  res.set('Content-Type', register.contentType);
  res.end(await register.metrics());
});

app.get('/health', (req, res) => res.json({ status: 'ok' }));

// Manejo de errores
app.use((err, req, res, next) => {
  console.error(err);
  res.status(500).json({ error: 'Internal server error' });
});

app.listen(3000);
```

---

## Consecuencias

### Consecuencias Positivas

- **Simplicidad**: Abstracción mínima, cercano al módulo http de Node.js
- **Flexibilidad**: Sin arquitectura forzada, funciona con cualquier patrón (CQRS, por capas, etc.)
- **Ecosistema Enorme**: 14k+ paquetes de middleware en npm
- **Probado en Batalla**: Usado por millones, maduro y estable (v4 desde 2014)
- **Rendimiento**: Ligero, ~10k req/s en un solo núcleo para rutas simples
- **Documentación**: Guías extensas y recursos de comunidad

### Consecuencias Negativas

- **Sin Baterías Incluidas**: Debe conectar validación, DI, manejo de errores manualmente
- **Boilerplate**: Más código de configuración comparado con frameworks opinionados (NestJS, Fastify)
- **Sin Validación Incorporada**: Requiere biblioteca separada (joi, zod, express-validator)
- **Manejo de Errores Asíncronos**: Requiere `try-catch` explícito o utilidades wrapper
- **Sin Soporte Nativo TypeScript**: Funciona con TypeScript pero los tipos vienen de `@types/express`

### Consecuencias Neutrales

- **Inversión de Aprendizaje**: Simple de aprender, pero dominar composición de middleware toma tiempo
- **Convención Sobre Configuración**: Requiere disciplina del equipo para mantener patrones consistentes
- **Ruta de Migración**: Puede evolucionar hacia Fastify (compatible drop-in) si el rendimiento se vuelve crítico

---

## Alternativas Consideradas

### Alternativa 1: Fastify

**Ventajas:**

- 2-3x más rápido que Express en benchmarks
- Validación basada en esquema incorporada (JSON Schema)
- Mejor soporte TypeScript
- Diseño moderno async/await primero
- Menor sobrecarga por petición

**Desventajas:**

- Ecosistema más pequeño que Express
- Modelo de middleware diferente (no compatible con Express)
- Menos familiaridad del equipo
- Más opinionado sobre validación

**Por qué se rechazó:** La madurez y ecosistema de Express superan las ganancias de rendimiento de Fastify para este proyecto. La asignación de vacaciones no es lo suficientemente crítica en latencia para justificar la curva de aprendizaje. Fastify vale la pena considerar para futuras APIs de alto rendimiento.

### Alternativa 2: NestJS

**Ventajas:**

- Framework completo (baterías incluidas)
- Inyección de dependencias incorporada
- Enrutamiento basado en decoradores (como Spring Boot)
- Diseño TypeScript-first
- Excelentes herramientas CLI

**Desventajas:**

- Capa de abstracción pesada (curva de aprendizaje)
- Fuerza arquitectura específica (módulos, proveedores, controladores)
- Excesivo para APIs REST simples
- Desarrollo más lento para prototipos
- Más complejo entender flujo de control

**Por qué se rechazó:** La arquitectura opinionada de NestJS entra en conflicto con el patrón CQRS explícito usado en piloto-NodeJs. Para Pilot-0, NestJS es demasiado pesado para prototipado rápido. El framework oscurecería decisiones arquitectónicas que queremos demostrar explícitamente.

### Alternativa 3: Koa

**Ventajas:**

- De los creadores de Express (evolución de Express)
- Async/await nativo (sin callbacks)
- Composición de middleware más limpia (objeto context)
- Huella core más pequeña

**Desventajas:**

- Ecosistema más pequeño que Express
- Selección de middleware menos madura
- Equipo no familiarizado con patrón `ctx`
- Migración desde Express requiere aprendizaje

**Por qué se rechazó:** Los beneficios de Koa son marginales comparados con Express para este proyecto. El ecosistema más grande y familiaridad del equipo con Express lo hacen la elección más segura. Las ventajas de Koa (async/await, context) se pueden lograr con Express + patrones modernos.

---

## Notas de Implementación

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

  // Registro de endpoint explícito
  VacationEndpoints.register(app);
  AdminEndpoints.register(app);

  return app;
}
```

### Paquetes de Middleware Clave

- `helmet@7.x` - Headers de seguridad
- `cors@2.x` - Manejo CORS
- `express-async-errors@3.x` - Captura automática de errores async
- `prom-client@14.x` - Métricas Prometheus
- `express-rate-limit@6.x` - Limitación de tasa (opcional)

**Cronología:**

- 2024-09-01: Express elegido para Pilot-0
- 2024-11-15: Decisión codificada después de que piloto-NodeJs comienza
- 2024-12-01: Ambos pilotos usando Express exitosamente
- 2025-01-15: Patrones Express documentados en ADR

---

## Decisiones Relacionadas

- [ADR-020](020-nodejs-platform-pilot0.md) - Elección de plataforma Node.js para Pilot-0
- [ADR-011](011-typescript-nodejs-pilot.md) - TypeScript en piloto-NodeJs, JavaScript en Pilot-0
- [ADR-024](024-minimal-apis-dotnet.md) - Contrasta con enfoque .NET Minimal APIs
- [ADR-015](015-adopt-cqrs-pattern.md) - Patrón CQRS en capas sobre Express

---

## Referencias

- [Express.js Official Guide](https://expressjs.com/en/guide/routing.html)
- [Express Best Practices](https://expressjs.com/en/advanced/best-practice-performance.html)
- [Fastify vs Express Comparison](https://github.com/fastify/benchmarks)
- [Express TypeScript Guide](https://blog.logrocket.com/how-to-set-up-node-typescript-express/)
- [Express Error Handling](https://expressjs.com/en/guide/error-handling.html)
