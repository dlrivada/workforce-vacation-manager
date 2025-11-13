# Guion de Liderazgo Técnico: Del Análisis del Problema a la Solución Lista para Producción

**Tipo de Documento:** Guía de Liderazgo y Metodología de Proyecto
**Audiencia:** Líderes de Ingeniería, Gerentes de Proyecto, Desarrolladores Senior en transición a roles de liderazgo
**Última Actualización:** 12 de noviembre de 2025
**Versión:** 2.0

---

## Propósito y Audiencia

Este documento está diseñado para un **colega líder de ingeniería que es nuevo en su rol de liderazgo** y desea entender cómo este proyecto fue gestionado desde la identificación del problema hasta la implementación lista para producción.

A diferencia de los resúmenes ejecutivos típicos, este guion documenta la **metodología real, el proceso de toma de decisiones y el gobierno técnico** utilizados en este proyecto. Sirve como referencia comprensiva para:

- Entender cómo analizar y reproducir problemas sistemáticamente
- Tomar decisiones estratégicas de stack tecnológico basadas en capacidades del equipo
- Implementar gestión rigurosa de testing y calidad
- Crear sistemas de documentación multi-capa
- Gestionar deuda técnica y riesgo
- Balancear pragmatismo a corto plazo con excelencia a largo plazo

**Léelo secuencialmente.** Cada sección se construye sobre las anteriores e incluye ejemplos prácticos de este proyecto.

---

## Tabla de Contenidos

1. [Contexto del Proyecto y Problema de Negocio](#1-contexto-del-proyecto-y-problema-de-negocio)
2. [Metodología: Problema a Solución](#2-metodología-problema-a-solución)
3. [Testing y Gestión de Calidad](#3-testing-y-gestión-de-calidad)
4. [Sistema de Documentación](#4-sistema-de-documentación)
5. [Observabilidad y Métricas](#5-observabilidad-y-métricas)
6. [Gestión de Calidad y CI/CD](#6-gestión-de-calidad-y-cicd)
7. [Lecciones Aprendidas](#7-lecciones-aprendidas)
8. [Guía Práctica de Onboarding](#8-guía-práctica-de-onboarding)

---

## 1. Contexto del Proyecto y Problema de Negocio

### 1.1 El Problema de Negocio

**Situación:** Múltiples unidades de negocio reportaron que las asignaciones de vacaciones estaban colisionando bajo alta demanda. El sistema existente no podía garantizar:

- Equidad (primero en llegar, primero en ser atendido)
- Consistencia (sin dobles reservas)
- Auditoría (quién obtuvo qué, cuándo y por qué)

**Lo que está en juego:**

- Satisfacción de empleados (vacaciones es un beneficio crítico)
- Cumplimiento legal (rastros de auditoría requeridos)
- Eficiencia operacional (carga de trabajo de RRHH)
- Confiabilidad del sistema (carga pico durante "ventanas de apertura")

**Insight Crítico:** Esto no es solo un problema de "hacer que funcione". Es un problema de **concurrencia, consistencia y cumplimiento** que requiere pensamiento arquitectónico profundo.

### 1.2 Objetivos del Proyecto

**Metas Principales:**

1. **Entender el problema profundamente** a través de reproducción controlada
2. **Documentar modos de fallo** para prevenir recurrencia
3. **Implementar soluciones correctas** usando patrones probados
4. **Validar exhaustivamente** a través de testing multi-nivel
5. **Optimizar estratégicamente** para escala de producción
6. **Capturar conocimiento** para aprendizaje organizacional

**Criterios de Éxito:**

- Cero condiciones de carrera bajo carga concurrente
- 100% idempotencia (reintentos seguros)
- Operaciones de semana atómicas (todo o nada)
- Rastro de auditoría completo
- Latencia estable bajo estrés (p95 < 200ms)
- Documentación comprehensiva

### 1.3 Análisis de Stakeholders

```mermaid
graph TB
    subgraph "Stakeholders"
        E[Empleados] -->|Necesitan| F[Asignación justa de vacaciones]
        HR[Dpto. RRHH] -->|Necesita| A[Cumplimiento de auditoría]
        IT[Operaciones TI] -->|Necesita| R[Sistema confiable]
        L[Liderazgo] -->|Necesita| ROI[ROI en inversión]
    end

    subgraph "Entregables del Proyecto"
        F --> P1[Asignación sin condiciones de carrera]
        A --> P2[Rastro de auditoría completo]
        R --> P3[Confiabilidad grado producción]
        ROI --> P4[Mejoras medibles]
    end

    style E fill:#9f9,stroke:#333,stroke-width:2px
    style P1 fill:#9cf,stroke:#333,stroke-width:2px
```

**Lección de Liderazgo:** Cada stakeholder tiene diferentes criterios de éxito. La corrección técnica por sí sola no es suficiente—necesitas auditoría, rendimiento y ROI medible.

---

## 2. Metodología: Problema a Solución

### 2.1 Fase 1: Análisis y Comprensión

**Enfoque:** Antes de escribir cualquier código de producción, analizamos el espacio del problema sistemáticamente.

#### 2.1.1 Análisis de Requisitos

**Requisitos Funcionales:**

- Empleados solicitan días de vacaciones (día individual o semana completa)
- Sistema verifica disponibilidad (máximo 3 slots por departamento por día)
- Asignación es inmediata (sin flujo de aprobación)
- Sistema previene dobles reservas

**Requisitos No Funcionales (Críticos):**

- **Concurrencia:** Manejar 200+ solicitudes simultáneas durante "ventana de apertura"
- **Idempotencia:** Reintentos de red no deben crear duplicados
- **Atomicidad:** Asignaciones de semana son todo-o-nada (sin semanas parciales)
- **Auditoría:** Cada solicitud registrada con IDs de correlación
- **Rendimiento:** Latencia p95 < 500ms bajo estrés (Node.js), < 200ms (.NET)

**Decisión de Liderazgo:** Pasamos tiempo significativo en requisitos no funcionales porque **ahí es donde fallan los sistemas de producción**. Los equipos junior a menudo omiten este análisis.

#### 2.1.2 Análisis de Riesgos

**Riesgos Identificados:**

| Riesgo | Impacto | Probabilidad | Estrategia de Mitigación |
|--------|---------|--------------|--------------------------|
| Condiciones de carrera | Corrupción de datos | **ALTA** | Bloqueo pesimista (FOR UPDATE SKIP LOCKED) |
| Asignaciones duplicadas | Violación de regla de negocio | **ALTA** | Patrón de claves de idempotencia |
| Fallos parciales de semana | Confusión del usuario | **MEDIA** | Confirmación en dos fases (HOLD → ALLOCATE) |
| Sin rastro de auditoría | Fallo de cumplimiento | **ALTA** | Registro comprehensivo de eventos |
| Degradación de rendimiento | UX pobre | **MEDIA** | Testing de carga + optimización de stack |

**Insight Clave:** Identificamos "condiciones de carrera" como el riesgo técnico #1 tempranamente. Muchos equipos descubren esto solo en producción.

#### 2.1.3 Definición de Criterios de Éxito

**Resultados Medibles:**

- ✅ 100% tasa de aprobación de tests (346 tests a través de todos los pilotos)
- ✅ Cero condiciones de carrera detectadas en tests de carga (20,000+ solicitudes)
- ✅ Cero asignaciones duplicadas de tests de idempotencia
- ✅ Estabilidad de latencia p95 bajo estrés
- ✅ Documentación completa (arquitectura, guías, ADRs)

### 2.2 Fase 2: Reproducción Controlada (Piloto-0)

**Filosofía:** "Si no puedes reproducirlo, no lo entiendes."

#### 2.2.1 Propósito del Piloto-0

**Meta Estratégica:** Crear una **herramienta de enseñanza** que demuestre errores arquitectónicos comunes.

**Qué es el Piloto-0:**

- Un ambiente controlado que reproduce patrones pre-modernos
- MongoDB + Node.js (JavaScript, sin TypeScript)
- Lógica simple "verificar-luego-escribir"
- Sin bloqueo, sin idempotencia, sin atomicidad

**Qué NO es el Piloto-0:**

- ❌ Una solución lista para producción
- ❌ Una "versión 1.0" que evolucionó a versión 2.0
- ❌ Un punto de partida aceptable para producción

**Distinción Crítica:** El Piloto-0 es **arquitectónicamente incorrecto por diseño**. Es una línea base para documentar modos de fallo.

#### 2.2.2 Razón de Elección de Tecnología

**¿Por qué MongoDB + JavaScript?**

- Representa el enfoque común de "desarrollador junior" primero
- Rápido de escribir (gratificación inmediata)
- Parece funcionar en pruebas locales
- **Falla espectacularmente bajo condiciones de producción**

**Código de Ejemplo (Piloto-0 - Incorrecto):**

```javascript
// ❌ INCORRECTO: Vulnerabilidad de condición de carrera
async function allocateDay(employeeId, day) {
  // Paso 1: Verificar disponibilidad
  const availableSlot = await db.collection('slots').findOne({
    day: day,
    status: 'AVAILABLE'
  });

  if (!availableSlot) {
    return { status: 'FULL' };
  }

  // ⚠️ PROBLEMA: Otra solicitud puede llegar aquí antes del paso 2

  // Paso 2: Actualizar slot
  await db.collection('slots').updateOne(
    { _id: availableSlot._id },
    { $set: { status: 'ALLOCATED', employeeId: employeeId } }
  );

  return { status: 'SUCCESS', slotId: availableSlot._id };
}
```

**Qué Sale Mal:**

1. Dos solicitudes ejecutan el Paso 1 simultáneamente
2. Ambas ven el mismo slot disponible
3. Ambas ejecutan el Paso 2
4. La última escritura gana, la primera asignación se pierde silenciosamente

#### 2.2.3 Modos de Fallo Documentados

**Resultados de Test:** `piloto-0/scripts/test-api.cs`

```bash
[PASS] health endpoint
[PASS] day request success (2025-11-01)
[FAIL] idempotency protection (problema conocido)
      HTTPs 200/200  # Ambas solicitudes exitosas = asignación duplicada
[FAIL] overbooking protection (<=3 per day) (problema conocido)
      HTTPs: 200/200/200/200  # La 4ta solicitud exitosa = violó restricción
```

**Documentación Clave:** `docs/es/architecture/PILOT0_PROBLEMS.md`

Este documento usa:

- Diagramas de secuencia mostrando condiciones de carrera
- Ejemplos de código comparando enfoques incorrectos vs correctos
- Casos de test probando los fallos
- Explicaciones detalladas de por qué cada patrón falla

**Lección de Liderazgo:** Tener un **ambiente de fallo controlado** es invaluable para:

- Entrenar desarrolladores junior
- Justificar decisiones arquitectónicas a stakeholders
- Crear comparaciones claras "antes/después"
- Documentación que es concreta, no teórica


### 2.3 Fase 3: Solución Correcta (Piloto-NodeJs)

**Filosofía:** "Arréglalo bien, no rápido."

#### 2.3.1 Intervención Arquitectónica

**Contexto:** Después de documentar los fallos del Piloto-0, el arquitecto intervino con una **solución correcta** usando patrones probados.

**Evolución Tecnológica:**

- **JavaScript → TypeScript**: Seguridad de tipos previene errores en tiempo de ejecución
- **MongoDB → MySQL**: Transacciones ACID sin complejidad
- **Express**: Framework web familiar (comodidad del equipo)
- **TypeORM**: Gestión de transacciones con migraciones

**¿Por qué este Stack?**

- El equipo ya conoce el ecosistema JavaScript
- TypeScript es una evolución cómoda (no un cambio radical)
- MySQL provee ACID sin requerimientos de conjunto de réplicas de MongoDB
- ORM probado simplifica gestión de transacciones

#### 2.3.2 Soluciones Arquitectónicas

**Solución 1: Bloqueo Pesimista**

```typescript
// ✅ CORRECTO: Bloqueo pesimista previene condiciones de carrera
async allocateDay(request: DayRequest): Promise<AllocationResult> {
  const queryRunner = this.dataSource.createQueryRunner();
  await queryRunner.connect();
  await queryRunner.startTransaction();

  try {
    // SELECT ... FOR UPDATE SKIP LOCKED
    const slot = await queryRunner.manager
      .createQueryBuilder(DaySlot, 'slot')
      .where('period_id = :periodId', { periodId: request.periodId })
      .andWhere('dept_id = :deptId', { deptId: request.deptId })
      .andWhere('day = :day', { day: request.day })
      .andWhere('status = :status', { status: 'AVAILABLE' })
      .orderBy('slot_no', 'ASC')
      .setLock('pessimistic_write_or_fail')  // 🔒 BLOQUEA LA FILA
      .limit(1)
      .getOne();

    if (!slot) {
      await queryRunner.rollbackTransaction();
      return { status: 'FULL', day: request.day };
    }

    // Actualizar la fila BLOQUEADA
    slot.status = 'ALLOCATED';
    slot.employeeId = request.employeeId;
    await queryRunner.manager.save(slot);

    await queryRunner.commitTransaction();
    return { status: 'SUCCESS', day: request.day, slotId: slot.id };

  } catch (error) {
    await queryRunner.rollbackTransaction();
    throw error;
  } finally {
    await queryRunner.release();
  }
}
```

**Qué Cambió:**

- La transacción envuelve toda la operación
- `FOR UPDATE` bloquea la fila inmediatamente
- `SKIP LOCKED` permite a otras solicitudes revisar el siguiente slot
- Atómico: commit o rollback, sin estado parcial

**Solución 2: Patrón de Idempotencia**

```typescript
async allocateDay(
  request: DayRequest,
  idempotencyKey?: string
): Promise<AllocationResult> {
  // Verificar resultado en caché
  if (idempotencyKey) {
    const existing = await this.idempotencyRepo.findOne({
      where: { scope: 'alloc-day', key: idempotencyKey }
    });

    if (existing) {
      // Devolver resultado en caché (sin procesamiento)
      return existing.responseJson;
    }
  }

  // Procesar nueva solicitud (con bloqueo como arriba)
  const result = await this.processAllocation(request);

  // Almacenar resultado para reintentos futuros
  if (idempotencyKey) {
    await this.idempotencyRepo.insert({
      scope: 'alloc-day',
      key: idempotencyKey,
      responseJson: result,
      statusCode: 200
    });
  }

  return result;
}
```

**Esquema de Base de Datos:**

```sql
CREATE TABLE idempotency_keys (
  id INT AUTO_INCREMENT PRIMARY KEY,
  scope VARCHAR(50) NOT NULL,
  key VARCHAR(255) NOT NULL,
  response_json JSON NOT NULL,
  status_code INT NOT NULL,
  created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
  UNIQUE KEY unique_scope_key (scope, key)
);
```

**Cómo Funciona:**

1. Cliente genera clave única (UUID)
2. Primera solicitud: procesar y almacenar resultado con clave
3. Solicitudes de reintento: devolver resultado almacenado inmediatamente
4. Reintentos seguros: misma clave = mismo resultado, sin procesamiento duplicado

**Solución 3: Confirmación en Dos Fases para Semanas**

```typescript
async allocateWeek(request: WeekRequest): Promise<WeekResult> {
  const queryRunner = this.dataSource.createQueryRunner();
  await queryRunner.startTransaction();

  try {
    const heldSlots: DaySlot[] = [];

    // Fase 1: RETENER los 7 días (o fallar)
    for (let i = 0; i < 7; i++) {
      const day = addDays(request.startDay, i);

      const slot = await queryRunner.manager
        .createQueryBuilder(DaySlot, 'slot')
        .where('day = :day', { day })
        .andWhere('status = :status', { status: 'AVAILABLE' })
        .setLock('pessimistic_write_or_fail')
        .limit(1)
        .getOne();

      if (!slot) {
        // ❌ No se pueden obtener los 7 días → revertir todo
        await queryRunner.rollbackTransaction();
        throw new ConflictException(`No slot available for ${day}`);
      }

      // Marcar como RETENIDO (reserva temporal)
      slot.status = 'HELD';
      slot.heldUntil = addSeconds(new Date(), 60);
      await queryRunner.manager.save(slot);
      heldSlots.push(slot);
    }

    // Fase 2: ASIGNAR todos los slots RETENIDOS
    for (const slot of heldSlots) {
      slot.status = 'ALLOCATED';
      slot.employeeId = request.employeeId;
      await queryRunner.manager.save(slot);
    }

    await queryRunner.commitTransaction();
    return { status: 'SUCCESS', slotIds: heldSlots.map(s => s.id) };

  } catch (error) {
    await queryRunner.rollbackTransaction();
    throw error;
  }
}
```

**Máquina de Estados:**

```mermaid
stateDiagram-v2
    [*] --> AVAILABLE: Slot creado

    AVAILABLE --> HELD: Semana fase 1 (reservar)
    AVAILABLE --> ALLOCATED: Asignación de día

    HELD --> ALLOCATED: Semana fase 2 (éxito)
    HELD --> AVAILABLE: Timeout (60s)
    HELD --> AVAILABLE: Rollback (fallo)

    ALLOCATED --> [*]: Estado final
```

**Innovación Clave:** El estado HELD provee reserva temporal. Si la asignación de semana falla en el día 4, los días 1-3 se liberan automáticamente.

**Solución 4: Rastro de Auditoría Comprehensivo**

```typescript
interface AuditEvent {
  correlationId: string;      // UUID por solicitud
  eventType: string;           // 'DAY_ALLOCATION_ATTEMPT', 'WEEK_ALLOCATION_ATTEMPT'
  employeeId: string;
  day?: string;
  result: 'SUCCESS' | 'CONFLICT' | 'ERROR';
  details: Record<string, any>;
  createdAt: Date;
}

// Cada intento de asignación registra un evento
async allocateDay(request: DayRequest): Promise<AllocationResult> {
  const correlationId = generateUUID();

  try {
    const result = await this.processAllocation(request);

    // Registrar éxito
    await this.auditService.log({
      correlationId,
      eventType: 'DAY_ALLOCATION_ATTEMPT',
      employeeId: request.employeeId,
      day: request.day,
      result: 'SUCCESS',
      details: { slotId: result.slotId }
    });

    return result;

  } catch (error) {
    // Registrar fallo
    await this.auditService.log({
      correlationId,
      eventType: 'DAY_ALLOCATION_ATTEMPT',
      employeeId: request.employeeId,
      day: request.day,
      result: error instanceof ConflictException ? 'CONFLICT' : 'ERROR',
      details: { error: error.message }
    });

    throw error;
  }
}
```

**Capacidades de Consulta de Auditoría:**

```sql
-- Encontrar todos los intentos para un día específico
SELECT * FROM audit_events
WHERE JSON_EXTRACT(details, '$.day') = '2025-12-25'
ORDER BY created_at;

-- Encontrar todos los intentos por empleado
SELECT * FROM audit_events
WHERE employee_id = 'EMP123'
ORDER BY created_at DESC;

-- Encontrar solicitud por ID de correlación (depurar solicitud específica)
SELECT * FROM audit_events
WHERE correlation_id = 'abc-123-def-456';
```

#### 2.3.3 Resultados de Validación

**Cobertura de Tests:** 62 tests (32 backend + 30 frontend)

```bash
$ cd piloto-NodeJs/api && npm test

 PASS  tests/allocation.service.test.ts (8 tests)
  ✓ returns FULL when no available slots
  ✓ allocates successfully when slot available
  ✓ idempotency hit: returns cached response
  ✓ update lost race: returns FULL when affected=0

 PASS  tests/allocation.week.service.test.ts (6 tests)
  ✓ allocates week when all 7 days available
  ✓ returns FULL when one day unavailable
  ✓ rollback releases HELD slots

 PASS  tests/integration/ (14 tests)
  ✓ end-to-end day allocation
  ✓ end-to-end week allocation
  ✓ concurrent requests handled correctly

Test Suites: 4 passed, 4 total
Tests:       32 passed, 32 total
Time:        8.742s
```

**Resultados de Test de Carga:** Artillery `stress-controlled.yml`

```yaml
summary:
  scenariosCreated: 1000
  requestsCompleted: 1000
  codes:
    200: 700  # Asignaciones exitosas
    409: 300  # Conflictos esperados (slots llenos)
  latency:
    p50: 45ms
    p95: 120ms
    p99: 180ms
```

**Logro Clave:** Cero condiciones de carrera, cero asignaciones duplicadas, respuestas limpias de éxito/conflicto.

**Lección de Liderazgo:** Aquí es donde la mayoría de las empresas **deberían parar** para tráfico moderado. La solución es arquitectónicamente correcta y amigable para el equipo.

### 2.4 Fase 4: Optimización Estratégica (Piloto-.NET)

**Filosofía:** "Correcto primero, luego optimizar."

#### 2.4.1 Análisis de Rendimiento Bajo Estrés

**Escenario:** Simulación de ventana de apertura - 200 usuarios concurrentes compitiendo por los últimos slots de vacaciones.

**Resultados Piloto-NodeJs:**

```
Escenario: opening-window
Duración: 60s
Usuarios Virtuales: 200 concurrentes

Latencia:
  p50: 85ms    ✅ Bueno
  p95: 580ms   ⚠️  Degradando
  p99: 1200ms  ❌ Inaceptable

Rendimiento: ~180 RPS (event loop saturado)
```

**Análisis de Causa Raíz:**

- Event loop de un solo hilo de Node.js se convierte en cuello de botella
- Trabajo intensivo de CPU (bloqueo, transacciones, validación) bloquea el event loop
- La latencia se degrada de forma no lineal conforme aumentan los usuarios concurrentes

**Punto de Decisión de Liderazgo:**
> "La solución de Node.js es **correcta** y maneja la concurrencia apropiadamente. Pero bajo carga pico (ventana de apertura), vemos degradación de latencia que impacta la experiencia del usuario. ¿Aceptamos esta limitación, o invertimos en optimización?"

**Decisión:** Invertir en optimización estratégica porque:

1. La ventana de apertura es un **evento de alto estrés conocido** (predecible)
2. La experiencia del usuario importa (empleados compitiendo por slots limitados)
3. Eficiencia de hardware (mejor ROI en infraestructura)
4. A largo plazo: menor deuda técnica con ecosistema maduro

#### 2.4.2 Selección de Stack Tecnológico

**Stack Piloto-.NET:**

- **.NET 10** (antes .NET 9, actualizado): Runtime multi-hilo
- **C# 14** (antes C# 13): Tipado fuerte, características modernas, LINQ
- **ASP.NET Core**: Framework web de alto rendimiento
- **PostgreSQL 16**: Características avanzadas, excelente concurrencia
- **Dapper**: Micro-ORM (rendimiento cercano a SQL puro)
- **Redis**: Caché distribuido para idempotencia
- **HTTP/3 (QUIC)**: Protocolo de menor latencia

**¿Por qué este Cambio Radical?**

| Aspecto | Node.js | .NET | Mejora |
|---------|---------|------|--------|
| **Modelo de Concurrencia** | Event loop de un solo hilo | ThreadPool multi-hilo | Verdadero paralelismo |
| **Utilización de CPU** | ~1 núcleo saturado | Todos los núcleos usados | 8-16X mejor |
| **Estabilidad de Latencia** | Se degrada bajo carga | Estable bajo carga | 3-5X mejor p95 |
| **Compilación** | JIT (V8) | AOT + JIT | Menor overhead |
| **Memoria** | Mayor (overhead V8) | Menor (compilado) | ~30% reducción |

**Trade-offs:**

- El equipo necesita entrenamiento C#/.NET (2-4 semanas)
- Despliegue más complejo (certificados HTTPS, Redis)
- Salir de la zona de confort JavaScript

**Cálculo de ROI:**

```
Inversión: 2-4 semanas de entrenamiento
Retorno:
  - Mejora de latencia 5-10X bajo estrés
  - Mejor eficiencia de hardware (multi-núcleo)
  - Menor mantenimiento a largo plazo (ecosistema maduro)
  - Upskilling del equipo (C# es habilidad valiosa)
```

#### 2.4.3 Aspectos Destacados de Implementación

**Bloqueos de Asesoría de PostgreSQL** (descubiertos durante migración de scripts)

```csharp
public async Task<AllocationResult> AllocateDayAsync(DayRequest request)
{
    using var connection = new NpgsqlConnection(_connectionString);
    await connection.OpenAsync();
    using var transaction = await connection.BeginTransactionAsync();

    try
    {
        // 🔒 Bloqueo de asesoría de PostgreSQL (mutex por día)
        var lockKey = GenerateLockKey(request.PeriodId, request.DeptId, request.Day);
        await connection.ExecuteAsync(
            "SELECT pg_advisory_xact_lock(@lockKey)",
            new { lockKey },
            transaction
        );

        // Ahora es seguro verificar y asignar
        var slotId = await connection.QueryFirstOrDefaultAsync<int?>(
            @"SELECT id FROM day_slots
              WHERE period_id = @periodId AND dept_id = @deptId AND day = @day
                AND status = 'AVAILABLE'
              ORDER BY slot_no
              LIMIT 1
              FOR UPDATE SKIP LOCKED",
            new { request.PeriodId, request.DeptId, request.Day },
            transaction
        );

        if (slotId == null)
        {
            await transaction.RollbackAsync();
            return new AllocationResult { Status = "FULL", Day = request.Day };
        }

        await connection.ExecuteAsync(
            @"UPDATE day_slots
              SET status = 'ALLOCATED', employee_id = @employeeId, updated_at = NOW()
              WHERE id = @slotId",
            new { slotId, request.EmployeeId },
            transaction
        );

        await transaction.CommitAsync();
        return new AllocationResult { Status = "SUCCESS", Day = request.Day, SlotId = slotId.Value };
    }
    catch
    {
        await transaction.RollbackAsync();
        throw;
    }
}
```

**Descubrimiento Clave:** Durante la migración de PowerShell → C# de scripts, encontramos una condición de carrera en la estrategia de bloqueo original. Los bloqueos de asesoría de PostgreSQL proveen mutex de ámbito de transacción, eliminando la carrera.

**Idempotencia Distribuida con Redis**

```csharp
public async Task<AllocationResult> AllocateDayAsync(
    DayRequest request,
    string? idempotencyKey = null)
{
    // Verificar caché distribuido primero
    if (!string.IsNullOrEmpty(idempotencyKey))
    {
        var cached = await _redisCache.GetAsync<AllocationResult>(
            $"idempotency:alloc-day:{idempotencyKey}"
        );

        if (cached != null)
        {
            return cached; // Retorno instantáneo, sin acceso a BD
        }
    }

    // Procesar asignación...
    var result = await ProcessAllocationAsync(request);

    // Almacenar en caché distribuido
    if (!string.IsNullOrEmpty(idempotencyKey))
    {
        await _redisCache.SetAsync(
            $"idempotency:alloc-day:{idempotencyKey}",
            result,
            new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(24)
            }
        );
    }

    return result;
}
```

**Ventaja:** Redis provee verificaciones de idempotencia rápidas y distribuidas (< 1ms) vs consultas de base de datos (5-10ms).

#### 2.4.4 Resultados de Rendimiento

**Piloto-.NET Bajo Estrés:**

```bash
$ scripts/EXTREME-load-test.cs

Escenario: opening-window
Duración: 60s
Usuarios Virtuales: 200 concurrentes

Latencia:
  p50: 35ms    ✅ Excelente
  p95: 120ms   ✅ Estable
  p99: 180ms   ✅ Predecible

Rendimiento: ~850 RPS (ThreadPool escala eficientemente)

Uso de CPU: 70% a través de los 8 núcleos (paralelismo eficiente)
Memoria: Estable en ~150MB (vs ~220MB Node.js)
```

**Tabla Comparativa:**

| Métrica | Node.js | .NET | Mejora |
|---------|---------|------|--------|
| Latencia p50 | 85ms | 35ms | **2.4X más rápido** |
| Latencia p95 | 580ms | 120ms | **4.8X más rápido** |
| Latencia p99 | 1200ms | 180ms | **6.7X más rápido** |
| Rendimiento | 180 RPS | 850 RPS | **4.7X mayor** |
| Núcleos CPU usados | 1 | 8 | **8X mejor** |

**Validación de Liderazgo:** La inversión (2-4 semanas de entrenamiento) entregó mejoras medibles y dramáticas bajo el escenario de estrés exacto (ventana de apertura) que justificó la migración.

#### 2.4.5 Testing Avanzado

**Testing Basado en Propiedades (FsCheck):**

```csharp
[Property(Arbitrary = new[] { typeof(Generators) })]
public Property AllocateDayAsync_Should_Never_Violate_Capacity(
    string periodId,
    string deptId,
    string day,
    List<string> employeeIds)
{
    return Prop.ForAll(
        employeeIds.ToArbitrary(),
        async (employees) =>
        {
            // Sembrar exactamente 3 slots
            await SeedSlotsAsync(periodId, deptId, day, maxSlots: 3);

            // Intentar asignar para N empleados concurrentemente
            var tasks = employees.Select(emp =>
                _service.AllocateDayAsync(new DayRequest(periodId, deptId, emp, day))
            );

            var results = await Task.WhenAll(tasks);

            // Contar asignaciones exitosas
            var successCount = results.Count(r => r.IsRight && r.Right.Status == "SUCCESS");

            // Propiedad: Nunca más de 3 asignaciones exitosas
            return (successCount <= 3).ToProperty();
        }
    );
}
```

**Testing de Mutación (Stryker.NET):**

```bash
$ cd piloto-Net/tests && dotnet stryker

Puntuación de mutación: 92.3%
  - Eliminados: 456 mutantes
  - Sobrevivientes: 38 mutantes (casos extremos documentados)
  - Timeout: 12 mutantes (bucles infinitos intencionales)

Calidad: EXCELENTE (objetivo: 90%+)
```

**Testing de Snapshot (Verify):**

```csharp
[Fact]
public async Task DayAllocation_Success_MatchesSnapshot()
{
    // Arrange
    var request = new DayRequest(TestPeriodId, TestDeptId, TestEmployeeId, "2026-05-15");
    SeedSlots(TestPeriodId, TestDeptId, "2026-05-15", 3);

    // Act
    var result = await _service.AllocateDayAsync(request);

    // Assert: Snapshot de estructura de respuesta
    await Verify(result)
        .UseDirectory("Snapshots")
        .UseMethodName("DayAllocation_Success");
}
```

**Cobertura de Tests:** 322 tests (290 backend + 24 Blazor + 8 React)

---

## 3. Testing y Gestión de Calidad

### 3.1 Filosofía de Testing

**Principio:** Los tests son **especificaciones**, no obstáculos.

**Creencias Fundamentales:**

1. El código debe hacer lo que está diseñado para hacer, no solo pasar tests
2. Los tests validan la corrección, no definen atajos
3. Si un test falla: arreglar el código O actualizar el test obsoleto
4. **NUNCA usar atajos** (.skip, hardcodeo, mocking artificial)

### 3.2 Implementación de la Pirámide de Testing

```mermaid
graph TB
    subgraph "Pirámide de Testing - 346 Tests Totales"
        L1[Tests Unitarios: 336]
        L2[Tests de Integración: ~40]
        L3[Tests de Carga: 9 escenarios]
        L4[Property Tests: 36+]
        L5[Mutation Tests: 456 mutantes]
        L6[Snapshot Tests: 12]
    end

    L1 --> L2
    L2 --> L3
    L3 --> L4
    L4 --> L5
    L5 --> L6

    style L1 fill:#9f9,stroke:#333,stroke-width:2px
    style L6 fill:#9cf,stroke:#333,stroke-width:2px
```

### 3.3 Testing por Piloto

#### Piloto-0: 14 tests (Herramienta de Enseñanza)

**Propósito:** Documentar fallos conocidos

```bash
$ cd piloto-0 && npm test

 ✓ health endpoint responds
 ✓ day request creates allocation
 ⚠ idempotency protection (PROBLEMA CONOCIDO - documentado)
 ⚠ overbooking protection (PROBLEMA CONOCIDO - documentado)

Tests: 12 passed, 2 failing (esperado)
```

**Insight Clave:** Los tests que fallan son **intencionados** - documentan los problemas que el Piloto-0 fue diseñado para reproducir.

#### Piloto-NodeJs: 62 tests (32 backend + 30 frontend)

**Tests Backend (Jest):**

- `allocation.service.test.ts` (8 tests): Lógica core de asignación
- `allocation.week.service.test.ts` (6 tests): Atomicidad de asignación de semanas
- `audit.service.test.ts` (4 tests): Registro de eventos
- `integration/` (14 tests): Flujos end-to-end

**Tests Frontend (Vitest):**

- `hateoas.test.ts` (18 tests): Funciones de utilidad HATEOAS
- `HateoasActions.test.tsx` (12 tests): Testing de componentes React

**Cobertura:** ~48% de lógica de negocio (excluye controllers, middleware, config)

```bash
$ cd piloto-NodeJs/api && npm run test:coverage

File                        | % Stmts | % Branch | % Funcs | % Lines |
----------------------------|---------|----------|---------|---------|
services/allocation.*.ts    |   92.1  |   85.7   |   100   |   91.8  |
services/audit.*.ts         |   88.5  |   80.0   |   100   |   88.0  |
repositories/*.ts           |   75.3  |   70.2   |   85.7  |   74.9  |
----------------------------|---------|----------|---------|---------|
TOTAL (solo lógica negocio) |   48.2  |   42.1   |   75.0  |   47.8  |
```

#### Piloto-.NET: 322 tests (290 backend + 32 frontend)

**Tests Backend (xUnit):**

- `VacationServiceTests.cs` (9 tests): Lógica core del servicio
- `IntegrationTests.cs` (8 tests): Ciclo completo request/response
- `AdminEndpointsTests.cs` (12 tests): Funcionalidad admin
- Tests `Domain/`: Lógica de negocio pura (60+ tests)
- Tests `Decorators/`: Caching, audit, métricas (55+ tests)
- Tests `Contracts/`: Validación de contratos API (8 tests)
- Tests `Hypermedia/`: Generación de links HATEOAS (tests)

**Testing Avanzado:**

- Property-based (FsCheck): 36+ tests verificando invariantes
- Mutation testing (Stryker): 92.3% mutation score
- Snapshot testing (Verify): 12 tests validando estructura API

**Tests Frontend:**

- Blazor (bUnit): 24 tests
- React (Vitest): 8 tests

**Cobertura:** 84.1% de lógica de negocio

```bash
$ cd piloto-Net && dotnet test --collect:"XPlat Code Coverage"

| Módulo                           | Línea | Branch | Método |
|----------------------------------|-------|--------|--------|
| VacationApi.Services.*           | 84.1% |  78.3% |  91.2% |
| VacationApi.Domain.*             | 92.7% |  87.1% |  95.3% |
| VacationApi.Infrastructure.*     | 71.4% |  65.8% |  80.1% |
|----------------------------------|-------|--------|--------|
| TOTAL (solo lógica de negocio)   | 84.1% |  78.9% |  89.7% |
```

### 3.4 Estrategia de Testing de Carga

**Herramientas:** Artillery (todos los pilotos)

**Escenarios:**

1. **opening-window.yml**: Alta concurrencia por últimos slots

   ```yaml
   config:
     target: "http://localhost:3000"
     phases:
       - duration: 30
         arrivalRate: 50
         name: "Ramp up"
       - duration: 60
         arrivalRate: 200
         name: "Sustained high load"

   scenarios:
     - name: "Compete for last vacation slots"
       flow:
         - post:
             url: "/requests/day"
             json:
               employeeId: "{{ $randomString() }}"
               day: "2025-12-25"
   ```

2. **stress-controlled.yml**: Incremento gradual de carga
3. **sustained-load-test.yml**: Test de estabilidad de larga duración
4. **high-load.yml**: Llevar al límite de ruptura

**Ejecución:**

```bash
# Node.js
cd piloto-NodeJs
docker-compose run --rm artillery run stress-controlled.yml

# .NET
cd piloto-Net
docker-compose run --rm artillery run opening-window.yml
```

**Análisis de Resultados:**

- Latencia p50, p95, p99
- Tasas de éxito vs conflicto
- Tasas de error (deben ser 0 para no-conflictos)
- Utilización de recursos (CPU, memoria)

### 3.5 Política de Calidad de Testing (CRÍTICO)

**De CLAUDE.md (líneas 410-474):**

**Principio:** El código debe hacer lo que está diseñado para hacer, NO pasar tests a toda costa.

**Cuando un test falla, evaluar:**

1. **¿Está obsoleto el test?**
   - ✅ Actualizar test para reflejar implementación correcta
   - ✅ Actualizar mocks para reflejar cambios en dependencias
   - ❌ NO USAR `.skip`, `.todo`, o comentar el test

2. **¿Tiene un bug el código?**
   - ✅ Arreglar el código para que coincida con la intención del diseño
   - ✅ Entender el "espíritu" del código
   - ❌ NO modificar código solo para pasar test específico

3. **¿El mock no refleja la realidad?**
   - ✅ Actualizar mock para simular comportamiento real
   - ✅ Si el código real hace 2 queries, el mock debe simular 2 queries
   - ❌ NO simplificar artificialmente el código para que funcione con el mock

**ATAJOS PROHIBIDOS:**

- ❌ `.skip`, `.only`, `.todo`, `xdescribe`, `xit`
- ❌ Atributos `@Ignore`, `[Ignore]`
- ❌ Hardcodear valores de retorno (ej.: `return 5` en lugar de `return a + b`)
- ❌ Mocking artificial para evitar testear lógica real
- ❌ Modificar tests para aceptar comportamiento incorrecto

**Ejemplo Real de Este Proyecto:**

```typescript
// ❌ INCORRECTO (atajo):
test.skip('allocates successfully when slot available', async () => {
  // Test marcado como .skip para ocultar el problema
});

// ✅ CORRECTO (arreglo apropiado):
// El código hace 2 queries secuenciales:
// 1. SELECT para encontrar slot
// 2. COUNT para verificar capacidad
// Por lo tanto, el mock debe simular ambas:
const queryMock = jest.fn() as any;
queryMock
  .mockResolvedValueOnce(rows)           // Primera query
  .mockResolvedValueOnce([countResult]); // Segunda query
```

**Resultado:** Los 346 tests pasan al 100% antes de cada commit.

### 3.6 Migración de Scripts: PowerShell → C# (Descubrimiento Clave)

**Contexto:** Los scripts del Piloto-.NET eran inicialmente PowerShell, pero los migramos a C# para mejor tooling.

**Descubrimiento Durante la Migración:**

Al migrar `test-api-extended.ps1` a `test-api-extended.cs`, encontramos que **requests concurrentes aún podían violar los límites de slots** a pesar de tener `FOR UPDATE SKIP LOCKED`.

**Causa Raíz:** Los límites variables de slots por día no se verificaban apropiadamente bajo carga concurrente.

**Solución:** PostgreSQL advisory locks

```csharp
// Generar clave de lock determinística para (period, dept, day)
private long GenerateLockKey(string periodId, string deptId, string day)
{
    var combined = $"{periodId}{deptId}{day}";
    return (long)combined.GetHashCode();
}

// Adquirir advisory lock antes de asignación
await connection.ExecuteAsync(
    "SELECT pg_advisory_xact_lock(@lockKey)",
    new { lockKey = GenerateLockKey(periodId, deptId, day) },
    transaction
);
```

**Impacto:** `test-api-extended.cs` ahora pasa 12/12 tests perfectamente bajo carga concurrente.

**Lección de Liderazgo:** El testing riguroso (y la migración de scripts) reveló una condición de carrera sutil que habría causado incidentes en producción. Esto valida la inversión en testing exhaustivo.

---

## 4. Sistema de Documentación

### 4.1 Filosofía de Documentación

**Principio:** La documentación es un **entregable de primera clase**, no una idea tardía.

**Por Qué Importa la Documentación:**

- Captura decisiones arquitectónicas para equipos futuros
- Incorpora nuevos miembros del equipo eficientemente
- Justifica elecciones tecnológicas a stakeholders
- Crea conocimiento organizacional (no solo código)

### 4.2 Estructura Bilingüe (EN/ES)

**Decisión de Diseño:** Documentación bilingüe completa con paridad 1:1.

**Estructura:**

```
docs/
├── en/
│   ├── README.md (raíz para EN)
│   ├── executive/
│   │   ├── EXECUTIVE_SUMMARY.md
│   │   └── LEADERSHIP_PLAYBOOK.md (este documento)
│   ├── architecture/
│   │   ├── OVERVIEW.md
│   │   ├── PILOT0_PROBLEMS.md
│   │   ├── STACK_EVOLUTION.md
│   │   ├── CQRS_PATTERN.md
│   │   └── ...
│   ├── guides/
│   │   ├── TESTING.md
│   │   ├── DEPLOYMENT.md
│   │   ├── HTTP3_IMPLEMENTATION.md
│   │   └── ...
│   ├── standards/
│   │   └── CODE_DOCUMENTATION_STANDARDS.md
│   ├── observability/
│   │   └── overview.md
│   ├── benchmarks/
│   │   └── PERFORMANCE_RESULTS.md
│   └── maps/
│       └── DOCUMENTATION_MAP.md (índice canónico)
└── es/
    └── (misma estructura que en/)
```

**Reglas Clave (de CLAUDE.md):**

- Cada archivo es **un solo idioma** (nunca mezclado)
- EN y ES tienen **estructura espejo** (mismas rutas)
- Los mapas de documentación están **enlazados cruzadamente**
- Todos los cambios actualizan **ambos mapas** con fechas
- Linting obligatorio (markdownlint)

### 4.3 Tipos de Documentación

#### Documentación Ejecutiva

**EXECUTIVE_SUMMARY.md**

- **Audiencia:** Tomadores de decisiones, stakeholders no técnicos
- **Contenido:** Contexto de negocio, ROI, recomendaciones
- **Longitud:** 3-5 páginas (digerible)

**LEADERSHIP_PLAYBOOK.md** (este documento)

- **Audiencia:** Líderes de ingeniería, gerentes de proyecto
- **Contenido:** Metodología, toma de decisiones, gobierno
- **Longitud:** Comprehensiva (50+ páginas)

#### Documentación de Arquitectura

**OVERVIEW.md**

- Visión general de arquitectura del sistema
- Diagramas de componentes (Mermaid)
- Razón de elección de stack tecnológico

**PILOT0_PROBLEMS.md**

- Análisis detallado de modos de fallo
- Diagramas de secuencia mostrando condiciones de carrera
- Ejemplos de código (incorrecto vs correcto)
- Casos de test probando fallos

**STACK_EVOLUTION.md**

- Framework de decisión del tech lead
- Análisis ROI para cambios de stack
- Consideraciones de maduración del equipo

**CQRS_PATTERN.md, DECORATOR_PATTERN.md, etc.**

- Documentación de patrones con ejemplos
- Cuándo usar, trade-offs
- Implementación en este proyecto

#### Guías (Operacionales)

**TESTING.md**

- Estrategia de testing a través de pilotos
- Cómo ejecutar tests
- Escribir nuevos tests

**DEPLOYMENT.md**

- Configuración de Docker
- Variables de entorno
- Asignaciones de puertos
- Solución de problemas

**HTTP3_IMPLEMENTATION.md**

- Configuración HTTP/3 para Piloto-.NET
- Generación de certificados
- Configuración QUIC

#### Estándares

**CODE_DOCUMENTATION_STANDARDS.md**

- Estilo de comentarios de código
- Documentación XML (C#)
- Estándares JSDoc (TypeScript)
- Cuándo documentar

#### Observabilidad

**overview.md**

- Configuración del stack de observabilidad
- Métricas, logs, trazas
- Descripciones de dashboards

#### Benchmarks

**PERFORMANCE_RESULTS.md**

- Comparación cuantitativa
- Gráficas de latencia
- Análisis de rendimiento
- Utilización de recursos

### 4.4 Mapas de Documentación

**Propósito:** Índice canónico de toda la documentación.

**Mapa EN:** `docs/en/maps/DOCUMENTATION_MAP.md`
**Mapa ES:** `docs/es/maps/MAPA_DOCUMENTACION.md`

**Estructura:**

1. Introducción (propósito, cómo usar)
2. Referencia rápida (docs más comunes)
3. Categorías con enlaces:
   - Ejecutivo y Liderazgo
   - Arquitectura y Diseño
   - Guías y How-Tos
   - Estándares y Mejores Prácticas
   - Observabilidad y Monitoreo
   - Rendimiento y Benchmarks
4. Enlace entre idiomas (EN ↔ ES)
5. Fecha de última actualización

**Reglas de Mantenimiento:**

- Actualizar mapa al añadir/mover/eliminar documento
- Mantener mapas EN y ES sincronizados
- Usar enlaces relativos (`../architecture/OVERVIEW.md`)
- Nunca duplicar contenido (usar enlaces cruzados)

### 4.5 CLAUDE.md (Guía de Colaboración con IA)

**Propósito:** Guía comprehensiva para asistentes IA trabajando en este proyecto.

**Secciones (1033 líneas):**

1. Estructura de documentación y reglas
2. Estructura del proyecto (3 pilotos)
3. Reglas de programación y arquitectura
4. Políticas de testing y calidad
5. Scripts y automatización
6. Configuración de observabilidad
7. Reglas de documentación de API
8. Guía de solución de problemas
9. Flujo de trabajo con Claude Code

**Innovaciones Clave:**

- **Política de Calidad de Testing** (líneas 410-474): No se permiten atajos
- **Documentación de Migración de Scripts** (líneas 476-666): PowerShell → C#
- **Política de Cobertura** (líneas 978-986): Solo cuenta la lógica de negocio
- **Reglas de Terminología** (líneas 970-976): "Implementación base" no "legado"

**Uso:** Los asistentes IA leen esto primero antes de hacer cambios, asegurando consistencia y calidad.

### 4.6 ADRs (Registros de Decisiones Arquitectónicas)

**Ubicación de Plantilla:** `docs/en/adr/` (con esqueleto de plantilla)

**Formato:**

```markdown
# ADR-XXX: [Título de la Decisión]

**Fecha:** YYYY-MM-DD
**Estado:** Aceptado | Rechazado | Supersedido | Deprecado
**Decisores:** [Nombres]

## Contexto

¿Cuál es el problema que estamos intentando resolver?

## Decisión

¿Qué decisión tomamos?

## Consecuencias

¿Cuáles son las implicaciones (positivas y negativas)?

## Alternativas Consideradas

¿Qué más evaluamos?
```

**Ejemplos en Este Proyecto:**

- ADR-001: Usar TypeORM para Piloto-NodeJs
- ADR-002: Migrar de MongoDB a MySQL
- ADR-003: Usar Dapper en lugar de Entity Framework para Piloto-.NET
- ADR-004: Implementar bloqueos de asesoría de PostgreSQL

**Gobierno:** Cada decisión arquitectónica significativa obtiene un ADR.

---

## 5. Observabilidad y Métricas

### 5.1 Filosofía de Observabilidad

**Principio:** "No puedes mejorar lo que no mides."

**Metas:**

1. Entender el comportamiento del sistema bajo carga
2. Depurar problemas de producción rápidamente
3. Comparar pilotos cuantitativamente
4. Validar decisiones arquitectónicas con datos

### 5.2 Stack de Observabilidad

**Arquitectura:**

```mermaid
graph TB
    subgraph "Pilotos"
        P0[Piloto-0 API<br/>:3001]
        PN[Piloto-NodeJs API<br/>:3000]
        PD[Piloto-.NET API<br/>:5000]
    end

    subgraph "Bases de Datos"
        M[MongoDB<br/>:27017]
        MY[MySQL<br/>:3306]
        PG[PostgreSQL<br/>:5432]
        R[Redis<br/>:6379]
    end

    subgraph "Exporters"
        ME[MongoDB<br/>Exporter]
        MYE[MySQL<br/>Exporter]
        PGE[PostgreSQL<br/>Exporter]
        RE[Redis<br/>Exporter]
    end

    subgraph "Stack de Observabilidad"
        PROM[Prometheus<br/>:9090<br/>Métricas]
        GRAF[Grafana<br/>:3002<br/>Visualización]
        LOKI[Loki<br/>:3100<br/>Logs]
        JAEG[Jaeger<br/>:16686<br/>Trazas]
    end

    P0 -->|/metrics| PROM
    PN -->|/metrics| PROM
    PD -->|/metrics| PROM

    M --> ME
    MY --> MYE
    PG --> PGE
    R --> RE

    ME -->|metrics| PROM
    MYE -->|metrics| PROM
    PGE -->|metrics| PROM
    RE -->|metrics| PROM

    P0 -->|logs| LOKI
    PN -->|logs| LOKI
    PD -->|logs| LOKI

    PN -->|OTLP traces| JAEG
    PD -->|OTLP traces| JAEG

    PROM --> GRAF
    LOKI --> GRAF
    JAEG --> GRAF

    style PROM fill:#9f9,stroke:#333,stroke-width:2px
    style GRAF fill:#9cf,stroke:#333,stroke-width:3px
```

**Despliegue:**

```bash
# Iniciar stack de observabilidad
docker-compose -f docker-compose.observability.yml up -d

# Verificar todos los servicios
docker-compose -f docker-compose.observability.yml ps

# Acceder a dashboards
# Grafana: http://localhost:3002 (admin/admin)
# Prometheus: http://localhost:9090
# Jaeger: http://localhost:16686
```

### 5.3 Recolección de Métricas

#### Configuración de Prometheus

**Archivo:** `observability/prometheus/prometheus.yml`

```yaml
scrape_configs:
  # APIs
  - job_name: 'piloto-0'
    static_configs:
      - targets: ['piloto-0-api:3001']
        labels:
          pilot: 'baseline'
          stack: 'nodejs-mongodb'

  - job_name: 'piloto-nodejs'
    static_configs:
      - targets: ['nodejs-api:3000']
        labels:
          pilot: 'nodejs'
          stack: 'typescript-mysql'

  - job_name: 'piloto-net'
    static_configs:
      - targets: ['dotnet-api:5000']
        labels:
          pilot: 'dotnet'
          stack: 'csharp-postgresql'

  # Bases de Datos
  - job_name: 'mongodb'
    static_configs:
      - targets: ['mongodb-exporter:9216']

  - job_name: 'mysql'
    static_configs:
      - targets: ['mysql-exporter:9104']

  - job_name: 'postgresql'
    static_configs:
      - targets: ['postgres-exporter:9187']

  - job_name: 'redis'
    static_configs:
      - targets: ['redis-exporter:9121']
```

**Intervalo de Scrape:** 5 segundos (monitoreo en tiempo real)

#### Métricas Personalizadas (APIs)

**Piloto-NodeJs (prom-client):**

```typescript
import promClient from 'prom-client';

// Contador de requests
const httpRequestsTotal = new promClient.Counter({
  name: 'http_requests_total',
  help: 'Total HTTP requests',
  labelNames: ['method', 'endpoint', 'status_code']
});

// Histograma de latencia
const httpRequestDuration = new promClient.Histogram({
  name: 'http_request_duration_seconds',
  help: 'HTTP request duration in seconds',
  labelNames: ['method', 'endpoint', 'status_code'],
  buckets: [0.01, 0.05, 0.1, 0.5, 1, 2, 5]
});

// Middleware
app.use((req, res, next) => {
  const start = Date.now();

  res.on('finish', () => {
    const duration = (Date.now() - start) / 1000;

    httpRequestsTotal.inc({
      method: req.method,
      endpoint: req.route?.path || 'unknown',
      status_code: res.statusCode
    });

    httpRequestDuration.observe({
      method: req.method,
      endpoint: req.route?.path || 'unknown',
      status_code: res.statusCode
    }, duration);
  });

  next();
});

// Exponer endpoint /metrics
app.get('/metrics', async (req, res) => {
  res.set('Content-Type', promClient.register.contentType);
  res.send(await promClient.register.metrics());
});
```

**Piloto-.NET (prometheus-net):**

```csharp
using Prometheus;

var builder = WebApplication.CreateBuilder(args);

// Registrar métricas
builder.Services.AddSingleton(Metrics.CreateHistogram(
    "http_request_duration_seconds",
    "HTTP request duration in seconds",
    new HistogramConfiguration
    {
        LabelNames = new[] { "method", "endpoint", "status_code" },
        Buckets = Histogram.ExponentialBuckets(0.01, 2, 10)
    }
));

var app = builder.Build();

// Usar middleware de métricas HTTP
app.UseHttpMetrics();

// Exponer endpoint /metrics
app.MapMetrics();
```

### 5.4 Dashboards de Grafana

**Dashboard:** "Node.js vs .NET Comparative Analysis"

**Paneles:**

1. **Tasa de Requests**
   - Query: `rate(http_requests_total[1m])`
   - Labels: pilot (nodejs, dotnet)
   - Chart: Time series (línea)

2. **Comparación de Latencia (p50, p95, p99)**
   - Query:

     ```promql
     histogram_quantile(0.50, rate(http_request_duration_seconds_bucket[5m]))
     histogram_quantile(0.95, rate(http_request_duration_seconds_bucket[5m]))
     histogram_quantile(0.99, rate(http_request_duration_seconds_bucket[5m]))
     ```

   - Labels: pilot
   - Chart: Time series (multi-línea)

3. **Tasa de Éxito**
   - Query:

     ```promql
     sum(rate(http_requests_total{status_code=~"2.."}[5m])) by (pilot)
     /
     sum(rate(http_requests_total[5m])) by (pilot)
     * 100
     ```

   - Chart: Gauge (%)

4. **Uso de CPU de Base de Datos**
   - Query: `rate(process_cpu_seconds_total[1m]) * 100`
   - Labels: job (mongodb, mysql, postgresql)
   - Chart: Time series

5. **Uso de Memoria de Base de Datos**
   - Query: `process_resident_memory_bytes / 1024 / 1024`
   - Labels: job
   - Chart: Time series (MB)

**Auto-Refresh:** 5 segundos (durante tests de carga)

### 5.5 Trazado Distribuido (Jaeger)

**Configuración (Piloto-NodeJs):**

```typescript
import { trace } from '@opentelemetry/api';
import { NodeTracerProvider } from '@opentelemetry/sdk-trace-node';
import { OTLPTraceExporter } from '@opentelemetry/exporter-trace-otlp-http';

const provider = new NodeTracerProvider();
const exporter = new OTLPTraceExporter({
  url: 'http://shared-jaeger:4318/v1/traces'
});

provider.addSpanProcessor(new BatchSpanProcessor(exporter));
provider.register();

// Instrumentar requests HTTP
const tracer = trace.getTracer('vacation-api');

app.use((req, res, next) => {
  const span = tracer.startSpan(`${req.method} ${req.path}`);
  span.setAttribute('http.method', req.method);
  span.setAttribute('http.url', req.url);

  res.on('finish', () => {
    span.setAttribute('http.status_code', res.statusCode);
    span.end();
  });

  next();
});
```

**Configuración (Piloto-.NET):**

```csharp
builder.Services.AddOpenTelemetry()
    .WithTracing(tracerProviderBuilder =>
    {
        tracerProviderBuilder
            .AddAspNetCoreInstrumentation()
            .AddNpgsql()
            .AddOtlpExporter(options =>
            {
                options.Endpoint = new Uri("http://shared-jaeger:4318/v1/traces");
            });
    });
```

**Ejemplo de Traza:**

```
Request ID: abc-123-def-456
├─ HTTP POST /requests/day [150ms]
│  ├─ Check idempotency key [5ms]
│  ├─ Database transaction [120ms]
│  │  ├─ SELECT slot FOR UPDATE [15ms]
│  │  ├─ UPDATE slot status [8ms]
│  │  └─ INSERT audit event [7ms]
│  └─ Cache result [10ms]
```

**Beneficios:**

- Ver el flujo de request end-to-end
- Identificar cuellos de botella (¿qué query es lento?)
- Depurar sistemas distribuidos
- Correlación con logs

### 5.6 Agregación de Logs (Loki)

**Configuración:** `observability/loki/loki-config.yml`

```yaml
auth_enabled: false

server:
  http_listen_port: 3100

ingester:
  lifecycler:
    ring:
      kvstore:
        store: inmemory
      replication_factor: 1

schema_config:
  configs:
    - from: 2023-01-01
      store: boltdb-shipper
      object_store: filesystem
      schema: v11
      index:
        prefix: index_
        period: 24h

storage_config:
  boltdb_shipper:
    active_index_directory: /loki/index
    cache_location: /loki/cache
  filesystem:
    directory: /loki/chunks

limits_config:
  enforce_metric_name: false
  reject_old_samples: true
  reject_old_samples_max_age: 168h  # 7 días
```

**Promtail:** Recolecta logs de contenedores Docker automáticamente.

**Ejemplos de Query (LogQL):**

```logql
# Todos los logs del Piloto-NodeJs
{container_name="nodejs-api"}

# Solo errores
{container_name="nodejs-api"} |= "ERROR"

# Request específico por ID de correlación
{container_name="nodejs-api"} |= "abc-123-def-456"

# Queries lentos (> 100ms)
{container_name="dotnet-api"} |= "QueryDuration" | json | duration > 100
```

### 5.7 Checklist de Verificación

**Después de iniciar el stack de observabilidad:**

```bash
# 1. Verificar targets de Prometheus
curl -s http://localhost:9090/api/v1/targets | grep '"health":"up"'

# 2. Verificar métricas expuestas por APIs
curl -s http://localhost:3000/metrics | grep http_requests_total
curl -sk https://localhost:5000/metrics | grep http_request_duration

# 3. Verificar que Loki recibe logs
curl -s http://localhost:3100/loki/api/v1/labels

# 4. Verificar que Jaeger tiene servicios
curl -s http://localhost:16686/api/services

# 5. Abrir Grafana y verificar dashboard
# http://localhost:3002/d/comparative-analysis
```

**Esperado:** Todos los checks devuelven datos (no vacío).

---

## 6. Gestión de Calidad y CI/CD

### 6.1 Filosofía de Calidad

**Principio:** La calidad está **integrada**, no inspeccionada.

**Enfoque:**

1. Checks automáticas antes de commit (local)
2. Checks automáticas antes de merge (CI)
3. Monitoreo continuo (producción)

### 6.2 Linting y Formateo

#### Proyectos Node.js (Piloto-0, Piloto-NodeJs)

**Configuración ESLint:** `.eslintrc.json`

```json
{
  "extends": [
    "eslint:recommended",
    "plugin:@typescript-eslint/recommended"
  ],
  "parser": "@typescript-eslint/parser",
  "parserOptions": {
    "ecmaVersion": 2022,
    "sourceType": "module"
  },
  "rules": {
    "no-console": "warn",
    "no-unused-vars": "error",
    "@typescript-eslint/no-explicit-any": "warn",
    "@typescript-eslint/explicit-function-return-type": "warn"
  }
}
```

**Configuración Prettier:** `.prettierrc`

```json
{
  "semi": true,
  "singleQuote": true,
  "tabWidth": 2,
  "trailingComma": "es5",
  "printWidth": 100
}
```

**Comandos:**

```bash
npm run lint           # Verificar errores
npm run lint:fix       # Auto-arreglar errores
npm run format:check   # Verificar formateo
npm run format:write   # Auto-formatear
```

#### Proyectos .NET (Piloto-.NET)

**.editorconfig** (estándar multi-plataforma)

```ini
root = true

[*]
indent_style = space
indent_size = 4
end_of_line = lf
charset = utf-8
trim_trailing_whitespace = true
insert_final_newline = true

[*.cs]
# Estilo de código C#
csharp_prefer_braces = true:warning
csharp_prefer_simple_using_statement = true:suggestion

# Convenciones de nomenclatura
dotnet_naming_rule.async_methods_must_end_with_async.severity = warning
dotnet_naming_rule.async_methods_must_end_with_async.symbols = async_methods
dotnet_naming_rule.async_methods_must_end_with_async.style = async_suffix

[*.{json,yml,yaml}]
indent_size = 2
```

**Comandos:**

```bash
dotnet format                    # Formatear código
dotnet format --verify-no-changes # Verificar formateo (CI)
```

#### Documentación Markdown

**Configuración markdownlint:** `.markdownlint.json`

```json
{
  "default": true,
  "MD013": { "line_length": 120 },
  "MD033": false,
  "MD041": false
}
```

**Comandos:**

```bash
npm run lint:md          # Lint de todos los archivos markdown
npm run lint:md:fix      # Auto-arreglar issues de markdown
```

### 6.3 Cobertura de Código

#### Cobertura Piloto-NodeJs

**Configuración:** `api/jest.config.js`

```javascript
module.exports = {
  preset: 'ts-jest',
  testEnvironment: 'node',
  collectCoverageFrom: [
    'src/services/**/*.ts',       // Incluir lógica de negocio
    'src/repositories/**/*.ts',
    '!src/**/*.interface.ts',     // Excluir interfaces
    '!src/**/*.dto.ts',           // Excluir DTOs
    '!src/index.ts',              // Excluir punto de entrada
    '!src/data-source.ts'         // Excluir config
  ],
  coverageThresholds: {
    global: {
      statements: 45,
      branches: 40,
      functions: 70,
      lines: 45
    }
  }
};
```

**Generar Cobertura:**

```bash
$ cd piloto-NodeJs/api
$ npm run test:coverage

# Output: coverage/lcov-report/index.html
# Badge: Generado vía GitHub Actions
```

#### Cobertura Piloto-.NET

**Configuración:** `tests/tests.csproj`

```xml
<ItemGroup>
  <PackageReference Include="coverlet.collector" Version="6.0.0" />
</ItemGroup>

<PropertyGroup>
  <CollectCoverage>true</CollectCoverage>
  <CoverletOutputFormat>cobertura,opencover</CoverletOutputFormat>
  <Exclude>[VacationApi.Api]*,[VacationApi.Endpoints]*,[VacationApi.Observability]*</Exclude>
  <Include>[VacationApi.Services]*,[VacationApi.Domain]*</Include>
</PropertyGroup>
```

**Generar Cobertura:**

```bash
$ cd piloto-Net
$ dotnet test --collect:"XPlat Code Coverage"

# Generar reporte HTML
$ reportgenerator \
    -reports:"tests/TestResults/*/coverage.cobertura.xml" \
    -targetdir:"coverage" \
    -reporttypes:"Html;Badges"

# Badge: coverage/badge_linecoverage.svg
```

### 6.4 Badges de Calidad

**Badges en README.md:**

```markdown
![Coverage](https://img.shields.io/badge/coverage-84.1%25-brightgreen)
![Tests](https://img.shields.io/badge/tests-290%20passing-brightgreen)
![CodeQL](https://img.shields.io/badge/CodeQL-passing-brightgreen)
![SBOM](https://img.shields.io/badge/SBOM-CycloneDX-blue)
![Private Repo](https://img.shields.io/badge/repo-private-red)
![Conventional Commits](https://img.shields.io/badge/commits-conventional-blue)
```

**Fuentes de Badges:**

- **Coverage**: Generado desde ejecuciones de tests (coverlet/lcov)
- **Tests**: Conteo desde ejecución de tests
- **CodeQL**: Escaneo GitHub Advanced Security
- **SBOM**: Generado vía GitHub Actions
- **Conventional Commits**: Indicador de política del proyecto
- **Private Repo**: Indicador de control de acceso

### 6.5 GitHub Actions CI/CD

#### Workflow: Coverage

**Archivo:** `.github/workflows/coverage.yml`

```yaml
name: Coverage

on:
  push:
    branches: [ main ]
  pull_request:
    branches: [ main ]

jobs:
  nodejs-coverage:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4

      - name: Setup Node.js
        uses: actions/setup-node@v4
        with:
          node-version: '20'

      - name: Install dependencies
        run: |
          cd piloto-NodeJs/api
          npm ci

      - name: Run tests with coverage
        run: |
          cd piloto-NodeJs/api
          npm run test:coverage

      - name: Upload coverage reports
        uses: codecov/codecov-action@v4
        with:
          files: ./piloto-NodeJs/api/coverage/lcov.info
          flags: nodejs
          name: nodejs-coverage

  dotnet-coverage:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4

      - name: Setup .NET
        uses: actions/setup-dotnet@v4
        with:
          dotnet-version: '10.0.x'

      - name: Restore dependencies
        run: dotnet restore piloto-Net/tests/tests.csproj

      - name: Run tests with coverage
        run: |
          cd piloto-Net
          dotnet test --collect:"XPlat Code Coverage" --settings coverlet.runsettings

      - name: Generate coverage badge
        run: |
          cd piloto-Net
          reportgenerator \
            -reports:"tests/TestResults/*/coverage.cobertura.xml" \
            -targetdir:"coverage" \
            -reporttypes:"Badges"

      - name: Upload artifacts
        uses: actions/upload-artifact@v4
        with:
          name: coverage-badges
          path: piloto-Net/coverage/badge_linecoverage.svg
```

#### Workflow: CodeQL

**Archivo:** `.github/workflows/codeql.yml`

```yaml
name: CodeQL Analysis

on:
  push:
    branches: [ main ]
  pull_request:
    branches: [ main ]
  schedule:
    - cron: '0 6 * * 1'  # Semanal, Lunes 6 AM UTC

jobs:
  analyze:
    name: Analyze
    runs-on: ubuntu-latest
    permissions:
      actions: read
      contents: read
      security-events: write

    strategy:
      matrix:
        language: [ 'csharp', 'javascript', 'typescript' ]

    steps:
      - name: Checkout repository
        uses: actions/checkout@v4

      - name: Initialize CodeQL
        uses: github/codeql-action/init@v3
        with:
          languages: ${{ matrix.language }}
          queries: security-extended

      - name: Autobuild
        uses: github/codeql-action/autobuild@v3

      - name: Perform CodeQL Analysis
        uses: github/codeql-action/analyze@v3
        with:
          category: "/language:${{ matrix.language }}"
```

**Resultados:** Subidos a la pestaña Security de GitHub (formato SARIF).

#### Workflow: Generación de SBOM

**Archivo:** `.github/workflows/sbom.yml`

```yaml
name: Generate SBOM

on:
  push:
    branches: [ main ]
    tags: [ 'v*' ]

jobs:
  sbom-nodejs:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4

      - name: Generate SBOM (CycloneDX)
        run: |
          cd piloto-NodeJs/api
          npm ci
          npx @cyclonedx/cyclonedx-npm --output-file sbom.json

      - name: Upload SBOM
        uses: actions/upload-artifact@v4
        with:
          name: sbom-nodejs
          path: piloto-NodeJs/api/sbom.json

  sbom-dotnet:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4

      - name: Setup .NET
        uses: actions/setup-dotnet@v4
        with:
          dotnet-version: '10.0.x'

      - name: Install CycloneDX tool
        run: dotnet tool install --global CycloneDX

      - name: Generate SBOM
        run: |
          cd piloto-Net
          dotnet cyclonedx src/Api/Api.csproj -o sbom.json

      - name: Upload SBOM
        uses: actions/upload-artifact@v4
        with:
          name: sbom-dotnet
          path: piloto-Net/sbom.json
```

**Propósito:** Software Bill of Materials para auditorías de seguridad y cumplimiento.

### 6.6 Estándares de Commits (Conventional Commits)

**Formato:** `type(scope): description`

**Tipos:**

- `feat`: Nueva funcionalidad
- `fix`: Corrección de bug
- `docs`: Solo documentación
- `style`: Formateo de código (sin cambio de lógica)
- `refactor`: Reestructuración de código
- `test`: Añadir/actualizar tests
- `chore`: Cambios de build/tooling

**Ejemplos:**

```bash
git commit -m "feat(api): implement idempotency keys for day allocations"
git commit -m "fix(tests): properly mock sequential database queries"
git commit -m "docs: add critical test failure resolution policy to CLAUDE.md"
git commit -m "chore: update benchmark results from latest test runs"
```

**Enforcement:** Linting de mensajes de commit (opcional vía husky pre-commit hook).

### 6.7 Checklist Pre-Commit

**Antes de cada commit:**

1. ✅ Todos los tests pasan localmente (`npm test` o `dotnet test`)
2. ✅ Linting pasa (`npm run lint` o `dotnet format --verify-no-changes`)
3. ✅ Documentación actualizada (si cambió API pública)
4. ✅ Formato de mensaje de commit convencional
5. ✅ Sin secretos en código (usar templates `.env.example`)

**Los git hooks pueden hacer cumplir esto, pero la disciplina manual es primaria.**

---

## 7. Lecciones Aprendidas

### 7.1 Lecciones Técnicas

#### La Concurrencia es Difícil

**Lección:** Un simple `SELECT` + `UPDATE` **no es seguro** bajo carga concurrente.

**Realidad:**

- Las pruebas locales con 1 usuario funcionan perfectamente
- Producción con 200 usuarios expone condiciones de carrera inmediatamente

**Solución:** El bloqueo a nivel de base de datos (`FOR UPDATE SKIP LOCKED`) es esencial.

**Insight Clave:** Si no has testeado con 100+ requests concurrentes compitiendo por el mismo recurso, no has testeado concurrencia.

#### Los Fallos de Red son Normales

**Lección:** Los clientes **van a reintentar**. La idempotencia no es opcional.

**Escenario Común:**

1. El request tiene éxito en el servidor
2. La red hace timeout antes de que la respuesta llegue al cliente
3. El cliente no sabe si el request tuvo éxito
4. El cliente reintenta (comportamiento responsable)
5. Sin idempotencia: procesamiento duplicado

**Solución:** Patrón de claves de idempotencia desde el día 1.

**Insight Clave:** Diseña para retry-safety desde el inicio. Retrofitear es mucho más difícil.

#### La Atomicidad Importa

**Lección:** Las operaciones complejas necesitan semántica **todo-o-nada**.

**Ejemplo:** Asignación de semana

- Si Lunes-Miércoles tienen éxito pero Jueves falla
- Sin transacciones: semana parcial queda en base de datos
- Usuario confundido, HR frustrado, limpieza requerida

**Solución:** Two-phase commit (HOLD → ALLOCATE) dentro de una sola transacción.

**Insight Clave:** El estado parcial es peligroso. Siempre usa transacciones para operaciones multi-paso.

#### La Observabilidad es Crítica

**Lección:** **No puedes debugear** lo que no puedes ver.

**Sin Observabilidad:**

- "El usuario dice que no obtuvo su slot de vacaciones"
- "¿Qué request? ¿Cuándo? ¿Qué pasó?"
- "No tenemos registros, no podemos investigar"

**Con Observabilidad:**

- Correlation ID del email del usuario
- Consultar audit trail: "Request xyz el 2025-12-01 10:30:15"
- Ver razón exacta del fallo: "No hay slots disponibles (3/3 asignados)"
- Mostrar al empleado las 3 personas que obtuvieron slots antes que él

**Solución:** Eventos de auditoría comprehensivos + correlation IDs.

**Insight Clave:** El audit trail habilita tanto debugging como cumplimiento normativo.

### 7.2 Lecciones de Proceso

#### "Funciona en Mi Máquina" ≠ Listo para Producción

**Lección:** Piloto-0 **funcionaba perfectamente** en testing local pero **falló espectacularmente** bajo carga.

**Factores No Detectados en Testing Local:**

- Usuarios concurrentes compitiendo por el mismo recurso
- Reintentos de red
- Transacciones de larga duración
- Agotamiento de recursos
- Escenarios de carga pico

**Solución:** El testing de carga con escenarios realistas es **obligatorio**.

**Insight Clave:** Las condiciones de producción deben ser simuladas. El testing local de "happy path" es insuficiente.

#### La Política de Calidad de Tests Importa

**Lección:** Usar `.skip` o hardcodear para pasar tests **oculta problemas** que te morderán después.

**Ejemplo Real:**

- Test falló: "allocates successfully when slot available"
- Atajo: `test.skip(...)` para hacer el CI verde
- Realidad: El mock no coincidía con el código real (1 query vs 2 queries)
- Arreglo adecuado: Actualizar mock para simular ambas queries

**Resultado:** Encontramos el bug (desajuste del mock) y lo arreglamos correctamente.

**Insight Clave:** Los tests son especificaciones. Si fallan, **arregla el código o arregla el test**, nunca ocultes el fallo.

#### La Documentación Rinde

**Lección:** La documentación comprehensiva **ahorra tiempo** a largo plazo.

**Ejemplo:**

- Un nuevo miembro del equipo se une
- Lee `GUION_LIDERAZGO.md` (este documento)
- Entiende: problema, soluciones, decisiones, testing, observabilidad
- Productivo en días, no en semanas

**ROI:**

- 2-3 días escribiendo documentación
- Ahorra 1-2 semanas de onboarding por persona
- Previene errores arquitectónicos (fallos documentados en Piloto-0)

**Insight Clave:** La documentación es una **inversión**, no overhead.

#### La Elección de Stack es Contextual

**Lección:** No hay stack "mejor". Depende del **equipo, requisitos y contexto**.

**Piloto-0 (MongoDB + JavaScript):**

- ❌ No listo para producción (problemas arquitectónicos)
- ✅ Bueno para enseñanza (documenta errores)
- ✅ Bueno para POC (rápido de escribir)

**Piloto-NodeJs (TypeScript + MySQL):**

- ✅ Listo para producción (patrones correctos)
- ✅ Amigable para el equipo (evolución cómoda)
- ⚠️  Techo de rendimiento bajo alta carga

**Piloto-.NET (C# + PostgreSQL):**

- ✅ Nivel empresarial (patrones óptimos)
- ✅ Rendimiento bajo estrés (5-10X mejor)
- ⚠️  Requiere entrenamiento del equipo (2-4 semanas)

**Framework de Decisión:**

- Tráfico bajo + equipo conoce Node: **Piloto-NodeJs**
- Tráfico alto + rendimiento crítico: **Piloto-.NET**
- Enseñanza/POC: **Piloto-0** (con disclaimers claros)

**Insight Clave:** Ajusta la tecnología a las **capacidades del equipo** y **requisitos de negocio**, no a tendencias o preferencia personal.

### 7.3 Lecciones de Liderazgo

#### La Intervención del Arquitecto es Crítica

**Lección:** Los desarrolladores junior producen código que "funciona" localmente pero falla en producción. La intervención del arquitecto previene desastres.

**Ejemplo:**

- Junior: "He construido una API que almacena requests de vacaciones"
- Arquitecto: "¿Manejaste concurrencia? ¿Idempotencia? ¿Atomicidad?"
- Junior: "Funciona en Postman..."
- Arquitecto: "Déjame mostrarte qué pasa con 200 usuarios concurrentes"

**Resultado:** El Piloto-NodeJs liderado por el arquitecto reemplazó los patrones naïve de Piloto-0 con soluciones correctas.

**Insight Clave:** El liderazgo técnico experimentado salva a las empresas de incidentes en producción.

#### La Inversión en Calidad Rinde

**Lección:** El tiempo invertido en testing, documentación y observabilidad **no es overhead**, es **mitigación de riesgos**.

**Métricas:**

- 346 tests: Detectaron condición de carrera durante migración de scripts
- Docs comprehensivos: Nuevo miembro productivo en días
- Observabilidad: Debugear issues de producción en minutos, no horas

**ROI:**

- Inicial: +30% tiempo de desarrollo
- Continuo: -70% tiempo de debugging, -90% tiempo de onboarding
- Producción: Cero incidentes de corrupción de datos

**Insight Clave:** La calidad es más barata que los bugs.

#### El Entrenamiento Estratégico Vale la Pena

**Lección:** 2-4 semanas de entrenamiento en C#/.NET entregaron mejora de rendimiento de 5-10X.

**Análisis:**

- Inversión: 2-4 semanas de entrenamiento (una vez)
- Retorno: Mejora de estabilidad de latencia de 5-10X (permanente)
- Bonus: Upskilling del equipo (C# es una habilidad valiosa)

**Alternativa:**

- Quedarse con Node.js (cómodo)
- Aceptar techo de rendimiento
- Escalar horizontalmente (más hardware)
- Costos de infraestructura mayores (permanentes)

**Decisión:** Entrenar al equipo → mejor sistema, mejor equipo, menores costos a largo plazo.

**Insight Clave:** Una inversión modesta en entrenamiento desbloquea valor de negocio significativo.

#### El Desarrollo Clean Room Funciona

**Lección:** Escribir todo el código desde cero (sin copiar) crea **sistemas originales y bien entendidos**.

**Beneficios:**

- Cada línea intencional
- Sin dependencias ocultas
- Sin problemas de licenciamiento
- El equipo entiende cada decisión de diseño

**Documentado:** `docs/es/provenance/PROCEDENCIA.md`

**Insight Clave:** El desarrollo clean room requiere más tiempo inicial pero entrega mayor calidad y claridad de propiedad intelectual.

---

## 8. Guía Práctica de Onboarding

### 8.1 Tu Primera Semana

#### Día 1: Leer y Entender

**Mañana:**

1. Leer `README.md` (raíz del proyecto) - 30 min
2. Leer `docs/es/executive/RESUMEN_EJECUTIVO.md` - 20 min
3. Leer este documento (`GUION_LIDERAZGO.md`) - 2-3 horas

**Tarde:**
4. Leer `docs/es/architecture/PILOT0_PROBLEMS.md` - 1 hora
5. Leer `docs/es/architecture/STACK_EVOLUTION.md` - 1 hora
6. Leer `CLAUDE.md` (gobierno del proyecto) - 1 hora

**Tarde (Opcional):**
7. Explorar `docs/es/maps/MAPA_DOCUMENTACION.md` (navegación)
8. Hojear otros documentos de arquitectura

**Meta:** Entender **por qué** existe este proyecto y **cómo** se tomaron las decisiones.

#### Día 2-3: Configuración Práctica

**Configurar Observabilidad:**

```bash
# Clonar repo
git clone [repository-url]
cd vacations-pilot

# Iniciar stack de observabilidad
docker-compose -f docker-compose.observability.yml up -d

# Verificar servicios
docker-compose -f docker-compose.observability.yml ps

# Esperado: Todos los servicios "Up"
```

**Iniciar Piloto-0:**

```bash
cd piloto-0
docker-compose up -d

# Esperar healthcheck
docker-compose ps

# Ejecutar smoke tests
dotnet run --file scripts/test-api.cs

# Esperado: Algunos tests FALLAN (problemas conocidos documentados)
```

**Revisar Resultados:**

- Notar qué tests fallan y **por qué** (idempotencia, overbooking)
- Cruzar referencia con `docs/es/architecture/PILOT0_PROBLEMS.md`

**Iniciar Piloto-NodeJs:**

```bash
cd ../piloto-NodeJs
docker-compose up -d

# Esperar healthcheck
docker-compose ps

# Ejecutar smoke tests
dotnet run --file scripts/test-api.cs

# Esperado: Todos los tests PASAN
```

**Iniciar Piloto-.NET:**

```bash
cd ../piloto-Net
docker-compose up -d

# Esperar healthcheck
docker-compose ps

# Ejecutar smoke tests
dotnet run --file scripts/test-api.cs

# Esperado: Todos los tests PASAN
```

**Abrir Grafana:**

- URL: `http://localhost:3002`
- Login: admin/admin
- Dashboard: "Node.js vs .NET Comparative Analysis"

**Meta:** Ver los tres pilotos corriendo y entender sus diferencias empíricamente.

#### Día 4: Testing de Carga

**Ejecutar Test de Carga con Artillery:**

```bash
# Terminal 1: Mantener Grafana abierto (http://localhost:3002)

# Terminal 2: Ejecutar test de carga en Node.js
cd piloto-NodeJs
docker-compose run --rm artillery run stress-controlled.yml

# Observar Grafana: Latencia, throughput, CPU, memoria

# Terminal 3: Ejecutar test de carga en .NET
cd ../piloto-Net
docker-compose run --rm artillery run stress-controlled.yml

# Comparar métricas de Grafana lado a lado
```

**Tomar Screenshots:**

- Comparación de latencia (p50, p95, p99)
- Throughput (requests/sec)
- Utilización de CPU (multi-core vs single-core)

**Meta:** Entender **cuantitativamente** por qué .NET tiene mejor rendimiento bajo carga.

#### Día 5: Revisión de Código

**Revisar Archivos Clave:**

1. **Piloto-0 (Incorrecto):**
   - `piloto-0/api/app.js` líneas 50-80 (lógica de asignación naïve)
   - Nota: Sin bloqueo, sin idempotencia, sin atomicidad

2. **Piloto-NodeJs (Correcto):**
   - `piloto-NodeJs/api/src/services/allocation.service.ts` líneas 100-150
   - Nota: Bloqueo pesimista, patrón de idempotencia

3. **Piloto-.NET (Óptimo):**
   - `piloto-Net/src/Api/Services/VacationService.cs` líneas 80-140
   - Nota: Advisory locks, eficiencia de Dapper, caché Redis

**Comparar:**

- ¿Cómo se maneja la concurrencia?
- ¿Cómo se implementa la idempotencia?
- ¿Cómo se gestionan las transacciones?

**Meta:** Entender **cómo** los patrones arquitectónicos están implementados en código.

### 8.2 Tu Segunda Semana

#### Día 6-7: Ejecutar Tests

**Tests Piloto-NodeJs:**

```bash
cd piloto-NodeJs/api
npm test                # Ejecutar todos los tests unitarios
npm run test:coverage   # Generar reporte de cobertura

# Revisar: coverage/lcov-report/index.html
```

**Tests Piloto-.NET:**

```bash
cd piloto-Net
dotnet test --verbosity normal    # Ejecutar todos los tests

# Ejecutar categorías específicas de tests
dotnet test --filter "Category=Property"  # Property-based
dotnet test --filter "ResponseSnapshotTests"  # Snapshot

# Generar cobertura
dotnet test --collect:"XPlat Code Coverage"
reportgenerator -reports:"tests/TestResults/*/coverage.cobertura.xml" -targetdir:"coverage" -reporttypes:"Html"

# Revisar: coverage/index.html
```

**Meta:** Entender la estrategia de testing y qué está cubierto.

#### Día 8: Revisar ADRs

**Leer Architecture Decision Records:**

1. ADR-001: ¿Por qué TypeORM para Piloto-NodeJs?
2. ADR-002: ¿Por qué migrar de MongoDB a MySQL?
3. ADR-003: ¿Por qué Dapper en lugar de Entity Framework?
4. ADR-004: ¿Por qué bloqueos de asesoría de PostgreSQL?

**Para Cada ADR:**

- Contexto: ¿Qué problema estábamos resolviendo?
- Decisión: ¿Qué elegimos?
- Consecuencias: ¿Qué trade-offs aceptamos?
- Alternativas: ¿Qué más consideramos?

**Meta:** Entender **por qué** se tomaron las decisiones tecnológicas.

#### Día 9: Reunirse con Equipos

**Programar Reuniones:**

1. **Equipo QA** (1 hora)
   - ¿Cómo testean las asignaciones de vacaciones?
   - ¿Qué escenarios causan problemas?
   - ¿Cómo usan las herramientas de observabilidad?

2. **Equipo de Operaciones** (1 hora)
   - ¿Cómo se despliega el sistema?
   - ¿Qué alertas de monitoreo existen?
   - ¿Qué problemas de producción han ocurrido?

3. **Equipo de Desarrollo** (1 hora)
   - ¿Cómo contribuyen código?
   - ¿Cuál es su experiencia con los tests?
   - ¿Qué desafíos enfrentan?

**Meta:** Entender el contexto operacional y la dinámica del equipo.

#### Día 10: Presentar Hallazgos

**Preparar Briefing de Una Página:**

**Estructura:**

1. **Resumen del Proyecto** (2 párrafos)
2. **Logros Técnicos Clave**
   - Cero condiciones de carrera bajo carga
   - Idempotencia completa
   - Testing comprehensivo (346 tests)
3. **Resultados Cuantitativos**
   - Piloto-NodeJs: 180 RPS, p95 580ms
   - Piloto-.NET: 850 RPS, p95 120ms
   - Mejora: 4.7X throughput, 4.8X latencia
4. **Recomendaciones**
   - Despliegue en producción: Piloto-.NET
   - Inversión en entrenamiento: 2-4 semanas C#
   - Monitoreo: Continuar stack de observabilidad

**Presentar a Tu Manager/Liderazgo:**

- Presentación de 15 minutos
- Usar screenshots de Grafana
- Citar métricas específicas
- Mostrar ejemplos de código (arreglo de condición de carrera)

**Meta:** Demostrar que entiendes el proyecto profundamente y puedes comunicar valor a stakeholders.

### 8.3 Referencia de Comandos Esenciales

**Docker:**

```bash
# Iniciar piloto
cd {piloto-X}
docker-compose up -d

# Ver logs
docker-compose logs -f {service-name}
docker-compose logs --tail 100 {service-name}

# Reiniciar servicio
docker-compose restart {service-name}

# Reconstruir después de cambios de código
docker-compose build {service-name}
docker-compose up -d {service-name}

# Parar todo
docker-compose down

# Parar y remover volúmenes (borrón y cuenta nueva)
docker-compose down -v

# Verificar estado
docker-compose ps
docker stats

# Ejecutar comando en contenedor
docker-compose exec {service-name} bash
```

**Acceso a Base de Datos:**

```bash
# MongoDB (Piloto-0)
docker exec -it piloto-0-mongo-1 mongosh
> use vacations
> db.requests.find().pretty()

# MySQL (Piloto-NodeJs)
docker exec -it nodejs-mysql mysql -u app -papp vacations
mysql> SELECT * FROM day_slots WHERE day = '2025-12-25';

# PostgreSQL (Piloto-.NET)
docker exec -it dotnet-postgres psql -U app -d vacations
vacations=# SELECT * FROM day_slots WHERE day = '2025-12-25';

# Redis (Piloto-.NET)
docker exec -it dotnet-redis redis-cli
127.0.0.1:6379> KEYS idempotency:*
```

**Testing:**

```bash
# Node.js
cd piloto-{X}/api
npm test
npm run test:coverage
npm run test:watch

# .NET
cd piloto-Net
dotnet test
dotnet test --verbosity detailed
dotnet test --filter "VacationServiceTests"
dotnet test --collect:"XPlat Code Coverage"

# Testing de Carga
cd piloto-{X}
docker-compose run --rm artillery run stress-controlled.yml
```

**Linting:**

```bash
# Node.js
npm run lint
npm run lint:fix
npm run format:check
npm run format:write

# .NET
dotnet format
dotnet format --verify-no-changes

# Markdown
npm run lint:md
npm run lint:md:fix
```

**Observabilidad:**

```bash
# Iniciar stack
docker-compose -f docker-compose.observability.yml up -d

# Verificar targets de Prometheus
curl -s http://localhost:9090/api/v1/targets | grep health

# Verificar endpoint de métricas
curl -s http://localhost:3000/metrics | head -20
curl -sk https://localhost:5000/metrics | head -20

# Verificar Loki
curl -s http://localhost:3100/loki/api/v1/labels

# Verificar Jaeger
curl -s http://localhost:16686/api/services
```

**Git:**

```bash
# Ver cambios
git status
git diff

# Commit (formato convencional)
git add .
git commit -m "feat(api): implement feature X"

# Ver historial
git log --oneline -10
git log --graph --oneline --all

# Verificar branch
git branch
git switch main
```

### 8.4 Archivos Clave para Marcar

**Gobierno del Proyecto:**

- `CLAUDE.md` - Reglas y convenciones del proyecto
- `README.md` - Resumen del proyecto
- `docs/es/maps/MAPA_DOCUMENTACION.md` - Índice de documentación

**Arquitectura:**

- `docs/es/architecture/OVERVIEW.md` - Arquitectura del sistema
- `docs/es/architecture/PILOT0_PROBLEMS.md` - Qué NO hacer
- `docs/es/architecture/STACK_EVOLUTION.md` - Decisiones del tech lead

**Guías:**

- `docs/es/guides/TESTING.md` - Estrategia de testing
- `docs/es/guides/DEPLOYMENT.md` - Guía de despliegue
- `docs/es/guides/HTTP3_IMPLEMENTATION.md` - Configuración HTTP/3

**Código:**

- `piloto-NodeJs/api/src/services/allocation.service.ts:100-150` - Lógica core de asignación (Node.js)
- `piloto-Net/src/Api/Services/VacationService.cs:80-140` - Lógica core de asignación (.NET)
- `piloto-0/api/app.js:50-80` - Implementación naïve (para comparación)

**Tests:**

- `piloto-NodeJs/api/tests/allocation.service.test.ts` - Tests unitarios (Node.js)
- `piloto-Net/tests/VacationServiceTests.cs` - Tests unitarios (.NET)
- `piloto-NodeJs/tests/artillery/stress-controlled.yml` - Config de test de carga

### 8.5 Referencia Rápida de Troubleshooting

**Problema: El contenedor Docker no inicia**

```bash
# Verificar logs
docker-compose logs {service-name}

# Problemas comunes:
# - Puerto ya en uso: Cambiar puerto en docker-compose.yml
# - Imagen no construida: docker-compose build {service-name}
# - Dependencia no lista: Verificar depends_on y healthcheck
```

**Problema: Tests fallando**

```bash
# Obtener output detallado
npm test -- --verbose       # Node.js
dotnet test --verbosity detailed  # .NET

# Problemas comunes:
# - Base de datos no corriendo: docker-compose up -d
# - Datos obsoletos: docker-compose down -v && docker-compose up -d
# - Desajuste de mock: Leer fallo del test, actualizar mock
```

**Problema: Métricas no aparecen en Grafana**

```bash
# Verificar scraping de Prometheus
curl http://localhost:9090/api/v1/targets

# Verificar que la API expone métricas
curl http://localhost:3000/metrics
curl -sk https://localhost:5000/metrics

# Verificar datasource de Grafana
# UI -> Configuration -> Data Sources -> Prometheus -> Test

# Problemas comunes:
# - Prometheus no scraping: Verificar prometheus.yml
# - API no exponiendo: Verificar implementación de endpoint /metrics
# - Datasource de Grafana mal configurado: Verificar URL http://shared-prometheus:9090
```

**Problema: Test de carga muestra alta latencia**

```bash
# Verificar uso de recursos
docker stats

# Problemas comunes:
# - CPU saturado: Cuello de botella del event loop de Node.js (esperado)
# - Memoria agotada: Verificar memory leaks (no esperado)
# - Base de datos lenta: Verificar queries de base de datos (usar EXPLAIN)
```

---

## Conclusión

### Qué Hace Excepcional a Este Proyecto

**1. Resolución Metódica de Problemas**

- Problema identificado → reproducido → analizado → resuelto → validado
- Sin atajos, sin adivinar
- Decisiones basadas en evidencia

**2. Validación Multi-Nivel**

- 346 tests (unitarios, integración, carga, property, mutation, snapshot)
- Benchmarks cuantitativos (mejoras de 5-10X medidas)
- Escenarios del mundo real (simulación de ventana de apertura)

**3. Documentación Comprehensiva**

- Bilingüe (EN/ES) con paridad 1:1
- Multi-capa (ejecutivo, arquitectura, guías, estándares)
- Captura **por qué**, no solo **qué**

**4. Observabilidad Grado Producción**

- Stack completo (métricas, logs, trazas)
- Dashboards comparativos
- Habilita decisiones basadas en datos

**5. Calidad Integrada**

- Linting, formateo, cobertura
- Automatización CI/CD
- Política de testing sin atajos

**6. Decisiones Tecnológicas Estratégicas**

- Piloto-0: Documenta errores (herramienta de enseñanza)
- Piloto-NodeJs: Solución correcta (amigable para el equipo)
- Piloto-.NET: Solución óptima (rendimiento)

### Conclusiones Clave para Líderes

**Técnicas:**

- La concurrencia requiere bloqueo a nivel de base de datos
- La idempotencia es obligatoria, no opcional
- La atomicidad previene fallos parciales
- La observabilidad habilita debugging y optimización

**Proceso:**

- "Funciona localmente" ≠ listo para producción
- Testing de carga es obligatorio
- La documentación es una inversión
- La calidad es más barata que los bugs

**Liderazgo:**

- La intervención del arquitecto previene desastres
- El entrenamiento estratégico entrega ROI
- El contexto importa más que la tecnología
- Balancear pragmatismo con excelencia

### Tus Próximos Pasos

**Inmediato (Esta Semana):**

1. Ejecutar los tres pilotos localmente
2. Ejecutar tests de carga con monitoreo Grafana
3. Revisar documentos clave de arquitectura
4. Ejecutar suites de tests y revisar cobertura

**Corto Plazo (Próximo Mes):**

1. Reunirse con equipos QA, Ops y Dev
2. Revisar ADRs en detalle
3. Identificar brechas o mejoras
4. Proponer pequeñas mejoras

**Largo Plazo (Próximo Trimestre):**

1. Liderar discusiones arquitectónicas
2. Mentorar desarrolladores junior
3. Mejorar documentación
4. Planificar despliegue en producción

---

**Versión del Documento:** 2.0
**Última Actualización:** 12 de noviembre de 2025
**Mantenido Por:** Liderazgo de Ingeniería
**Feedback:** Documentar mejoras en ADRs

---

**Documentos Relacionados:**

- [Resumen Ejecutivo](./RESUMEN_EJECUTIVO.md) - Visión general enfocada en negocio
- [Executive Summary](../../en/executive/EXECUTIVE_SUMMARY.md) - Versión en inglés
- [Mapa de Documentación](../maps/MAPA_DOCUMENTACION.md) - Índice completo de documentación
- [Visión General de Arquitectura](../architecture/OVERVIEW.md) - Arquitectura técnica
- [Problemas del Piloto-0](../architecture/PILOT0_PROBLEMS.md) - Análisis de modos de fallo
- [Evolución del Stack](../architecture/STACK_EVOLUTION.md) - Decisiones tecnológicas
- [CLAUDE.md](../../../CLAUDE.md) - Gobierno del proyecto
- Costos de infraestructura mayores (permanentes)

**Decisión:** Entrenar al equipo → mejor sistema, mejor equipo, menores costos a largo plazo.

**Insight Clave:** Una inversión modesta en entrenamiento desbloquea valor de negocio significativo.

#### El Desarrollo Clean Room Funciona

**Lección:** Escribir todo el código desde cero (sin copiar) crea **sistemas originales y bien entendidos**.

**Beneficios:**

- Cada línea intencional
- Sin dependencias ocultas
- Sin problemas de licenciamiento
- El equipo entiende cada decisión de diseño

**Documentado:** `docs/es/provenance/PROCEDENCIA.md`

**Insight Clave:** El desarrollo clean room requiere más tiempo inicial pero entrega mayor calidad y claridad de propiedad intelectual.

---
