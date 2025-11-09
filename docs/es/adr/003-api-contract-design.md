# ADR-003: Diseño de Contrato de API RESTful

**Estado:** ✅ Aceptado

**Fecha:** 2024-09-20

**Decisores:** Equipo de Arquitectura, Equipo Frontend, Equipos de API

**Historia Técnica:** Definir contrato de API para solicitudes de asignación de vacaciones, asegurando consistencia entre pilotos de Node.js y .NET mientras se siguen las mejores prácticas REST.

---

## Contexto

Ambos pilotos de Node.js y .NET exponen APIs HTTP para asignación de vacaciones. Necesitamos un contrato de API consistente para:

**Requisitos:**

- **Consistencia:** Ambos pilotos deben implementar endpoints idénticos (permitir pruebas A/B)
- **RESTful:** Seguir principios REST (recursos, verbos HTTP, códigos de estado)
- **Idempotencia:** Soportar headers de idempotencia para reintentos seguros
- **Validación:** Respuestas de error claras con mensajes accionables
- **Correlación:** Soportar rastreo distribuido con IDs de correlación
- **Documentación:** Especificación OpenAPI/Swagger

**Tipos de Cliente:**

- Aplicación web (React/Vue/Angular)
- Aplicación móvil (iOS/Android)
- Herramientas administrativas internas (dashboard HR)

**Fuerzas en Juego:**

- **Simplicidad:** API debe ser intuitiva para desarrolladores frontend
- **Corrección:** Respuestas de error deben guiar a los clientes a corregir problemas
- **Rendimiento:** Payloads de respuesta deben ser mínimos (baja latencia)
- **Extensibilidad:** Soportar características futuras sin cambios que rompan compatibilidad

---

## Decisión

Implementaremos un **contrato de API RESTful** con soporte de idempotencia, IDs de correlación y respuestas de error comprensivas.

### Contrato de API

#### Endpoint: Solicitar Día Individual

**Solicitud:**

```http
POST /requests/day HTTP/1.1
Host: localhost:3000
Content-Type: application/json
Idempotency-Key: 550e8400-e29b-41d4-a716-446655440000
X-Correlation-Id: abc-123-def-456

{
  "day": "2025-12-25",
  "employeeId": "550e8400-e29b-41d4-a716-446655440001",
  "deptId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"
}
```

**Respuesta Exitosa:**

```http
HTTP/1.1 200 OK
Content-Type: application/json
X-Correlation-Id: abc-123-def-456

{
  "slotId": 42,
  "day": "2025-12-25",
  "slotNo": 2,
  "status": "ALLOCATED",
  "allocatedAt": "2025-10-01T09:00:15.234Z"
}
```

**Respuesta de Conflicto (Sin Slots Disponibles):**

```http
HTTP/1.1 409 Conflict
Content-Type: application/json
X-Correlation-Id: abc-123-def-456

{
  "error": "NO_SLOTS_AVAILABLE",
  "message": "All slots for 2025-12-25 are already allocated",
  "details": {
    "day": "2025-12-25",
    "totalSlots": 3,
    "availableSlots": 0
  }
}
```

**Error de Validación:**

```http
HTTP/1.1 400 Bad Request
Content-Type: application/json

{
  "error": "VALIDATION_ERROR",
  "message": "Request validation failed",
  "details": {
    "day": ["must be a valid date in YYYY-MM-DD format"],
    "employeeId": ["must be a valid UUID"]
  }
}
```

#### Endpoint: Solicitar Semana Completa

**Solicitud:**

```http
POST /requests/week HTTP/1.1
Host: localhost:3000
Content-Type: application/json
Idempotency-Key: 550e8400-e29b-41d4-a716-446655440002
X-Correlation-Id: xyz-789-uvw-012

{
  "days": [
    "2025-12-23",
    "2025-12-24",
    "2025-12-25",
    "2025-12-26",
    "2025-12-27"
  ],
  "employeeId": "550e8400-e29b-41d4-a716-446655440001",
  "deptId": "bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"
}
```

**Respuesta Exitosa:**

```http
HTTP/1.1 200 OK
Content-Type: application/json
X-Correlation-Id: xyz-789-uvw-012

{
  "slotIds": [1, 2, 3, 4, 5],
  "days": [
    { "day": "2025-12-23", "slotNo": 1 },
    { "day": "2025-12-24", "slotNo": 1 },
    { "day": "2025-12-25", "slotNo": 1 },
    { "day": "2025-12-26", "slotNo": 1 },
    { "day": "2025-12-27", "slotNo": 1 }
  ],
  "status": "ALLOCATED",
  "allocatedAt": "2025-10-01T09:00:15.234Z"
}
```

**Respuesta de Conflicto (Semana Parcial No Disponible):**

```http
HTTP/1.1 409 Conflict
Content-Type: application/json

{
  "error": "INCOMPLETE_WEEK",
  "message": "Cannot allocate full week: some days unavailable",
  "details": {
    "requestedDays": 5,
    "unavailableDays": ["2025-12-25"],
    "reason": "All slots allocated for 2025-12-25"
  }
}
```

#### Endpoint: Health Check

**Solicitud:**

```http
GET /health HTTP/1.1
Host: localhost:3000
```

**Respuesta Exitosa:**

```http
HTTP/1.1 200 OK
Content-Type: application/json

{
  "status": "healthy",
  "version": "1.0.0",
  "uptime": 3600,
  "checks": {
    "database": "healthy",
    "cache": "healthy"
  }
}
```

**Respuesta No Saludable:**

```http
HTTP/1.1 503 Service Unavailable
Content-Type: application/json

{
  "status": "unhealthy",
  "checks": {
    "database": "unhealthy",
    "cache": "healthy"
  },
  "error": "Database connection failed"
}
```

### Códigos de Estado HTTP

| Código de Estado | Significado | Uso |
|-------------|---------|-------|
| **200 OK** | Éxito | Solicitud procesada exitosamente |
| **400 Bad Request** | Error de validación | Cuerpo de solicitud inválido, campos faltantes |
| **409 Conflict** | Conflicto de recurso | Sin slots disponibles, conflicto de solicitud concurrente |
| **422 Unprocessable Entity** | Error de lógica de negocio | Sintaxis válida pero regla de negocio violada |
| **500 Internal Server Error** | Error del servidor | Error inesperado, base de datos caída |
| **503 Service Unavailable** | Servicio degradado | Health check falló, modo de mantenimiento |

### Formato de Respuesta de Error

**Estructura de Error Estándar:**

```typescript
interface ErrorResponse {
  error: string;           // Código de error legible por máquina (e.g., "NO_SLOTS_AVAILABLE")
  message: string;         // Mensaje de error legible por humano
  details?: any;           // Contexto adicional (opcional)
  correlationId?: string;  // Para rastreo (opcional)
}
```

**Códigos de Error:**

- `NO_SLOTS_AVAILABLE` - Todos los slots asignados
- `INCOMPLETE_WEEK` - No se puede asignar semana completa
- `VALIDATION_ERROR` - Validación de solicitud falló
- `DUPLICATE_REQUEST` - Clave de idempotencia reutilizada con cuerpo diferente
- `INTERNAL_ERROR` - Error inesperado del servidor

### Reglas de Validación de Solicitud

**Asignación de Día:**

```typescript
class DayRequestDto {
  @IsDateString()
  @Matches(/^\d{4}-\d{2}-\d{2}$/)
  day: string;

  @IsUUID(4)
  employeeId: string;

  @IsUUID(4)
  deptId: string;
}
```

**Asignación de Semana:**

```typescript
class WeekRequestDto {
  @IsArray()
  @ArrayMinSize(5)
  @ArrayMaxSize(5)
  @IsDateString({ each: true })
  days: string[];

  @IsUUID(4)
  employeeId: string;

  @IsUUID(4)
  deptId: string;
}
```

---

## Consecuencias

### Consecuencias Positivas

- ✅ **Consistencia:** Ambos pilotos implementan API idéntica (comparación fácil)
- ✅ **Claridad:** Respuestas de error guían a los clientes a corregir problemas
- ✅ **Trazabilidad:** IDs de correlación habilitan depuración end-to-end
- ✅ **Idempotencia:** Reintentos seguros previenen asignaciones duplicadas
- ✅ **RESTful:** Sigue mejores prácticas de la industria
- ✅ **Documentado:** Especificación OpenAPI/Swagger auto-generada

### Consecuencias Negativas

- ⚠️ **Verbosidad:** Payloads JSON más grandes que protocolos binarios (Protobuf)
  - **Mitigación:** Compresión Gzip reduce tamaño de payload en 70%
- ⚠️ **Sin Versionamiento Aún:** Futuros cambios que rompan compatibilidad requieren estrategia de versionamiento
  - **Mitigación:** Agregar prefijo `/v1/` cuando sea necesario

### Consecuencias Neutrales

- 📊 **Overhead HTTP:** ~500 bytes por solicitud (aceptable para REST)
- 📊 **Overhead de Parsing:** Parsing JSON ~1ms (insignificante)

---

## Alternativas Consideradas

### Alternativa 1: GraphQL

**Enfoque:**

```graphql
mutation AllocateDay($input: DayAllocationInput!) {
  allocateDay(input: $input) {
    slotId
    day
    status
  }
}
```

**Pros:**

- Consultas flexibles (clientes solicitan solo campos necesarios)
- Endpoint único para todas las operaciones
- Tipado fuerte con esquema

**Contras:**

- Excesivo para operaciones CRUD simples
- Más difícil de cachear (sin semántica HTTP)
- Idempotencia más difícil de implementar (sin soporte nativo)
- Curva de aprendizaje más pronunciada para equipo frontend

**Por qué fue rechazado:** REST suficiente para API de asignación simple. Complejidad de GraphQL no justificada.

---

### Alternativa 2: gRPC (Protobuf)

**Enfoque:**

```protobuf
service VacationAllocation {
  rpc AllocateDay(DayRequest) returns (DayResponse);
  rpc AllocateWeek(WeekRequest) returns (WeekResponse);
}
```

**Pros:**

- Protocolo binario (payloads más pequeños, parsing más rápido)
- Tipado fuerte con archivos `.proto`
- Soporte de streaming HTTP/2

**Contras:**

- Requiere generación de código (cliente/servidor)
- Soporte de navegador limitado (gRPC-Web necesario)
- Más difícil de depurar (protocolo binario, no legible por humanos)
- Excesivo para API pública

**Por qué fue rechazado:** REST más accesible para clientes web/móviles. gRPC mejor para microservicios internos.

---

### Alternativa 3: Protocolo Binario Personalizado

**Enfoque:**

- Definir formato de mensaje binario personalizado
- Menor overhead que JSON

**Pros:**

- Tamaño de payload mínimo
- Adaptado a necesidades exactas

**Contras:**

- Requiere biblioteca de cliente personalizada (cada lenguaje)
- Sin soporte de herramientas (Postman, curl, etc.)
- Difícil de depurar (binario)
- Carga de mantenimiento

**Por qué fue rechazado:** Optimización prematura. Rendimiento REST aceptable (P99 < 100ms).

---

### Alternativa 4: APIs Diferentes para Node.js y .NET

**Enfoque:**

- Node.js: `/api/nodejs/requests/day`
- .NET: `/api/dotnet/requests/day`

**Pros:**

- Libertad para optimizar cada API independientemente
- No se necesita coordinación

**Contras:**

- Derrota el propósito del piloto (comparar implementaciones equivalentes)
- Frontend debe implementar dos bibliotecas de cliente
- Experiencia de usuario inconsistente

**Por qué fue rechazado:** Objetivo del piloto es comparar implementaciones equivalentes. API consistente requerida.

---

## Notas de Implementación

### Generación de Clave de Idempotencia (Cliente)

**TypeScript (Web):**

```typescript
import { v4 as uuidv4 } from 'uuid';

function requestDayAllocation(day: string, employeeId: string, deptId: string) {
  const idempotencyKey = uuidv4();

  return fetch('http://localhost:3000/requests/day', {
    method: 'POST',
    headers: {
      'Content-Type': 'application/json',
      'Idempotency-Key': idempotencyKey,
      'X-Correlation-Id': uuidv4(),
    },
    body: JSON.stringify({ day, employeeId, deptId }),
  });
}
```

**Swift (iOS):**

```swift
func requestDayAllocation(day: String, employeeId: String, deptId: String) {
    let idempotencyKey = UUID().uuidString
    let correlationId = UUID().uuidString

    var request = URLRequest(url: URL(string: "http://localhost:3000/requests/day")!)
    request.httpMethod = "POST"
    request.setValue("application/json", forHTTPHeaderField: "Content-Type")
    request.setValue(idempotencyKey, forHTTPHeaderField: "Idempotency-Key")
    request.setValue(correlationId, forHTTPHeaderField: "X-Correlation-Id")

    let body: [String: Any] = ["day": day, "employeeId": employeeId, "deptId": deptId]
    request.httpBody = try? JSONSerialization.data(withJSONObject: body)

    URLSession.shared.dataTask(with: request).resume()
}
```

### Especificación OpenAPI/Swagger

**Node.js (NestJS):**

```typescript
// main.ts
import { SwaggerModule, DocumentBuilder } from '@nestjs/swagger';

const config = new DocumentBuilder()
  .setTitle('Vacation Allocation API')
  .setDescription('API for requesting vacation day and week allocations')
  .setVersion('1.0')
  .addBearerAuth()
  .build();

const document = SwaggerModule.createDocument(app, config);
SwaggerModule.setup('api-docs', app, document);

// Access at: http://localhost:3000/api-docs
```

**.NET:**

```csharp
// Program.cs
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Vacation Allocation API",
        Version = "v1",
        Description = "API for requesting vacation day and week allocations"
    });
});

app.UseSwagger();
app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Vacation API v1"));

// Access at: http://localhost:5000/swagger
```

### Configuración CORS (para Clientes Web)

**Node.js:**

```typescript
import { NestFactory } from '@nestjs/core';
import { AppModule } from './app.module';

async function bootstrap() {
  const app = await NestFactory.create(AppModule);

  app.enableCors({
    origin: ['http://localhost:8080', 'https://vacations.example.com'],
    methods: ['GET', 'POST', 'OPTIONS'],
    allowedHeaders: ['Content-Type', 'Idempotency-Key', 'X-Correlation-Id'],
    exposedHeaders: ['X-Correlation-Id'],
  });

  await app.listen(3000);
}
```

**.NET:**

```csharp
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(builder =>
    {
        builder.WithOrigins("http://localhost:8080", "https://vacations.example.com")
               .WithMethods("GET", "POST", "OPTIONS")
               .WithHeaders("Content-Type", "Idempotency-Key", "X-Correlation-Id")
               .WithExposedHeaders("X-Correlation-Id");
    });
});

app.UseCors();
```

### Trampas Comunes Evitadas

1. ❌ **No usar HTTP 200 para errores**

   ```typescript
   // MALO
   return res.status(200).json({ error: 'No slots available' });

   // BUENO
   return res.status(409).json({ error: 'NO_SLOTS_AVAILABLE', ... });
   ```

2. ❌ **No exponer detalles de error internos**

   ```typescript
   // MALO (expone estructura de base de datos)
   return res.status(500).json({ error: 'SELECT failed: relation "day_slots" does not exist' });

   // BUENO (mensaje genérico, registrar detalles internamente)
   logger.error('Database query failed', error);
   return res.status(500).json({ error: 'INTERNAL_ERROR', message: 'An unexpected error occurred' });
   ```

3. ❌ **No olvidar header Content-Type**

   ```typescript
   // MALO (sin Content-Type)
   res.send('{"error": "Bad Request"}');

   // BUENO
   res.setHeader('Content-Type', 'application/json');
   res.json({ error: 'BAD_REQUEST' });
   ```

4. ❌ **No ignorar IDs de correlación**

   ```typescript
   // Siempre propagar ID de correlación en respuesta
   res.setHeader('X-Correlation-Id', req.headers['x-correlation-id'] || generateId());
   ```

---

## Resultados de Validación

### Prueba: Cumplimiento de Contrato de API

**Piloto Node.js:**

```bash
curl -X POST http://localhost:3000/requests/day \
  -H "Content-Type: application/json" \
  -H "Idempotency-Key: test-123" \
  -d '{"day":"2025-12-25","employeeId":"...","deptId":"..."}'

# Response: 200 OK {"slotId":42, ...}
```

**Piloto .NET:**

```bash
curl -X POST http://localhost:5000/requests/day \
  -H "Content-Type: application/json" \
  -H "Idempotency-Key: test-123" \
  -d '{"day":"2025-12-25","employeeId":"...","deptId":"..."}'

# Response: 200 OK {"slotId":42, ...}
```

**Resultado:**

- ✅ Ambos pilotos retornan estructura de respuesta idéntica
- ✅ Ambos pilotos honran claves de idempotencia
- ✅ Ambos pilotos propagan IDs de correlación
- ✅ Ambos pilotos retornan los mismos códigos de estado HTTP para los mismos escenarios

### Prueba: Consistencia de Respuesta de Error

**Escenario: Sin Slots Disponibles**

**Node.js:**

```json
{
  "error": "NO_SLOTS_AVAILABLE",
  "message": "All slots for 2025-12-25 are already allocated",
  "details": { "day": "2025-12-25", "totalSlots": 3, "availableSlots": 0 }
}
```

**.NET:**

```json
{
  "error": "NO_SLOTS_AVAILABLE",
  "message": "All slots for 2025-12-25 are already allocated",
  "details": { "day": "2025-12-25", "totalSlots": 3, "availableSlots": 0 }
}
```

**Resultado:** ✅ Respuestas de error idénticas

---

## Decisiones Relacionadas

- [ADR-006](006-implement-idempotency-pattern.md) - Header Idempotency-Key requerido
- [ADR-008](008-complete-audit-trail.md) - Header X-Correlation-Id para rastreo
- [ADR-002](002-observability-stack.md) - IDs de correlación vinculan métricas/logs/traces

---

## Referencias

- [Mejores Prácticas de Diseño de API REST](https://restfulapi.net/)
- [Códigos de Estado HTTP](https://httpstatuses.com/)
- [Especificación OpenAPI](https://swagger.io/specification/)
- [RFC 7807: Detalles de Problemas para APIs HTTP](https://www.rfc-editor.org/rfc/rfc7807)
- [Claves de Idempotencia (Stripe)](https://stripe.com/docs/api/idempotent_requests)
