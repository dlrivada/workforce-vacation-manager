# Casos de Uso del Trabajador - Sistema de Asignación de Vacaciones

**Rol de Usuario:** Empleado / Trabajador
**Objetivo Principal:** Reservar días o semanas de vacaciones
**Sistema:** API de Asignación de Vacaciones

---

## Descripción General de Casos de Uso

```mermaid
graph TD
    A[Trabajador] --> B[Reservar Día Individual]
    A --> C[Reservar Semana Completa]

    B --> D{¿Éxito?}
    C --> E{¿Éxito?}

    D -->|Sí| F[Confirmación Recibida]
    D -->|No| G[Espacio Lleno - Intentar Otro Día]

    E -->|Sí| H[7 Días Confirmados]
    E -->|No| I[Semana No Disponible]

    style F fill:#9f9,stroke:#333,stroke-width:2px
    style H fill:#9f9,stroke:#333,stroke-width:2px
    style G fill:#ff9,stroke:#333,stroke-width:2px
    style I fill:#ff9,stroke:#333,stroke-width:2px
```

---

## UC-W01: Reservar Día Individual de Vacaciones (Éxito)

### Descripción
El empleado reserva exitosamente un día de vacaciones cuando hay espacios disponibles.

### Actores
- **Primario:** Empleado (Trabajador)
- **Sistema:** API de Asignación de Vacaciones

### Precondiciones
- El empleado tiene un ID de empleado válido
- El período de vacaciones está abierto para solicitudes
- Al menos un espacio está disponible para el día solicitado (máximo 3 por día)
- La solicitud incluye una clave de idempotencia válida

### Flujo

```mermaid
sequenceDiagram
    participant E as Empleado
    participant UI as Aplicación Web/Móvil
    participant API as API de Vacaciones
    participant DB as Base de Datos

    E->>UI: Seleccionar día de vacaciones (25 de dic)
    UI->>UI: Generar clave de idempotencia
    UI->>API: POST /requests/day<br/>Idempotency-Key: abc-123

    API->>DB: BEGIN TRANSACTION
    API->>DB: Verificar clave de idempotencia
    DB-->>API: Clave no encontrada (nueva solicitud)

    API->>DB: SELECT slot FOR UPDATE SKIP LOCKED
    DB-->>API: slot_2 disponible

    API->>DB: UPDATE slot_2 status='ALLOCATED'<br/>employee='EMP001'
    API->>DB: INSERT audit_event (SUCCESS)
    API->>DB: INSERT idempotency_keys
    API->>DB: COMMIT

    API-->>UI: 200 OK {slotId: 42, day: '2025-12-25'}
    UI-->>E: ✅ Confirmado: 25 de diciembre de 2025<br/>Espacio #2
```

**Pasos:**
1. El empleado abre la interfaz de solicitud de vacaciones
2. El empleado selecciona la fecha deseada: 25 de diciembre de 2025
3. El empleado hace clic en "Solicitar Día"
4. El sistema genera una clave de idempotencia única
5. El sistema envía una solicitud POST a `/requests/day`
6. La API valida la entrada (formato de fecha, ID de empleado)
7. La API verifica la clave de idempotencia (no encontrada - nueva solicitud)
8. La API inicia una transacción de base de datos
9. La API consulta un espacio disponible con bloqueo pesimista
10. La API encuentra el espacio #2 disponible
11. La API actualiza el estado del espacio a ALLOCATED
12. La API registra el evento de auditoría de éxito
13. La API almacena la clave de idempotencia con el resultado
14. La API confirma la transacción
15. La API devuelve 200 OK con detalles del espacio
16. La UI muestra la confirmación al empleado

### Postcondiciones
- ✅ La base de datos tiene 1 nuevo espacio ALLOCATED para el empleado
- ✅ El empleado ve un mensaje de confirmación
- ✅ El registro de auditoría contiene el evento de éxito
- ✅ La clave de idempotencia se almacena por 24 horas

### Criterios de Éxito
- Estado HTTP: 200 OK
- La respuesta incluye: `slotId`, `day`, `slotNo`
- Restricción de base de datos: máximo 3 asignados por día mantenido
- Tiempo de respuesta: < 100ms (P95)

### Ejemplo de Solicitud
```http
POST /requests/day HTTP/1.1
Host: vacation-api.company.com
Content-Type: application/json
Idempotency-Key: 550e8400-e29b-41d4-a716-446655440000

{
  "periodIdHex": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
  "deptIdHex": "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
  "employeeIdHex": "cccccccccccccccccccccccccccccccc",
  "day": "2025-12-25"
}
```

### Ejemplo de Respuesta
```http
HTTP/1.1 200 OK
Content-Type: application/json

{
  "slotId": "42",
  "day": "2025-12-25",
  "slotNo": 2,
  "status": "ALLOCATED",
  "timestamp": "2025-10-01T10:30:45.123Z"
}
```

---

## UC-W02: Reservar Día Individual de Vacaciones (Fallo - Espacio Lleno)

### Descripción
El empleado intenta reservar un día de vacaciones pero todos los espacios ya están asignados.

### Actores
- **Primario:** Empleado (Trabajador)
- **Sistema:** API de Asignación de Vacaciones

### Precondiciones
- El empleado tiene un ID de empleado válido
- El período de vacaciones está abierto para solicitudes
- Los 3 espacios para el día solicitado están ALLOCATED

### Flujo

```mermaid
sequenceDiagram
    participant E as Empleado
    participant UI as Aplicación Web/Móvil
    participant API as API de Vacaciones
    participant DB as Base de Datos

    E->>UI: Seleccionar día de vacaciones (25 de dic)
    UI->>API: POST /requests/day

    API->>DB: BEGIN TRANSACTION
    API->>DB: SELECT slot FOR UPDATE SKIP LOCKED<br/>WHERE status='AVAILABLE'
    DB-->>API: No se encontraron filas (todos los espacios asignados)

    API->>DB: INSERT audit_event (CONFLICT)
    API->>DB: ROLLBACK

    API-->>UI: 409 Conflict<br/>{error: "No hay espacios disponibles"}
    UI-->>E: ❌ Lo sentimos, el 25 de diciembre está lleno<br/>Por favor elija otra fecha
```

**Pasos:**
1. El empleado selecciona la fecha deseada: 25 de diciembre de 2025
2. El empleado hace clic en "Solicitar Día"
3. El sistema envía una solicitud POST a `/requests/day`
4. La API valida la entrada
5. La API inicia una transacción de base de datos
6. La API consulta un espacio disponible con bloqueo pesimista
7. La API NO encuentra espacios disponibles (los 3 asignados)
8. La API registra el evento de auditoría de conflicto
9. La API revierte la transacción
10. La API devuelve 409 Conflict
11. La UI muestra el mensaje "Día Lleno" con alternativas

### Postcondiciones
- ✅ No se creó ninguna asignación
- ✅ El empleado ve un mensaje de error claro
- ✅ El registro de auditoría contiene el evento de conflicto
- ✅ El empleado puede intentar con una fecha diferente

### Criterios de Fallo
- Estado HTTP: 409 Conflict
- La respuesta incluye: mensaje de error, código de error
- Base de datos sin cambios (sin efectos secundarios)
- Fechas alternativas sugeridas (opcional)

### Ejemplo de Respuesta
```http
HTTP/1.1 409 Conflict
Content-Type: application/json

{
  "error": "No available slots for this day",
  "code": "FULL",
  "day": "2025-12-25",
  "allocatedSlots": 3,
  "maxSlots": 3,
  "suggestedAlternatives": [
    "2025-12-26",
    "2025-12-24",
    "2025-12-30"
  ]
}
```

### Recomendaciones de UI
- Mostrar un mensaje claro de "Día Lleno"
- Mostrar fechas alternativas disponibles
- Permitir al empleado seleccionar una fecha diferente sin volver a ingresar datos
- Considerar mostrar un calendario con disponibilidad

---

## UC-W03: Reservar Semana Completa (Éxito)

### Descripción
El empleado reserva exitosamente 7 días consecutivos de vacaciones cuando todos los días están disponibles.

### Actores
- **Primario:** Empleado (Trabajador)
- **Sistema:** API de Asignación de Vacaciones

### Precondiciones
- El empleado tiene un ID de empleado válido
- El período de vacaciones está abierto para solicitudes
- Al menos un espacio disponible para TODOS los 7 días consecutivos
- La solicitud incluye una clave de idempotencia válida

### Flujo

```mermaid
sequenceDiagram
    participant E as Empleado
    participant UI as Aplicación Web/Móvil
    participant API as API de Vacaciones
    participant DB as Base de Datos

    E->>UI: Seleccionar inicio de semana (1 de dic)
    UI->>API: POST /requests/week<br/>Idempotency-Key: xyz-789

    API->>DB: BEGIN TRANSACTION

    Note over API,DB: Fase 1: RETENER todos los 7 días
    loop Para cada día (1-7 de dic)
        API->>DB: SELECT slot FOR UPDATE SKIP LOCKED
        DB-->>API: Espacio disponible
        API->>DB: UPDATE status='HELD'<br/>held_until=NOW()+60s
    end

    Note over API,DB: Fase 2: ASIGNAR todos los RETENIDOS
    loop Para cada espacio RETENIDO
        API->>DB: UPDATE status='ALLOCATED'<br/>employee='EMP001'
    end

    API->>DB: INSERT audit_event (SUCCESS)
    API->>DB: INSERT idempotency_keys
    API->>DB: COMMIT

    API-->>UI: 200 OK {slotIds: [1,2,...,7]}
    UI-->>E: ✅ Confirmado: Semana del 1-7 de dic de 2025<br/>7 días reservados
```

**Pasos:**
1. El empleado abre la interfaz de solicitud de vacaciones
2. El empleado selecciona la fecha de inicio de semana: 1 de diciembre de 2025
3. El empleado hace clic en "Solicitar Semana (7 días)"
4. El sistema calcula la fecha de fin: 7 de diciembre de 2025
5. El sistema envía una solicitud POST a `/requests/week`
6. La API valida la entrada
7. La API inicia una transacción de base de datos
8. **Fase 1 (RETENER):** Para cada uno de los 7 días:
   - La API consulta un espacio disponible con bloqueo
   - Si se encuentra, actualiza el estado a HELD con expiración de 60s
   - Si NO se encuentra, REVIERTE toda la transacción
9. **Fase 2 (ASIGNAR):** Para cada espacio RETENIDO:
   - Actualiza el estado de HELD a ALLOCATED
   - Establece el ID de empleado
10. La API registra el evento de auditoría de éxito
11. La API almacena la clave de idempotencia con el resultado
12. La API confirma la transacción
13. La API devuelve 200 OK con todos los IDs de espacio
14. La UI muestra la confirmación con las 7 fechas

### Postcondiciones
- ✅ La base de datos tiene 7 nuevos espacios ALLOCATED para el empleado
- ✅ Los 7 espacios son días consecutivos
- ✅ El empleado ve la confirmación con el rango de fechas
- ✅ El registro de auditoría contiene el evento de éxito
- ✅ No quedan espacios HELD (todos convertidos a ALLOCATED)

### Criterios de Éxito
- Estado HTTP: 200 OK
- La respuesta incluye: array de 7 `slotIds`, `startDay`, `endDay`
- Todos los 7 días asignados atómicamente
- Tiempo de respuesta: < 500ms (P95)

### Ejemplo de Solicitud
```http
POST /requests/week HTTP/1.1
Host: vacation-api.company.com
Content-Type: application/json
Idempotency-Key: 770e8400-e29b-41d4-a716-446655440001

{
  "periodIdHex": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
  "deptIdHex": "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
  "employeeIdHex": "cccccccccccccccccccccccccccccccc",
  "startDay": "2025-12-01"
}
```

### Ejemplo de Respuesta
```http
HTTP/1.1 200 OK
Content-Type: application/json

{
  "slotIds": ["101", "102", "103", "104", "105", "106", "107"],
  "startDay": "2025-12-01",
  "endDay": "2025-12-07",
  "totalDays": 7,
  "status": "ALLOCATED",
  "timestamp": "2025-10-01T10:35:22.456Z"
}
```

---

## UC-W04: Reservar Semana Completa (Fallo - Semana Incompleta)

### Descripción
El empleado intenta reservar una semana pero no todos los 7 días consecutivos están disponibles.

### Actores
- **Primario:** Empleado (Trabajador)
- **Sistema:** API de Asignación de Vacaciones

### Precondiciones
- El empleado tiene un ID de empleado válido
- El período de vacaciones está abierto para solicitudes
- Al menos un día en la semana solicitada no tiene espacios disponibles

### Flujo

```mermaid
sequenceDiagram
    participant E as Empleado
    participant UI as Aplicación Web/Móvil
    participant API as API de Vacaciones
    participant DB as Base de Datos

    E->>UI: Seleccionar inicio de semana (1 de dic)
    UI->>API: POST /requests/week

    API->>DB: BEGIN TRANSACTION

    Note over API,DB: Fase 1: Intentar RETENER los 7
    API->>DB: RETENER 1 de dic ✅
    API->>DB: RETENER 2 de dic ✅
    API->>DB: RETENER 3 de dic ✅
    API->>DB: RETENER 4 de dic ❌ LLENO

    Note over API,DB: Día 4 no disponible - abortar
    API->>DB: ROLLBACK (deshacer todos los RETENIDOS)
    API->>DB: INSERT audit_event (CONFLICT)

    API-->>UI: 409 Conflict<br/>{error: "Semana incompleta", failedDay: "2025-12-04"}
    UI-->>E: ❌ Semana no disponible<br/>El 4 de dic está lleno
```

**Pasos:**
1. El empleado selecciona la fecha de inicio de semana: 1 de diciembre de 2025
2. El empleado hace clic en "Solicitar Semana"
3. El sistema envía una solicitud POST a `/requests/week`
4. La API valida la entrada
5. La API inicia una transacción de base de datos
6. **Fase 1 (RETENER):** Para cada día:
   - Día 1 (1 de dic): RETENIDO exitosamente ✅
   - Día 2 (2 de dic): RETENIDO exitosamente ✅
   - Día 3 (3 de dic): RETENIDO exitosamente ✅
   - Día 4 (4 de dic): NO hay espacios disponibles ❌
7. La API detecta el fallo en el día 4
8. La API revierte TODA la transacción
9. Todos los espacios RETENIDOS de los días 1-3 se liberan
10. La API registra el evento de auditoría de conflicto
11. La API devuelve 409 Conflict con detalles del fallo
12. La UI muestra el error con el día específico que falló

### Postcondiciones
- ✅ No se crearon asignaciones (reversión atómica)
- ✅ Sin espacios HELD huérfanos
- ✅ El empleado ve un error claro con el día específico
- ✅ El registro de auditoría contiene el evento de conflicto
- ✅ El empleado puede intentar con una semana diferente

### Criterios de Fallo
- Estado HTTP: 409 Conflict
- La respuesta incluye: mensaje de error, día que falló
- Base de datos sin cambios (reversión completa)
- Sin asignaciones de semana parciales

### Ejemplo de Respuesta
```http
HTTP/1.1 409 Conflict
Content-Type: application/json

{
  "error": "Incomplete week availability",
  "code": "WEEK_UNAVAILABLE",
  "startDay": "2025-12-01",
  "requestedDays": 7,
  "availableDays": 3,
  "firstUnavailableDay": "2025-12-04",
  "suggestedAlternativeWeeks": [
    "2025-12-08",
    "2025-11-24",
    "2025-12-15"
  ]
}
```

### Recomendaciones de UI
- Mostrar calendario mostrando qué días no están disponibles
- Resaltar el primer día no disponible
- Sugerir fechas alternativas de inicio de semana
- Permitir al empleado cambiar a solicitudes de días individuales

---

## UC-W05: Reintentar Solicitud (Idempotencia)

### Descripción
La solicitud del empleado expira o falla debido a un problema de red. El empleado reintenta la misma solicitud y recibe el mismo resultado sin asignación duplicada.

### Actores
- **Primario:** Empleado (Trabajador)
- **Sistema:** API de Asignación de Vacaciones

### Precondiciones
- El empleado envió previamente una solicitud con clave de idempotencia
- La solicitud fue procesada exitosamente (espacio asignado)
- La respuesta no fue recibida por el cliente (tiempo de espera de red)

### Flujo

```mermaid
sequenceDiagram
    participant E as Empleado
    participant UI as Aplicación Web/Móvil
    participant API as API de Vacaciones
    participant DB as Base de Datos

    Note over E,UI: Primer Intento
    E->>UI: Solicitar 25 de dic
    UI->>API: POST /requests/day<br/>Idempotency-Key: retry-123
    API->>DB: Asignar slot_id=42
    API->>DB: Almacenar resultado de idempotencia
    API->>DB: COMMIT
    API-->>UI: 200 OK {slotId: 42}

    Note over UI: ¡Tiempo de espera de red!<br/>Respuesta perdida

    Note over E,UI: Intento de Reintento
    E->>UI: Hacer clic en reintentar
    UI->>API: POST /requests/day<br/>Idempotency-Key: retry-123 (MISMA CLAVE)

    API->>DB: Verificar idempotency_keys
    DB-->>API: ¡Clave encontrada! result={slotId: 42}

    Note over API: Devolver resultado en caché<br/>Sin procesamiento duplicado
    API-->>UI: 200 OK {slotId: 42} (en caché)
    UI-->>E: ✅ Confirmado: slot_id=42<br/>(igual que antes)
```

**Pasos:**
1. **Primer Intento:**
   - El empleado envía una solicitud con clave de idempotencia `retry-123`
   - La API procesa la solicitud exitosamente
   - La API asigna slot_id=42
   - La API almacena el resultado en la tabla idempotency_keys
   - La respuesta se envía pero se pierde debido a tiempo de espera de red
   - La UI muestra "Solicitud expiró"
2. **Intento de Reintento:**
   - El empleado hace clic en "Reintentar"
   - La UI reenvía la MISMA solicitud con la MISMA clave de idempotencia
   - La API verifica la tabla idempotency_keys
   - La API encuentra la clave existente con el resultado
   - La API devuelve el resultado en caché inmediatamente (sin consulta a DB)
   - La UI muestra la confirmación

### Postcondiciones
- ✅ Solo 1 asignación en la base de datos
- ✅ El empleado recibe la confirmación
- ✅ Mismo resultado en ambos intentos
- ✅ Respuesta en caché devuelta en <10ms

### Criterios de Éxito
- Ambos intentos devuelven: HTTP 200 OK
- Ambos intentos devuelven: Mismo `slotId`
- La base de datos contiene: Exactamente 1 asignación
- Tiempo de respuesta de reintento: < 10ms (desde caché)

### Característica Clave: Idempotencia
**Por qué esto importa:**
- Los tiempos de espera de red son COMUNES en producción
- Sin idempotencia: El empleado podría obtener 2 días de vacaciones asignados
- Con idempotencia: Seguro reintentar, siempre obtener el mismo resultado
- Previene la doble reserva accidental

---

## UC-W06: Solicitud Durante Carga Pico (Ventana de Apertura)

### Descripción
El empleado envía una solicitud durante la ventana de apertura de alto tráfico cuando miles de empleados solicitan simultáneamente.

### Actores
- **Primario:** Empleado (Trabajador)
- **Sistema:** API de Asignación de Vacaciones (bajo carga pesada)

### Precondiciones
- El período de vacaciones acaba de abrir (por ejemplo, 8:00 AM en el día de apertura)
- 1000+ empleados solicitando simultáneamente
- El sistema experimenta carga pico (200+ req/s)

### Flujo

```mermaid
sequenceDiagram
    participant E as Empleado 1
    participant E2 as Empleados 2-1000
    participant LB as Balanceador de Carga
    participant API as API de Vacaciones
    participant DB as Base de Datos

    Note over E,E2: Ventana de Apertura - 8:00 AM

    par 1000 solicitudes concurrentes
        E->>LB: POST /requests/day
        E2->>LB: POST /requests/day (x999)
    end

    LB->>API: Distribuir carga

    Note over API,DB: El bloqueo pesimista asegura seguridad

    loop Procesar solicitudes secuencialmente por espacio
        API->>DB: SELECT FOR UPDATE SKIP LOCKED
        alt Espacio disponible
            DB-->>API: Bloqueo adquirido
            API->>DB: UPDATE allocated
        else Todos los espacios bloqueados/llenos
            DB-->>API: Sin espacios
            API-->>E2: 409 Conflict
        end
    end

    API-->>E: 200 OK (uno de los afortunados)

    Note over E,E2: 3 empleados obtienen espacios<br/>997 obtienen respuesta "Día Lleno"
```

**Pasos:**
1. 8:00 AM - Se abre el período de vacaciones
2. 1000 empleados hacen clic en "Solicitar Día" simultáneamente
3. El balanceador de carga distribuye las solicitudes a las instancias de API
4. Para cada solicitud en paralelo:
   - La API valida la entrada
   - La API inicia la transacción
   - La API intenta `SELECT ... FOR UPDATE SKIP LOCKED`
5. **Primeras 3 solicitudes** que adquieren bloqueos:
   - Asignan espacios exitosamente
   - Reciben 200 OK
6. **Restantes 997 solicitudes:**
   - Encuentran todos los espacios bloqueados o asignados
   - Reciben 409 Conflict
   - Pueden intentar con un día diferente inmediatamente
7. Ninguna solicitud falla con error 500
8. Sin tiempos de espera (todas las solicitudes se completan)

### Postcondiciones
- ✅ Exactamente 3 asignaciones (ni más, ni menos)
- ✅ 997 empleados reciben respuesta clara de "Día Lleno"
- ✅ Sin errores 500 (degradación elegante)
- ✅ Todas las solicitudes se completan dentro del tiempo de espera (30s)
- ✅ El sistema permanece receptivo

### Expectativas de Rendimiento
- **Tiempo de respuesta P50:** < 50ms
- **Tiempo de respuesta P95:** < 100ms
- **Tiempo de respuesta P99:** < 200ms
- **Tasa de éxito:** 100% (200 OK o 409 Conflict, sin errores 500)
- **Throughput:** 200+ req/s sostenidos

### Comportamiento del Sistema
**Bajo Carga Pesada:**
- ✅ El bloqueo pesimista previene condiciones de carrera
- ✅ SKIP LOCKED previene el bloqueo de solicitudes
- ✅ El pooling de conexiones maneja solicitudes concurrentes
- ✅ Las métricas rastrean la degradación del rendimiento
- ✅ Las alertas se activan si P99 > umbral

---

## Escenarios de Error

### ES-W01: Entrada Inválida

**Disparador:** El empleado envía datos malformados
**Respuesta:** HTTP 400 Bad Request
**Ejemplo:**
```json
{
  "error": "Invalid date format",
  "code": "VALIDATION_ERROR",
  "field": "day",
  "provided": "2025-13-40",
  "expected": "YYYY-MM-DD"
}
```

### ES-W02: Error del Sistema

**Disparador:** Fallo de conexión a la base de datos
**Respuesta:** HTTP 500 Internal Server Error
**Ejemplo:**
```json
{
  "error": "Internal server error",
  "code": "DATABASE_ERROR",
  "correlationId": "abc-123-def-456",
  "message": "Please retry in a few moments"
}
```

**Comportamiento de la UI:**
- Mostrar mensaje genérico de "Error del sistema"
- Proporcionar ID de correlación para soporte
- Sugerir reintento después de 30 segundos
- Registrar el error para investigación

---

## Mejores Prácticas para Empleados

### ✅ HACER:
- Usar el sistema durante horas de menor actividad cuando sea posible
- Tener opciones de fechas de respaldo listas
- Reintentar si ve un tiempo de espera
- Contactar a RRHH si ve errores repetidos

### ❌ NO HACER:
- Hacer clic en enviar múltiples veces (la idempotencia previene duplicados, pero aun así...)
- Intentar "engañar" al sistema con scripts
- Compartir claves de idempotencia entre solicitudes
- Modificar las herramientas de desarrollador del navegador

---

## Estadísticas de Resumen

| Caso de Uso | Tasa de Éxito | Tiempo Promedio de Respuesta | Problemas Comunes |
|-------------|---------------|------------------------------|-------------------|
| Día Individual (Disponible) | ~80% | 20-50ms | Ninguno |
| Día Individual (Lleno) | ~20% | 15-30ms | Fechas de alta demanda |
| Semana Completa (Disponible) | ~60% | 100-200ms | Ninguno |
| Semana Completa (Parcial) | ~40% | 50-100ms | Disponibilidad mixta |
| Reintento (Idempotente) | 100% | <10ms | Ninguno |
| Carga Pico | 0.3% | 50-200ms | Alta concurrencia |

**Basado en:** Resultados de prueba de carga del 1 de octubre de 2025

---

**Documentación Relacionada:**
- [Requisitos Funcionales](../../Functional%20Requirements/REQUIREMENTS.md)
- [Casos de Uso de RRHH](../HR/HR_USE_CASES.md)
- [Casos de Uso de Operaciones Técnicas](../Tech/TECH_USE_CASES.md)
