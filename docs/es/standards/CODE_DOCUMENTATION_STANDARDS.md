# Estándares de Documentación de Código

Este documento define los estándares de documentación para el código del sistema de asignación de vacaciones (versión en español).

---

## Principios Fundamentales

### 1) Por qué, no qué

Los comentarios deben explicar POR QUÉ el código hace algo, no QUÉ hace. El código muestra el "qué".

❌ Malo:
```typescript
// Establecer estado a ALLOCATED
slot.status = SlotStatus.ALLOCATED;
```

✅ Bueno:
```typescript
// Prevenir que solicitudes concurrentes tomen el mismo slot
slot.status = SlotStatus.ALLOCATED;
```

### 2) Claridad y brevedad

Prefiere comentarios cortos y claros. Evita repetir lo que ya dice el código. Usa terminología precisa (transacción, lock, idempotencia, consistencia).

### 3) Amigable para juniors

Asume que quien lee es un desarrollador junior. Explica conceptos y trade-offs no obvios.

```typescript
// FOR UPDATE SKIP LOCKED previene condiciones de carrera al:
// 1) Bloquear la fila hasta que termine la transacción
// 2) Saltar filas bloqueadas por otras transacciones
```

---

## Tipos de Documentación

### A) Docs de API pública (JSDoc/TS y XML C#)

Ejemplo TypeScript:
```typescript
/**
 * Asigna un día de vacaciones a un empleado.
 * La operación es atómica y maneja concurrencia de forma segura.
 *
 * @param request Solicitud con período, departamento, empleado y día
 * @returns Resultado indicando éxito o día completo
 * @throws No lanza — los errores se devuelven como códigos de estado
 */
export async function allocateDay(request: AllocateDayRequest): Promise<AllocateDayResult> {}
```

Ejemplo C#:
```csharp
/// <summary>
/// Asigna un día de vacaciones a un empleado.
/// La operación es atómica y maneja concurrencia de forma segura.
/// </summary>
/// <param name="request">Solicitud con período, departamento, empleado y día</param>
/// <param name="idempotencyKey">Clave opcional para evitar duplicados</param>
/// <returns>Resultado indicando éxito o sin slots disponibles</returns>
public async Task<AllocationResult> AllocateDayAsync(DayRequest request, string? idempotencyKey = null)
```

### B) Comentarios en línea

Úsalos con moderación para lógica compleja o no obvia:
- Mecanismos de concurrencia
- Límites de transacción
- Reglas de negocio
- Optimizaciones de rendimiento
- Consideraciones de seguridad

Evítalos para:
- Asignaciones obvias
- Flujo de control simple
- Boilerplate de framework

### C) Comentarios de bloque

Explica algoritmos, lógica de negocio compleja o patrones arquitectónicos.

```typescript
/*
 * La asignación de semana usa un patrón en dos fases:
 * Fase 1: Marcar 7 días como HELD con timeout
 * Fase 2: Convertir todos a ALLOCATED atómicamente
 * Si falla la Fase 1, los HELD expiran automáticamente
 */
```

---

## Secciones Críticas a Documentar

- Estrategia de bloqueo de base de datos (FOR UPDATE, SKIP LOCKED)
- Límites de transacción y reintentos
- Reglas de negocio y supuestos
- Trade-offs de rendimiento (índices, caché)
- Manejo de errores e idempotencia

---

## Ejemplos de este Repo

Gestión de transacciones:
```typescript
// Inicia una transacción — todo cambia junto o se revierte
const queryRunner = AppDataSource.createQueryRunner();
await queryRunner.connect();
await queryRunner.startTransaction();
```

Idempotencia:
```typescript
// Evita procesar duplicados en reintentos del cliente
if (request.idemKey) {
  const existing = await idemRepository.findOne({ where: { scope: "alloc-day", key: request.idemKey } });
  if (existing?.responseJson) return existing.responseJson;
}
```

Bloqueo de base de datos (C#):
```csharp
// FOR UPDATE SKIP LOCKED previene condiciones de carrera entre solicitudes concurrentes
var slotId = await connection.QueryFirstOrDefaultAsync<long?>(@"
  SELECT id FROM day_slots
  WHERE period_id = @periodId AND dept_id = @deptId AND day = @day
    AND status = 'AVAILABLE'
  ORDER BY slot_no
  LIMIT 1
  FOR UPDATE SKIP LOCKED",
  new { periodId, deptId, day },
  transaction);
```

Regla de negocio:
```typescript
// Máximo 3 empleados pueden tomar vacaciones el mismo día
const SLOTS_PER_DAY = 3;
```

---

## Lista de Mantenimiento

- [ ] Los comentarios explican el POR QUÉ
- [ ] Se actualizan junto con el código
- [ ] Comprensibles para juniors
- [ ] Secciones críticas documentadas
- [ ] APIs públicas con JSDoc/XML
