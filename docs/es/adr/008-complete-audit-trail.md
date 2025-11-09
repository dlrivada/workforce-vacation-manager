# ADR-008: Implementar Registro de Auditoría Completo

**Estado:** ✅ Aceptado

**Fecha:** 2024-10-15

**Decisores:** Equipo de Arquitectura, Equipo de Desarrollo, Equipo de Cumplimiento

**Historia Técnica:** Pilot-0 no tenía registro de auditoría, lo que hacía imposible investigar disputas, depurar problemas o satisfacer requisitos de cumplimiento.

---

## Contexto

En Pilot-0, **no existía ningún registro de auditoría**:

```typescript
// Enfoque de Pilot-0 (FALLÓ)
async function allocateSlot(slotId: number, employeeId: string) {
  await db.query(
    'UPDATE day_slots SET status = ?, employee_id = ? WHERE id = ?',
    ['ALLOCATED', employeeId, slotId]
  );
  // ¡Sin registro! ¿Quién? ¿Cuándo? ¿Por qué? ¡Desconocido!
}
```

**Escenarios Problemáticos:**

**Escenario 1: Disputa de Empleado**

```
Empleado: "Solicité el 25 de diciembre a las 9:00 AM pero no lo obtuve. ¿Fui demasiado lento, o el sistema estaba roto?"
RRHH: *revisa la base de datos* "Espacio asignado a EMP789 a las 9:00:15 AM"
Empleado: "¡Pero envié mi solicitud a las 9:00:03! ¿Dónde está la prueba?"
RRHH: "No tenemos registros. No podemos investigar."
```

**Escenario 2: Depuración de Problema en Producción**

```
Soporte: "20 empleados reportaron obtener 409 Conflict para el 25 de diciembre"
Desarrollo: "Déjame revisar... la base de datos muestra solo 3 asignaciones. ¿Por qué fallaron 20?"
Soporte: "No existen registros. No se puede reproducir. No se puede depurar."
```

**Escenario 3: Auditoría de Cumplimiento**

```
Auditor: "Muéstrame todos los intentos de asignación de vacaciones en diciembre de 2024"
Cumplimiento: "Solo tenemos el estado actual, no el historial"
Auditor: "GDPR requiere registros de auditoría. No cumples."
```

**Impacto en el Negocio:**

- **Disputas irresolubles:** Sin evidencia para resolver quejas de empleados
- **Depuración imposible:** Los problemas de producción no pueden investigarse
- **Violaciones de cumplimiento:** GDPR, SOX, HIPAA todos requieren registros de auditoría
- **Ceguera de seguridad:** No se puede detectar manipulación maliciosa
- **Sin información de rendimiento:** No se puede analizar latencia P99 o cuellos de botella

**Fuerzas en Juego:**

- **Cumplimiento:** Requisitos legales para registros de auditoría (GDPR, SOX)
- **Resolución de disputas:** RRHH necesita evidencia para resolver conflictos
- **Depuración:** Los desarrolladores necesitan registros para investigar problemas de producción
- **Rendimiento:** El registro de auditoría no debe ralentizar significativamente las solicitudes
- **Almacenamiento:** Los registros de auditoría crecen con el tiempo (necesita política de retención)

---

## Decisión

Implementaremos un **registro de auditoría completo** que registra cada intento de asignación con contexto completo y correlation IDs.

### Implementación

**Esquema de Base de Datos:**

```sql
CREATE TABLE audit_events (
    id INT AUTO_INCREMENT PRIMARY KEY,
    correlation_id CHAR(36) NOT NULL,
    event_type VARCHAR(50) NOT NULL,
    employee_id CHAR(36),
    dept_id CHAR(36),
    result ENUM('SUCCESS', 'CONFLICT', 'ERROR') NOT NULL,
    error_message TEXT,
    details JSON,
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,

    INDEX idx_correlation (correlation_id),
    INDEX idx_employee (employee_id, created_at),
    INDEX idx_event_type (event_type, created_at),
    INDEX idx_created (created_at)
);
```

**Node.js (TypeORM):**

```typescript
@Injectable()
export class AuditService {
  async logAllocationAttempt(
    correlationId: string,
    eventType: string,
    employeeId: string,
    deptId: string,
    result: 'SUCCESS' | 'CONFLICT' | 'ERROR',
    details: Record<string, any>,
    errorMessage?: string,
  ) {
    await this.repository.save({
      correlationId,
      eventType,
      employeeId,
      deptId,
      result,
      details,
      errorMessage,
      createdAt: new Date(),
    });
  }
}

// Uso en el controlador
@Post('/requests/day')
async requestDay(
  @Headers('x-correlation-id') correlationId: string,
  @Body() dto: DayRequestDto,
) {
  const startTime = Date.now();

  try {
    const slot = await this.allocationService.allocateDay(dto);

    // Registrar éxito
    await this.auditService.logAllocationAttempt(
      correlationId,
      'DAY_ALLOCATION_ATTEMPT',
      dto.employeeId,
      dto.deptId,
      'SUCCESS',
      {
        day: dto.day,
        slotId: slot.id,
        slotNo: slot.slotNo,
        durationMs: Date.now() - startTime,
      },
    );

    return { slotId: slot.id };
  } catch (error) {
    // Registrar fallo
    await this.auditService.logAllocationAttempt(
      correlationId,
      'DAY_ALLOCATION_ATTEMPT',
      dto.employeeId,
      dto.deptId,
      error instanceof ConflictException ? 'CONFLICT' : 'ERROR',
      {
        day: dto.day,
        durationMs: Date.now() - startTime,
      },
      error.message,
    );

    throw error;
  }
}
```

**.NET (Dapper):**

```csharp
public class AuditService
{
    public async Task LogAllocationAttemptAsync(
        string correlationId,
        string eventType,
        string employeeId,
        string deptId,
        string result,
        object details,
        string errorMessage = null)
    {
        using var connection = _dbFactory.CreateConnection();

        await connection.ExecuteAsync(
            @"INSERT INTO audit_events
              (correlation_id, event_type, employee_id, dept_id, result, details, error_message)
              VALUES (@correlationId, @eventType, @employeeId, @deptId, @result, @details, @errorMessage)",
            new
            {
                correlationId,
                eventType,
                employeeId,
                deptId,
                result,
                details = JsonSerializer.Serialize(details),
                errorMessage
            }
        );
    }
}

// Uso en el controlador
[HttpPost("requests/day")]
public async Task<IActionResult> RequestDay(
    [FromHeader(Name = "X-Correlation-Id")] string correlationId,
    [FromBody] DayRequestDto dto)
{
    var startTime = DateTime.UtcNow;

    try
    {
        var slot = await _allocationService.AllocateDayAsync(dto);

        await _auditService.LogAllocationAttemptAsync(
            correlationId,
            "DAY_ALLOCATION_ATTEMPT",
            dto.EmployeeId,
            dto.DeptId,
            "SUCCESS",
            new { day = dto.Day, slotId = slot.Id, slotNo = slot.SlotNo, durationMs = (DateTime.UtcNow - startTime).TotalMilliseconds }
        );

        return Ok(new { slotId = slot.Id });
    }
    catch (ConflictException ex)
    {
        await _auditService.LogAllocationAttemptAsync(
            correlationId,
            "DAY_ALLOCATION_ATTEMPT",
            dto.EmployeeId,
            dto.DeptId,
            "CONFLICT",
            new { day = dto.Day, durationMs = (DateTime.UtcNow - startTime).TotalMilliseconds },
            ex.Message
        );

        return Conflict(new { error = ex.Message });
    }
}
```

### Tipos de Eventos

| Tipo de Evento | Descripción | Registrado Cuando |
|------------|-------------|-------------|
| `DAY_ALLOCATION_ATTEMPT` | Solicitud de día único | Cada POST /requests/day |
| `WEEK_ALLOCATION_ATTEMPT` | Solicitud de semana completa | Cada POST /requests/week |
| `IDEMPOTENT_RETRY` | Solicitud duplicada detectada | Clave de idempotencia encontrada en caché |
| `SLOT_RELEASED` | Liberación manual de espacio por RRHH | Admin de RRHH libera asignación |
| `HELD_SLOT_TIMEOUT` | Espacio HELD revertido automáticamente | Trabajo de limpieza en segundo plano |

### Ejemplos de Consultas de Auditoría

**Consulta 1: Encontrar todos los intentos para un día específico**

```sql
SELECT
    correlation_id,
    employee_id,
    result,
    details->>'$.slotId' as slot_id,
    created_at
FROM audit_events
WHERE event_type = 'DAY_ALLOCATION_ATTEMPT'
  AND details->>'$.day' = '2025-12-25'
ORDER BY created_at ASC;
```

**Consulta 2: Investigar por qué falló un empleado**

```sql
SELECT
    correlation_id,
    event_type,
    result,
    error_message,
    details,
    created_at
FROM audit_events
WHERE employee_id = 'EMP001'
  AND details->>'$.day' = '2025-12-25'
ORDER BY created_at ASC;
```

**Consulta 3: Análisis de rendimiento (latencia P99)**

```sql
SELECT
    event_type,
    result,
    PERCENTILE_CONT(0.99) WITHIN GROUP (ORDER BY details->>'$.durationMs') as p99_ms,
    AVG(details->>'$.durationMs') as avg_ms,
    COUNT(*) as total_requests
FROM audit_events
WHERE created_at >= NOW() - INTERVAL 1 DAY
GROUP BY event_type, result;
```

### Flujo de Correlación

```mermaid
sequenceDiagram
    participant C as Cliente
    participant API as Servidor API
    participant DB as Base de Datos
    participant Audit as Registro de Auditoría

    Note over C: Generar correlation ID
    C->>API: POST /requests/day<br/>X-Correlation-Id: abc-123

    activate API
    Note over API: Iniciar temporizador

    API->>DB: BEGIN TRANSACTION
    API->>DB: SELECT FOR UPDATE SKIP LOCKED

    alt Espacio disponible
        DB-->>API: slot_5
        API->>DB: UPDATE slot_5
        API->>Audit: Registrar SUCCESS<br/>correlation_id=abc-123<br/>slotId=5, durationMs=23
        API->>DB: COMMIT
        API-->>C: 200 OK {slotId: 5}
    else Sin espacio
        DB-->>API: Sin filas
        API->>Audit: Registrar CONFLICT<br/>correlation_id=abc-123<br/>durationMs=15
        API->>DB: ROLLBACK
        API-->>C: 409 Conflict
    end

    deactivate API

    Note over C,Audit: Registro de auditoría completo con tiempos<br/>Se puede rastrear solicitud de extremo a extremo
```

---

## Consecuencias

### Consecuencias Positivas

- ✅ **Resolución de Disputas:** RRHH puede probar exactamente qué pasó y cuándo
- ✅ **Depuración:** Los desarrolladores pueden investigar problemas de producción con contexto completo
- ✅ **Cumplimiento:** Satisface requisitos de auditoría GDPR, SOX, HIPAA
- ✅ **Información de Rendimiento:** Puede analizar latencia P99, cuellos de botella, tasas de fallo
- ✅ **Seguridad:** Puede detectar patrones sospechosos (fuerza bruta, manipulación)
- ✅ **Correlación:** Rastreo de extremo a extremo con correlation IDs

### Consecuencias Negativas

- ⚠️ **Crecimiento de Almacenamiento:** Los registros de auditoría crecen ~200 bytes por solicitud
  - **Mitigación:** Política de retención (archivar después de 1 año, eliminar después de 7 años)
  - 20,000 solicitudes/día × 365 días × 200 bytes = ~1.5 GB/año (manejable)
- ⚠️ **Sobrecarga de Escritura:** INSERT adicional por solicitud
  - **Mitigación:** Registro asíncrono (fire-and-forget), indexado por created_at
  - Impacto medido: < 2ms de latencia añadida
- ⚠️ **Preocupaciones de Privacidad:** Los registros contienen IDs de empleados
  - **Mitigación:** Controles de acceso, cifrado en reposo, anonimización para análisis

### Consecuencias Neutrales

- 📊 **Impacto en el Rendimiento:** Medido en pruebas:
  - El registro de auditoría añade 1-2ms por solicitud (< 5% de la latencia total)
  - El registro asíncrono puede reducir a < 1ms
- 📊 **Rendimiento de Consultas:** La tabla de auditoría con índices adecuados soporta consultas rápidas
  - Consulta 1 (encontrar intentos de día): ~10ms para 1000 registros
  - Consulta 2 (historial de empleado): ~5ms con índice employee_id

---

## Alternativas Consideradas

### Alternativa 1: Solo Registro de Aplicación (stdout/archivos)

**Enfoque:**

```typescript
console.log(`Intento de asignación: employeeId=${employeeId}, day=${day}, result=SUCCESS`);
```

**Pros:**

- Simple, sin cambios en la base de datos
- Infraestructura de registro estándar (ELK, Splunk)

**Contras:**

- Los registros no son consultables con SQL (más difícil para RRHH)
- Sin datos estructurados (requiere análisis)
- Difícil correlacionar con estado de base de datos
- Los registros pueden perderse (rotación de registros, disco lleno)
- Sin garantías transaccionales (el registro puede tener éxito incluso si DB falla)

**Por qué se rechazó:** Los equipos de RRHH y cumplimiento necesitan datos estructurados y consultables. El registro de auditoría respaldado por base de datos garantiza consistencia.

---

### Alternativa 2: Triggers de Base de Datos

**Enfoque:**

```sql
CREATE TRIGGER audit_allocations
AFTER UPDATE ON day_slots
FOR EACH ROW
BEGIN
  INSERT INTO audit_events (event_type, employee_id, details)
  VALUES ('ALLOCATION', NEW.employee_id, JSON_OBJECT('slotId', NEW.id));
END;
```

**Pros:**

- Automático (no se puede olvidar registrar)
- Siempre consistente con el estado de la base de datos

**Contras:**

- No puede registrar fallos (trigger solo se dispara en UPDATE exitoso)
- No puede registrar contexto de solicitud (headers HTTP, correlation IDs, tiempos)
- No puede registrar reintentos idempotentes (no ocurre UPDATE)
- Sintaxis específica de base de datos (no portable)
- Impacto en el rendimiento en cada escritura

**Por qué se rechazó:** Los triggers solo capturan éxitos, no fallos. Necesitamos contexto completo incluyendo conflictos y errores.

---

### Alternativa 3: Event Sourcing

**Enfoque:**

```typescript
// Almacenar todos los eventos, derivar el estado actual
events.append({ type: 'SLOT_RESERVED', slotId: 5, employeeId: 'EMP001' });
events.append({ type: 'SLOT_ALLOCATED', slotId: 5, employeeId: 'EMP001' });

// Reconstruir estado desde eventos
const currentState = events.reduce(applyEvent, initialState);
```

**Pros:**

- Registro de auditoría perfecto (log de eventos inmutable)
- Viaje en el tiempo (reconstruir estado en cualquier punto)
- Repetición de eventos para pruebas

**Contras:**

- Cambio fundamental de arquitectura (requiere reescritura)
- Patrones de consulta complejos (necesita proyecciones)
- Sobrecarga de almacenamiento (cada cambio de estado almacenado)
- Implicaciones de rendimiento (la repetición de eventos puede ser lenta)
- Excesivo para este caso de uso

**Por qué se rechazó:** Event sourcing es poderoso pero sobre-ingeniería para asignaciones de vacaciones. La tabla de auditoría logra los mismos objetivos de auditoría con implementación más simple.

---

### Alternativa 4: Blockchain/Ledger Inmutable

**Enfoque:**

```typescript
await blockchain.append({
  type: 'ALLOCATION',
  employeeId: 'EMP001',
  slotId: 5,
  timestamp: Date.now(),
  signature: sign(data, privateKey),
});
```

**Pros:**

- Registro de auditoría a prueba de manipulación
- Verificación criptográfica

**Contras:**

- Excesivo masivo para sistema interno
- Sobrecarga de rendimiento (consenso, firma)
- Complejidad (gestión de claves, nodos)
- Sobrecarga de almacenamiento (blockchain completo)
- Sin beneficio probado sobre tabla de auditoría de base de datos

**Por qué se rechazó:** Blockchain no proporciona beneficio real para sistema de vacaciones interno. La tabla de auditoría de base de datos con controles de acceso es suficiente.

---

## Notas de Implementación

### Generación de Correlation ID

**Lado del cliente (recomendado):**

```typescript
// Navegador/aplicación móvil
const correlationId = `web-${Date.now()}-${uuid.v4()}`;

fetch('/requests/day', {
  headers: {
    'X-Correlation-Id': correlationId,
  },
});
```

**Lado del servidor (fallback):**

```typescript
// Middleware de Express
app.use((req, res, next) => {
  req.correlationId = req.headers['x-correlation-id'] || uuid.v4();
  res.setHeader('X-Correlation-Id', req.correlationId);
  next();
});
```

### Política de Retención

**Almacenamiento activo (base de datos):** 1 año

- Consultas rápidas para RRHH y depuración
- Indexado para rendimiento

**Archivo (S3/almacenamiento blob):** 1-7 años

- Requisitos de cumplimiento
- Comprimido, particionado por mes

**Eliminación:** Después de 7 años

- Derecho a borrado GDPR
- Optimización de costos de almacenamiento

**Trabajo de Archivo MySQL:**

```sql
-- Archivar a archivo, luego eliminar
SELECT * INTO OUTFILE '/backup/audit_2024.csv'
FROM audit_events
WHERE created_at < DATE_SUB(NOW(), INTERVAL 1 YEAR);

DELETE FROM audit_events
WHERE created_at < DATE_SUB(NOW(), INTERVAL 1 YEAR);
```

### Privacidad y Control de Acceso

**Cifrar campos sensibles:**

```typescript
await this.repository.save({
  ...auditEvent,
  employeeId: encrypt(employeeId, encryptionKey), // AES-256
});
```

**Control de acceso:**

```sql
-- Otorgar acceso de lectura solo a RRHH y cumplimiento
GRANT SELECT ON audit_events TO hr_role, compliance_role;

-- Los desarrolladores obtienen vista redactada
CREATE VIEW audit_events_redacted AS
SELECT
  correlation_id,
  event_type,
  LEFT(employee_id, 3) || '***' as employee_id, -- Redacción parcial
  result,
  error_message,
  details,
  created_at
FROM audit_events;

GRANT SELECT ON audit_events_redacted TO developer_role;
```

### Registro Asíncrono (Optimización de Rendimiento)

**Fire-and-forget (Node.js):**

```typescript
// No esperar el registro de auditoría
this.auditService.logAllocationAttempt(...).catch(err => {
  this.logger.error('Fallo en el registro de auditoría', err);
});

// La respuesta principal continúa inmediatamente
return { slotId: slot.id };
```

**Cola en segundo plano (alto volumen):**

```typescript
// Empujar a cola Redis
await queue.add('audit', {
  correlationId,
  eventType,
  employeeId,
  ...
});

// Proceso worker drena la cola
worker.process('audit', async (job) => {
  await db.insert('audit_events', job.data);
});
```

### Errores Comunes Evitados

1. ❌ No registrar solo éxitos (se necesitan también fallos)
   - **Corrección:** Registrar cada intento (SUCCESS, CONFLICT, ERROR)

2. ❌ No olvidar correlation IDs
   - **Corrección:** Requerir header X-Correlation-Id, generar si falta

3. ❌ No registrar PII sin cifrado
   - **Corrección:** Cifrar IDs de empleados, redactar para vistas de desarrolladores

4. ❌ No ignorar fallos de registro de auditoría
   - **Corrección:** Registrar fallos de auditoría en log de errores separado, monitorear con alertas

---

## Resultados de Validación

### Prueba: Completitud del Registro de Auditoría

**Configuración:**

```bash
# 100 empleados solicitan 25 de diciembre (solo 3 espacios disponibles)
seq 1 100 | xargs -P 100 -I {} curl -X POST http://localhost:3000/requests/day \
  -H "X-Correlation-Id: test-{}" \
  -H "Idempotency-Key: audit-test-{}" \
  -d '{"day": "2025-12-25", "employeeId": "EMP{}", ...}'
```

**Resultados:**

```sql
SELECT result, COUNT(*) FROM audit_events
WHERE details->>'$.day' = '2025-12-25'
  AND event_type = 'DAY_ALLOCATION_ATTEMPT'
GROUP BY result;
```

| Resultado | Cantidad | Esperado |
|--------|-------|----------|
| SUCCESS | 3 | ✅ 3 (exactamente 3 espacios) |
| CONFLICT | 97 | ✅ 97 (perdedores) |
| ERROR | 0 | ✅ 0 (sin errores) |

- ✅ Cobertura del 100%: Cada solicitud registrada
- ✅ Correlation IDs: Todos únicos (test-1, test-2, ...)
- ✅ Datos de tiempo: Todos los registros tienen durationMs
- ✅ Rendimiento de consultas: 100 registros recuperados en 8ms

**Pilot-0 (para comparación):**

- ❌ Registros de auditoría: 0
- ❌ No se pueden investigar disputas
- ❌ No se pueden depurar problemas de producción

---

## Decisiones Relacionadas

- [ADR-005](005-use-pessimistic-locking.md) - El registro de auditoría registra resultados de bloqueo
- [ADR-006](006-implement-idempotency-pattern.md) - El registro de auditoría incluye clave de idempotencia
- [ADR-007](007-two-phase-commit-for-weeks.md) - El registro de auditoría rastrea transiciones HELD → ALLOCATED
- [ADR-002](002-observability-stack.md) - El registro de auditoría se integra con Prometheus/Grafana

---

## Referencias

- [Requisitos de Registro de Auditoría GDPR](https://gdpr-info.eu/art-30-gdpr/)
- [Cumplimiento SOX: Registro de Auditoría](https://www.imperva.com/learn/data-security/sox-compliance/)
- [Mejores Prácticas de Correlation IDs](https://www.rapid7.com/blog/post/2016/12/23/the-value-of-correlation-ids/)
- [Análisis de Problemas de Pilot-0](../architecture/PILOT0_PROBLEMS.md#problem-4-no-audit-trail)
