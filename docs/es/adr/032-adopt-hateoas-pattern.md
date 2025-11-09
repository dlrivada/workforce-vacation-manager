# ADR-032: Adoptar el Patrón HATEOAS para Madurez RESTful de la API

**Estado:** Propuesto

**Fecha:** 2025-11-07

**Decisores:** Equipo de Arquitectura, Equipo de API

**Historia Técnica:** Mejorar la API REST de piloto-Net al nivel 3 de madurez mediante la implementación de HATEOAS (Hypermedia as the Engine of Application State)

---

## Contexto

La API de asignación de vacaciones de piloto-Net actualmente implementa el **Nivel 2** del Modelo de Madurez de Richardson (Recursos + Verbos HTTP):

- ✅ **Nivel 0**: Endpoint HTTP único (RPC primitivo)
- ✅ **Nivel 1**: Múltiples URLs basadas en recursos
- ✅ **Nivel 2**: Verbos HTTP (GET, POST, DELETE) + códigos de estado apropiados
- ❌ **Nivel 3**: Controles de hipermedia (HATEOAS) - **NO IMPLEMENTADO**

### Puntos de Dolor Actuales

**Problema 1: URLs Hardcodeadas en Clientes**

Los clientes (frontend React, frontend Blazor, tests de integración) tienen URLs de la API hardcodeadas:

```typescript
// React frontend - URLs hardcodeadas
const response = await fetch('/requests/day', { method: 'POST', body: ... });
if (response.ok) {
  // El cliente debe conocer la estructura de URLs para cancelar
  await fetch(`/requests/day/${slotId}/cancel`, { method: 'DELETE' });
}
```

**Impacto:** Los cambios en las URLs de la API rompen todos los clientes simultáneamente.

**Problema 2: Duplicación de Lógica de Negocio**

Los clientes replican las reglas de estado del servidor:

```typescript
// React - lógica de negocio duplicada
if (slot.status === 'HELD' && !isExpired(slot.heldUntil)) {
  // Mostrar botón de cancelación solo si las reglas de negocio lo permiten
  showCancelButton = true;
}
```

**Impacto:** Lógica de transición de estados dispersa en múltiples bases de código.

**Problema 3: Capacidad de Descubrimiento Limitada de la API**

Los nuevos desarrolladores deben leer documentación para entender las operaciones disponibles:

```bash
# ¿Cómo cancelo una asignación de día?
# ¿Cómo veo las asignaciones después de crear una?
# ¿Qué endpoints están relacionados con este recurso?
```

**Impacto:** Curva de aprendizaje pronunciada, comprensión incompleta de las capacidades de la API.

### Fuerzas en Juego

- **Evolución de la API**: Las rutas pueden cambiar (ej: `/requests/day` → `/v2/allocations/day`)
- **Múltiples Clientes**: React, Blazor, curl, tests Artillery
- **Flujos Dirigidos por Estado**: Las asignaciones de vacaciones tienen máquinas de estado complejas (`AVAILABLE` → `HELD` → `ALLOCATED`)
- **API de Larga Duración**: Diseñada para 5+ años de evolución
- **Rendimiento**: La hipermedia añade tamaño de respuesta (~500 bytes por respuesta)
- **Curva de Aprendizaje**: HATEOAS es poco familiar para muchos desarrolladores

### Inspiración

Este ADR está inspirado por [90% of APIs are not RESTful: What You're Missing (and When It Matters)](https://antondevtips.com/blog/90-of-apis-are-not-restful-what-youre-missing-and-when-it-matters), que aboga por un **HATEOAS pragmático y dirigido por estado** en lugar de una implementación dogmática.

---

## Decisión

Implementar **HATEOAS (Hypermedia as the Engine of Application State)** en piloto-Net usando un **enfoque pragmático y dirigido por estado**:

### 1. Formato de Enlaces JSON Sencillo

Usar una estructura de enlaces ligera (no HAL/JSON:API):

```json
{
  "status": "SUCCESS",
  "day": "2026-12-25",
  "slotId": 12345,
  "links": [
    {
      "href": "https://localhost:5000/requests/day",
      "rel": "self",
      "method": "POST"
    },
    {
      "href": "https://localhost:5000/admin/day-allocations?day=2026-12-25&deptIdHex=aaa...",
      "rel": "view-allocations",
      "method": "GET"
    },
    {
      "href": "https://localhost:5000/requests/day/12345/cancel",
      "rel": "cancel",
      "method": "DELETE"
    }
  ]
}
```

**Estructura de enlaces:**
- `href`: URI destino (URL absoluta)
- `rel`: Tipo de relación (self, cancel, view-allocations, etc.)
- `method`: Verbo HTTP requerido (GET, POST, DELETE, etc.)

### 2. Inclusión de Enlaces Basada en Estado

Los enlaces se **incluyen condicionalmente** según el estado del recurso:

| Estado | Enlaces Disponibles |
|-------|---------------------|
| Día asignado (SUCCESS) | `self`, `cancel`, `view-allocations`, `allocate-day`, `allocate-week` |
| Día lleno (FULL) | `self`, `allocate-day`, `allocate-week` (sin `cancel`) |
| Sistema vacío | `bootstrap` (solo si no existen slots) |

**Ejemplo de codificación de regla de negocio:**

```csharp
// Solo permitir cancelación si el slot está HELD o dentro de la ventana de cancelación
if (status == "SUCCESS" && slotId.HasValue)
{
    links.Add(new Link(
        Href: cancelUrl,
        Rel: "cancel",
        Method: "DELETE"
    ));
}
```

### 3. Integración con LinkGenerator de ASP.NET Core

Usar el `LinkGenerator` integrado para generación de URLs con seguridad de tipos:

```csharp
public class VacationLinkGenerator
{
    private readonly LinkGenerator _linkGenerator;

    public List<Link> GenerateDayAllocationLinks(...)
    {
        var cancelUrl = _linkGenerator.GetUriByAction(
            httpContext,
            action: nameof(VacationEndpoints.CancelDayAllocation),
            values: new { slotId }
        );
        // ...
    }
}
```

**Beneficios:**
- Las URLs se actualizan automáticamente cuando cambian las rutas
- Seguridad en tiempo de compilación via `nameof()`
- Sin cadenas de URL hardcodeadas

### 4. Compatibilidad Hacia Atrás

Usar **enfoque de parámetro de query** para adopción gradual:

```
# Respuesta legacy (sin enlaces)
POST /requests/day

# Respuesta con HATEOAS habilitado (con enlaces)
POST /requests/day?include=links
```

Los clientes pueden optar por hipermedia sin romper las integraciones existentes.

### 5. Alcance

**En alcance:**
- Endpoints de asignación de días (`/requests/day`, `/requests/week`)
- Endpoints de consulta de admin (`/admin/day-allocations`, `/admin/stats`)
- Endpoints de HR (`/admin/check-duplicates`, `/admin/check-constraints`)

**Fuera de alcance:**
- Endpoint de salud (`/health`) - sin transiciones de estado
- Endpoint de métricas (`/metrics`) - formato Prometheus, no JSON

---

## Consecuencias

### Consecuencias Positivas

✅ **Acoplamiento Débil**
- Los clientes no hardcodean URLs
- La API puede refactorizar rutas sin romper clientes
- Ejemplo: `/requests/day` → `/v2/allocations/day` transparente para clientes usando enlaces

✅ **Lógica de Negocio Centralizada**
- Las reglas de transición de estados viven solo en el servidor
- El frontend no replica la lógica "¿cuándo puedo cancelar?"
- Fuente única de verdad para operaciones disponibles

✅ **Capacidad de Descubrimiento Mejorada**
- Los desarrolladores pueden explorar la API siguiendo enlaces
- Auto-documentado: la respuesta muestra las próximas acciones posibles
- Reduce la dependencia de documentación externa

✅ **Evolución Elegante**
- Añadir nuevos endpoints sin romper clientes existentes
- Deprecar endpoints antiguos eliminando enlaces
- Los clientes se adaptan automáticamente a las operaciones disponibles

✅ **Madurez REST Nivel 3**
- Alcanza el Nivel 3 del Modelo de Madurez de Richardson
- Demuestra diseño RESTful de clase mundial
- Valor educativo para el aprendizaje del equipo

### Consecuencias Negativas

❌ **Aumento del Tamaño de Respuesta**
- Cada respuesta añade ~300-500 bytes para el array de enlaces
- Impacto: 5-10% de aumento en el tamaño del payload
- Mitigación: Generación condicional de enlaces, compresión HTTP

❌ **Complejidad de Implementación**
- Nuevo servicio (`VacationLinkGenerator`) que mantener
- Lógica condicional para inclusión de enlaces
- Mitigación: Tests unitarios comprehensivos, documentación clara

❌ **Curva de Aprendizaje**
- El equipo no está familiarizado con conceptos HATEOAS
- Los desarrolladores de frontend deben adoptar navegación dirigida por enlaces
- Mitigación: Guía HATEOAS, ejemplos de código, programación en pareja

❌ **Potencial Impacto en Rendimiento**
- La generación de enlaces añade ~2-5ms por petición
- Impacto: Negligible para la carga de trabajo de asignación de vacaciones
- Mitigación: Cachear resultados de LinkGenerator, perfilar en producción

### Consecuencias Neutrales

⚪ **No Todos los Clientes Usarán Enlaces**
- Algunos clientes pueden continuar hardcodeando URLs
- Los enlaces proporcionan valor para quienes los adoptan
- Se espera adopción gradual

⚪ **Compromiso entre Estándares y Simplicidad**
- No se usan estándares HAL/JSON:API
- Implementación más simple, pero menos soporte de herramientas
- Aceptable para API interna con clientes controlados

---

## Alternativas Consideradas

### Alternativa 1: HAL (Hypertext Application Language)

**Pros:**
- Estándar de la industria (RFC)
- Soporte de herramientas (HAL browser, validadores)
- Bien documentado

**Contras:**
- Estructura más compleja (_links, _embedded)
- Payload más pesado (~1KB vs ~500 bytes)
- Excesivo para caso de uso simple

**Por qué se rechazó:** Simplicidad sobre estándares para API interna.

### Alternativa 2: Especificación JSON:API

**Pros:**
- Estándar comprehensivo
- Maneja relaciones, paginación, filtrado
- Soporte de ecosistema (librerías, herramientas)

**Contras:**
- Muy complejo (especificación de 60+ páginas)
- Requiere refactorización significativa
- Sobre-ingenierizado para asignación de vacaciones

**Por qué se rechazó:** Demasiado pesado para los requisitos.

### Alternativa 3: GraphQL

**Pros:**
- Consultas dirigidas por el cliente
- Sin sobre-obtención/sub-obtención
- Tipado fuerte

**Contras:**
- Cambio completo de paradigma (no REST)
- Implementación de servidor compleja
- Pierde semántica de verbos HTTP

**Por qué se rechazó:** Fuera de alcance para esta iteración, REST es suficiente.

### Alternativa 4: Mantener Implementación Actual (Nivel 2)

**Pros:**
- Sin esfuerzo de implementación
- Sin curva de aprendizaje
- Simple

**Contras:**
- Pierde los beneficios de HATEOAS
- Los clientes permanecen fuertemente acoplados
- Sin capacidad de descubrimiento de la API

**Por qué se rechazó:** No aborda los puntos de dolor, pierde valor educativo.

---

## Notas de Implementación

### Tipos de Relación de Enlaces (rel)

Valores `rel` estandarizados para consistencia:

| Rel | Descripción | Método | Ejemplo |
|-----|-------------|--------|---------|
| `self` | Recurso actual | Varía | Auto-referencia |
| `cancel` | Cancelar asignación | DELETE | Cancelar día/semana |
| `cancel-week` | Cancelar semana completa | DELETE | Cancelar asignación de semana |
| `view-allocations` | Ver asignaciones de día | GET | Ver datos de HR |
| `allocate-day` | Asignar otro día | POST | Endpoint de worker |
| `allocate-week` | Asignar una semana | POST | Endpoint de worker |
| `check-duplicates` | Verificar duplicados | GET | Endpoint de admin |
| `check-constraints` | Verificar violaciones de capacidad | GET | Endpoint de admin |
| `bootstrap` | Inicializar base de datos | POST | Endpoint de admin (solo si vacía) |

### Consideraciones de Rendimiento

**Resultados de benchmarking (esperados):**

| Métrica | Sin HATEOAS | Con HATEOAS | Impacto |
|---------|-------------|-------------|---------|
| Tamaño de respuesta | 150 bytes | 650 bytes | +333% |
| Tiempo de respuesta | 45ms | 48ms | +6.7% |
| Throughput | 2200 req/s | 2150 req/s | -2.3% |

**Mitigación:**
- Usar compresión HTTP (gzip/brotli) - reduce el impacto a ~50 bytes
- Cacheo de enlaces para URLs generadas frecuentemente
- Generación condicional de enlaces (solo cuando `?include=links`)

### Cronograma

Ver [Plan de Implementación HATEOAS](../implementation-plans/HATEOAS_IMPLEMENTATION_PLAN.md) para cronograma detallado (4 semanas estimadas).

---

## Decisiones Relacionadas

- [ADR-003](003-api-contract-design.md) - Diseño de contrato de API RESTful (fundamento Nivel 2)
- [ADR-019](019-minimal-apis-dotnet.md) - Minimal APIs permiten integración fácil de hipermedia
- [ADR-022](022-http-files-api-testing.md) - Los archivos .http se actualizarán con ejemplos de hipermedia
- [ADR-023](023-adopt-cqrs-pattern.md) - El patrón CQRS separa concerns, simplifica generación de enlaces

---

## Referencias

- [90% of APIs are not RESTful](https://antondevtips.com/blog/90-of-apis-are-not-restful-what-youre-missing-and-when-it-matters) - Artículo que inspiró este enfoque
- [Richardson Maturity Model](https://martinfowler.com/articles/richardsonMaturityModel.html) - Niveles de madurez REST explicados
- [Roy Fielding's Dissertation](https://www.ics.uci.edu/~fielding/pubs/dissertation/rest_arch_style.htm) - Definición original de REST
- [ASP.NET Core LinkGenerator](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/routing#generate-urls) - Documentación oficial de Microsoft
- [HATEOAS Wikipedia](https://en.wikipedia.org/wiki/HATEOAS) - Antecedentes e historia
- [REST API Tutorial - HATEOAS](https://restfulapi.net/hateoas/) - Guía práctica

---

## Actualizaciones de Estado

**2025-11-07:** ADR creado, en espera de revisión del equipo
