# Casos de Uso de RRHH - Sistema de Asignación de Vacaciones

**Rol de Usuario:** Recursos Humanos / Gerente de RRHH
**Objetivo Principal:** Investigar la integridad de las asignaciones y resolver disputas de empleados
**Sistema:** API de Asignación de Vacaciones + Base de Datos

---

## Resumen de Casos de Uso

```mermaid
graph TD
    A[Gerente de RRHH] --> B[Investigar Integridad de Asignación]
    A --> C[Resolver Disputa de Empleado]
    A --> D[Revisión de Pista de Auditoría]
    A --> E[Verificación de Salud del Sistema]

    B --> F[Consultar Asignaciones por Día]
    B --> G[Verificar Restricciones]
    B --> H[Verificar Duplicados]

    C --> I[Revisar Reclamos de Empleados]
    C --> J[Examinar Registros de Auditoría]
    C --> K[Proporcionar Evidencia]

    D --> L[Seguimiento de ID de Correlación]
    D --> M[Reconstrucción de Línea de Tiempo]

    style F fill:#9cf,stroke:#333,stroke-width:2px
    style J fill:#9cf,stroke:#333,stroke-width:2px
    style L fill:#9cf,stroke:#333,stroke-width:2px
```

---

## Endpoints de API Admin/HR

Todos los pilotos ahora incluyen endpoints dedicados admin/HR para investigación y verificación de integridad:

- **GET `/admin/day-allocations`** - Ver todas las asignaciones para un día específico
- **GET `/admin/check-duplicates`** - Encontrar empleados con múltiples slots en el mismo día
- **GET `/admin/audit-trail`** - Consultar eventos de auditoría con opciones de filtrado
- **GET `/admin/check-constraints`** - Encontrar días que violan el límite de 3 slots
- **GET `/admin/stats`** - Estadísticas del sistema (utilización, conteo de eventos de auditoría)

Estos endpoints proporcionan una interfaz REST API para las consultas mostradas en los casos de uso a continuación.

---

## UC-HR01: Investigar Integridad de Asignación Diaria

### Descripción
El gerente de RRHH investiga si las asignaciones de vacaciones para un día y departamento específicos son correctas y justas, asegurando que no ocurrió manipulación o errores del sistema.

### Actores
- **Principal:** Gerente de RRHH
- **Sistema:** Base de datos (consultas de solo lectura)

### Escenario
**Queja del Empleado:**
"Intenté reservar el 25 de diciembre a las 8:05 AM durante la ventana de apertura, pero el sistema dijo que estaba lleno. Sin embargo, mi colega afirma que obtuvo un cupo a las 8:10 AM. Esto parece injusto - ¡los cupos deberían haberse agotado para entonces!"

### Pasos de Investigación

```mermaid
sequenceDiagram
    participant HR as Gerente de RRHH
    participant DB as Base de Datos
    participant Audit as Eventos de Auditoría

    Note over HR: Empleado reporta sospecha de manipulación

    HR->>DB: Consulta: Mostrar todas las asignaciones del 25 dic
    DB-->>HR: 3 cupos asignados (EMP001, EMP002, EMP003)

    HR->>DB: Consulta: ¿Cuándo fueron asignados?
    DB-->>HR: EMP001: 08:00:01<br/>EMP002: 08:00:03<br/>EMP003: 08:00:05

    HR->>Audit: Consulta: Mostrar todos los intentos del 25 dic
    Audit-->>HR: 1,247 intentos totales<br/>3 ÉXITO (08:00:01-05)<br/>1,244 CONFLICTO (08:00:06+)

    HR->>Audit: Consulta: Verificar solicitud específica del empleado
    Audit-->>HR: Solicitud del empleado: 08:05:23<br/>Resultado: CONFLICTO<br/>Razón: Todos los cupos asignados

    Note over HR: Evidencia muestra que el sistema<br/>funcionó correctamente<br/>Cupos llenos en primeros 5 segundos
```

### Consulta 1: Ver Todas las Asignaciones para un Día Específico

```sql
-- Show all allocated slots for December 25, 2025 in Marketing department
SELECT
    day,
    slot_no,
    employee_id,
    status,
    created_at,
    updated_at
FROM day_slots
WHERE day = '2025-12-25'
  AND dept_id = 'bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb'  -- Marketing dept
  AND status = 'ALLOCATED'
ORDER BY created_at ASC;
```

**Resultado Esperado:**
```
day         | slot_no | employee_id | status    | created_at
------------|---------|-------------|-----------|----------------------------
2025-12-25  | 1       | EMP001      | ALLOCATED | 2025-10-01 08:00:01.234567
2025-12-25  | 2       | EMP002      | ALLOCATED | 2025-10-01 08:00:03.456789
2025-12-25  | 3       | EMP003      | ALLOCATED | 2025-10-01 08:00:05.123456
```

**Análisis:**
- ✅ Exactamente 3 cupos asignados (restricción aplicada)
- ✅ Todos asignados en los primeros 5 segundos de la ventana de apertura
- ✅ Marcas de tiempo muestran asignación secuencial (sin condiciones de carrera)
- ✅ Sin empleados duplicados (cada uno tiene máximo 1 cupo por día)

---

### Consulta 2: Verificar que No Hay Duplicados o Violaciones de Restricciones

```sql
-- Check for duplicate employee allocations (should return 0 rows)
SELECT
    employee_id,
    day,
    COUNT(*) as slot_count
FROM day_slots
WHERE status = 'ALLOCATED'
  AND day = '2025-12-25'
  AND dept_id = 'bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb'
GROUP BY employee_id, day
HAVING COUNT(*) > 1;
```

**Resultado Esperado:**
```
(0 rows)  ✅ No se encontraron duplicados
```

---

### Consulta 3: Verificar que No Hay Más de 3 Cupos por Día

```sql
-- Verify max 3 slots per day constraint (should return 0 rows)
SELECT
    day,
    dept_id,
    COUNT(*) as allocated_slots
FROM day_slots
WHERE status = 'ALLOCATED'
  AND day = '2025-12-25'
GROUP BY day, dept_id
HAVING COUNT(*) > 3;
```

**Resultado Esperado:**
```
(0 rows)  ✅ Restricción aplicada
```

---

### Consulta 4: Examinar Pista de Auditoría para un Día Específico

```sql
-- Show all allocation attempts for December 25 (success and failures)
SELECT
    correlation_id,
    event_type,
    employee_id,
    result,
    created_at,
    details->>'slotNo' as slot_no
FROM audit_events
WHERE details->>'day' = '2025-12-25'
  AND details->>'deptId' = 'bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb'
  AND event_type = 'DAY_ALLOCATION_ATTEMPT'
ORDER BY created_at ASC
LIMIT 20;
```

**Resultado Esperado:**
```
correlation_id | employee_id | result   | created_at              | slot_no
---------------|-------------|----------|-------------------------|--------
corr-001       | EMP001      | SUCCESS  | 2025-10-01 08:00:01.234 | 1
corr-002       | EMP002      | SUCCESS  | 2025-10-01 08:00:03.456 | 2
corr-003       | EMP003      | SUCCESS  | 2025-10-01 08:00:05.123 | 3
corr-004       | EMP004      | CONFLICT | 2025-10-01 08:00:06.789 | NULL
corr-005       | EMP005      | CONFLICT | 2025-10-01 08:00:07.123 | NULL
... (1,242 resultados CONFLICT más)
```

**Análisis:**
- ✅ Las primeras 3 solicitudes fueron exitosas (cupos 1, 2, 3)
- ✅ Todas las solicitudes subsecuentes recibieron CONFLICTO
- ✅ Sin brechas en la asignación de cupos
- ✅ Línea de tiempo confirma el principio justo de primero en llegar, primero en ser atendido

---

### Consulta 5: Encontrar la Solicitud de un Empleado Específico

```sql
-- Locate the complaining employee's specific request
SELECT
    correlation_id,
    event_type,
    employee_id,
    result,
    created_at,
    details
FROM audit_events
WHERE employee_id = 'EMP123'  -- Complaining employee
  AND details->>'day' = '2025-12-25'
  AND event_type = 'DAY_ALLOCATION_ATTEMPT'
ORDER BY created_at DESC
LIMIT 5;
```

**Resultado Esperado:**
```
correlation_id      | result   | created_at              | details
--------------------|----------|-------------------------|--------------------
corr-156            | CONFLICT | 2025-10-01 08:05:23.456 | {"day":"2025-12-25"...
```

**Análisis:**
- ✅ Solicitud del empleado con marca de tiempo a las 08:05:23
- ✅ El resultado fue CONFLICTO (correcto - cupos llenos a las 08:00:05)
- ✅ El reclamo del empleado de solicitar a las 8:05 AM es preciso
- ❌ La suposición del empleado de que su colega obtuvo cupo a las 8:10 AM es incorrecta (no existe tal asignación)

---

### Conclusión del Gerente de RRHH

**Respuesta Basada en Evidencia al Empleado:**

> "Gracias por traer esto a nuestra atención. He investigado exhaustivamente las asignaciones del 25 de diciembre.
>
> **Hallazgos:**
> - Los 3 cupos disponibles fueron asignados entre las 08:00:01 y 08:00:05 (dentro de los primeros 5 segundos)
> - Tu solicitud fue recibida a las 08:05:23 (23 segundos después de la apertura)
> - En ese momento, todos los cupos ya estaban asignados (resultado: CONFLICTO)
> - No ocurrió ninguna asignación a las 8:10 AM como afirmó tu colega
> - El sistema aplicó correctamente el máximo de 3 cupos por día
> - No hay evidencia de manipulación o error del sistema
>
> **Conclusión:** El sistema operó de manera justa. Los cupos se llenaron extremadamente rápido debido a la alta demanda. Recomiendo tener opciones de fechas alternativas listas para futuras ventanas de apertura."

### Postcondiciones
- ✅ El gerente de RRHH tiene evidencia completa
- ✅ Disputa del empleado resuelta con datos
- ✅ Integridad del sistema confirmada
- ✅ Pista de auditoría prueba la equidad

---

## UC-HR02: Investigar Sospecha de Manipulación

### Descripción
El gerente de RRHH investiga un patrón sospechoso donde un empleado parece tener múltiples cupos en el mismo día.

### Escenario
**Reporte Anónimo:**
"El empleado EMP999 parece tener dos días de vacaciones asignados para el 25 de diciembre. ¡Esto viola la regla de un cupo por día!"

### Pasos de Investigación

```mermaid
sequenceDiagram
    participant HR as Gerente de RRHH
    participant DB as Base de Datos

    Note over HR: Reporte anónimo de cupos duplicados

    HR->>DB: Consulta: Contar cupos de EMP999 para 25 dic
    DB-->>HR: 1 cupo encontrado (slot_2)

    HR->>DB: Consulta: Todas las asignaciones para 25 dic
    DB-->>HR: 3 cupos: EMP001, EMP002, EMP999

    HR->>DB: Consulta: Verificar restricción UNIQUE
    DB-->>HR: Restricción activa:<br/>(period, dept, employee, day) UNIQUE

    Note over HR: Investigación muestra que no hay violación<br/>Reporte anónimo era incorrecto
```

### Consulta: Verificar Cupos de Empleado para un Día Específico

```sql
-- Check if employee has multiple slots on same day
SELECT
    employee_id,
    day,
    period_id,
    dept_id,
    COUNT(*) as slot_count,
    ARRAY_AGG(slot_no ORDER BY slot_no) as slot_numbers,
    ARRAY_AGG(id) as slot_ids
FROM day_slots
WHERE employee_id = 'EMP999'
  AND day = '2025-12-25'
  AND status = 'ALLOCATED'
GROUP BY employee_id, day, period_id, dept_id;
```

**Resultado Esperado (si es válido):**
```
employee_id | day        | slot_count | slot_numbers | slot_ids
------------|------------|------------|--------------|----------
EMP999      | 2025-12-25 | 1          | {2}          | {42}
```

**Análisis:**
- ✅ El empleado tiene exactamente 1 cupo (slot_2)
- ✅ Sin violación de duplicados
- ✅ El reporte anónimo era incorrecto

### Consulta: Verificar Violaciones de Duplicados en Todos los Empleados

```sql
-- Find ANY employees with duplicate slots (should be impossible due to constraints)
SELECT
    employee_id,
    day,
    dept_id,
    COUNT(*) as duplicate_count
FROM day_slots
WHERE status = 'ALLOCATED'
GROUP BY employee_id, day, dept_id
HAVING COUNT(*) > 1;
```

**Resultado Esperado:**
```
(0 rows)  ✅ Las restricciones de base de datos previenen duplicados
```

### Conclusión del Gerente de RRHH

> "He investigado el reporte sobre EMP999 y el 25 de diciembre.
>
> **Hallazgos:**
> - EMP999 tiene exactamente 1 cupo asignado (cupo #2)
> - No existen violaciones de duplicados
> - Las restricciones de base de datos previenen asignaciones duplicadas
> - Integridad del sistema confirmada
>
> **Conclusión:** El reporte anónimo era incorrecto. El sistema está funcionando según lo diseñado."

---

## UC-HR03: Investigar Integridad de Asignación Semanal

### Descripción
El gerente de RRHH verifica que las asignaciones semanales sean verdaderamente atómicas (los 7 días o ninguno).

### Escenario
**Solicitud de Auditoría del Sistema:**
"Verificar que no existan asignaciones semanales parciales en la base de datos."

### Consulta 1: Encontrar Semanas Potencialmente Parciales

```sql
-- Find employees with consecutive day allocations that might be incomplete weeks
WITH employee_days AS (
    SELECT
        employee_id,
        period_id,
        dept_id,
        day::date,
        LAG(day::date, 1) OVER (PARTITION BY employee_id, period_id, dept_id ORDER BY day::date) as prev_day,
        LEAD(day::date, 1) OVER (PARTITION BY employee_id, period_id, dept_id ORDER BY day::date) as next_day
    FROM day_slots
    WHERE status = 'ALLOCATED'
)
SELECT
    employee_id,
    COUNT(*) as consecutive_days,
    MIN(day) as start_day,
    MAX(day) as end_day
FROM employee_days
WHERE prev_day = day - INTERVAL '1 day'
   OR next_day = day + INTERVAL '1 day'
GROUP BY employee_id, period_id, dept_id
HAVING COUNT(*) < 7 AND COUNT(*) > 1;
```

**Resultado Esperado:**
```
(0 rows)  ✅ No se encontraron semanas parciales
```

**O si existen semanas:**
```
employee_id | consecutive_days | start_day  | end_day
------------|------------------|------------|------------
EMP001      | 7                | 2025-12-01 | 2025-12-07  ✅ Semana completa
EMP002      | 7                | 2025-12-08 | 2025-12-14  ✅ Semana completa
```

### Consulta 2: Verificar que No Hay Cupos HELD Huérfanos

```sql
-- Check for HELD slots that should have been cleaned up
SELECT
    day,
    slot_no,
    employee_id,
    status,
    held_until,
    created_at,
    NOW() - held_until as expired_for
FROM day_slots
WHERE status = 'HELD'
  AND held_until < NOW();
```

**Resultado Esperado:**
```
(0 rows)  ✅ No hay cupos HELD expirados (limpieza funcionando)
```

**Si se encuentran:**
```
day        | slot_no | status | held_until          | expired_for
-----------|---------|--------|---------------------|-------------
2025-12-15 | 2       | HELD   | 2025-10-01 10:30:00 | 00:05:23  ❌ Debería haberse limpiado
```

**Acción Requerida:**
```sql
-- Manual cleanup if automatic cleanup failed
UPDATE day_slots
SET status = 'AVAILABLE', employee_id = NULL, held_until = NULL
WHERE status = 'HELD' AND held_until < NOW();
```

---

## UC-HR04: Seguimiento de ID de Correlación (Investigación Avanzada)

### Descripción
El gerente de RRHH rastrea una solicitud específica a través de todo el sistema usando el ID de correlación para entender el flujo exacto y el tiempo.

### Escenario
**Queja del Empleado:**
"Mi solicitud se colgó por 30 segundos y luego expiró. Quiero saber qué sucedió."

### Consulta de Investigación

```sql
-- Trace complete request lifecycle using correlation ID
SELECT
    correlation_id,
    event_type,
    result,
    created_at,
    details->>'day' as requested_day,
    details->>'slotId' as allocated_slot,
    details->>'error' as error_message,
    created_at - LAG(created_at) OVER (PARTITION BY correlation_id ORDER BY created_at) as time_since_previous
FROM audit_events
WHERE correlation_id = 'corr-timeout-123'
ORDER BY created_at ASC;
```

**Resultado Esperado:**
```
event_type              | result   | created_at              | time_since_previous
------------------------|----------|-------------------------|--------------------
REQUEST_RECEIVED        | -        | 2025-10-01 10:15:00.000 | NULL
IDEMPOTENCY_CHECK       | MISS     | 2025-10-01 10:15:00.010 | 00:00:00.010
DATABASE_LOCK_ACQUIRED  | SUCCESS  | 2025-10-01 10:15:00.050 | 00:00:00.040
SLOT_ALLOCATION         | SUCCESS  | 2025-10-01 10:15:00.100 | 00:00:00.050
AUDIT_WRITTEN           | SUCCESS  | 2025-10-01 10:15:00.120 | 00:00:00.020
TRANSACTION_COMMITTED   | SUCCESS  | 2025-10-01 10:15:00.150 | 00:00:00.030
RESPONSE_SENT           | SUCCESS  | 2025-10-01 10:15:00.160 | 00:00:00.010
```

**Tiempo Total:** 160ms (normal)

**Si ocurrió timeout:**
```
event_type              | result   | created_at              | time_since_previous
------------------------|----------|-------------------------|--------------------
REQUEST_RECEIVED        | -        | 2025-10-01 10:15:00.000 | NULL
IDEMPOTENCY_CHECK       | MISS     | 2025-10-01 10:15:00.010 | 00:00:00.010
DATABASE_LOCK_WAIT      | TIMEOUT  | 2025-10-01 10:15:30.000 | 00:00:30.000  ❌ espera de 30s
REQUEST_TIMEOUT         | ERROR    | 2025-10-01 10:15:30.010 | 00:00:00.010
```

**Causa Raíz:** Agotamiento del pool de conexiones de base de datos o contención de bloqueos

**Acción del Gerente de RRHH:**
- Escalar a Operaciones Técnicas
- Proporcionar ID de correlación: `corr-timeout-123`
- Solicitar investigación del rendimiento de base de datos a las 10:15 AM

---

## Referencia de Consultas Comunes de RRHH

### Resumen de Asignación Diaria

```sql
-- Summary of allocations by day
SELECT
    day,
    dept_id,
    COUNT(*) as allocated_slots,
    ARRAY_AGG(employee_id ORDER BY created_at) as employees,
    MIN(created_at) as first_allocation,
    MAX(created_at) as last_allocation
FROM day_slots
WHERE status = 'ALLOCATED'
  AND day BETWEEN '2025-12-01' AND '2025-12-31'
GROUP BY day, dept_id
ORDER BY day;
```

### Resumen de Vacaciones del Empleado

```sql
-- Show all allocations for specific employee
SELECT
    employee_id,
    day,
    slot_no,
    status,
    created_at
FROM day_slots
WHERE employee_id = 'EMP123'
  AND status = 'ALLOCATED'
ORDER BY day;
```

### Análisis de Tasa de Conflictos

```sql
-- Calculate success vs conflict ratio by day
SELECT
    details->>'day' as day,
    COUNT(*) FILTER (WHERE result = 'SUCCESS') as successful,
    COUNT(*) FILTER (WHERE result = 'CONFLICT') as conflicts,
    ROUND(100.0 * COUNT(*) FILTER (WHERE result = 'SUCCESS') / COUNT(*), 2) as success_rate_pct
FROM audit_events
WHERE event_type = 'DAY_ALLOCATION_ATTEMPT'
  AND details->>'day' BETWEEN '2025-12-01' AND '2025-12-31'
GROUP BY details->>'day'
ORDER BY day;
```

---

## Recomendaciones de Panel de Control de RRHH

### Métricas Clave a Monitorear

1. **Conteo de Asignación Diaria**
   - Rastrear asignaciones por día
   - Alertar si excede 3 por departamento

2. **Tasa de Conflictos**
   - Monitorear proporción de éxito vs conflicto
   - Alta tasa de conflictos indica alta demanda

3. **Tendencias de Tiempo de Respuesta**
   - Rastrear tiempos de respuesta P95/P99
   - Detectar degradación de rendimiento

4. **Verificaciones de Integridad de Datos**
   - Verificaciones diarias automatizadas de duplicados
   - Verificaciones automatizadas de violaciones de restricciones
   - Limpieza automatizada de cupos HELD expirados

---

## Mejores Prácticas para Investigaciones de RRHH

### ✅ HACER:
- Siempre verificar la pista de auditoría primero
- Usar IDs de correlación para rastreo completo
- Verificar que las restricciones de base de datos estén activas
- Documentar hallazgos con marcas de tiempo específicas
- Proporcionar respuestas basadas en evidencia a los empleados

### ❌ NO HACER:
- Confiar en la memoria de los empleados sobre tiempos exactos
- Asumir errores del sistema sin verificación
- Modificar la base de datos manualmente sin pista de auditoría
- Compartir consultas de base de datos en crudo con personal no técnico

---

**Documentación Relacionada:**
- [Requisitos Funcionales](../../Functional%20Requirements/REQUIREMENTS.md)
- [Casos de Uso de Trabajador](../worker/WORKER_USE_CASES.md)
- [Casos de Uso de Operaciones Técnicas](../Tech/CASOS_USO_TECH.md)
- [Resumen de Arquitectura](../../architecture/OVERVIEW.md)
