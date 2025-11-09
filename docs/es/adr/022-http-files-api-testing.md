# ADR-022: Archivos .http para Testing Manual de API

**Estado:** Aceptado

**Fecha:** 2025-01-20

**Decisores:** Equipo de arquitectura

**Historia Técnica:** Herramientas de desarrollador para testing manual de API y documentación

---

## Contexto

Los desarrolladores necesitan una forma de:

- Testear manualmente endpoints de API durante desarrollo
- Documentar ejemplos de request/response de API
- Compartir patrones de uso de API con miembros del equipo
- Iterar rápidamente sobre comportamiento de endpoints sin escribir tests de integración
- Controlar versión de casos de test de API junto con el código

Requisitos:

- Formato simple, basado en texto (sin colecciones binarias)
- Funciona en múltiples IDEs (Visual Studio, VS Code, Rider)
- Soporta variables (URL base, tokens de auth)
- Puede incluir headers, cuerpos de request, parámetros de query
- Rápido de escribir y ejecutar

Alternativas:

- Colecciones Postman (formato JSON, requiere app Postman)
- Scripts curl (no fácilmente compartibles o documentados)
- Tests de integración (demasiado pesados para testing manual rápido)
- Swagger UI (generado, no personalizable para casos de test específicos)

---

## Decisión

Usar **archivos .http** para testing manual de API y documentación en piloto-Net:

- **Formato:** Formato HTTP Request in Editor (sintaxis HTTP compatible con RFC)
- **Ubicación:** `piloto-Net/api-requests.http` (un archivo por piloto)
- **Soporte IDE:**
  - VS Code: Extensión REST Client
  - Visual Studio: HTTP Editor nativo (incorporado desde VS 2022)
  - Rider: HTTP Client (incorporado)
- **Variables:** Definir en `http-client.env.json` o comentarios inline
- **Control de Versión:** Commiteado a git (parte de documentación)

```http
### Variables
@baseUrl = https://localhost:5000
@deptId = aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa
@empId = bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb

###############################################################################
# Worker Endpoints
###############################################################################

### Allocate Day - Success Case
POST {{baseUrl}}/requests/day
Content-Type: application/json

{
  "deptIdHex": "{{deptId}}",
  "day": "2026-12-25",
  "empIdHex": "{{empId}}"
}

### Allocate Day - Invalid Date
POST {{baseUrl}}/requests/day
Content-Type: application/json

{
  "deptIdHex": "{{deptId}}",
  "day": "invalid-date",
  "empIdHex": "{{empId}}"
}

### Allocate Week - 5 Business Days
POST {{baseUrl}}/requests/week
Content-Type: application/json

{
  "deptIdHex": "{{deptId}}",
  "weekStartDay": "2026-08-03",
  "empIdHex": "{{empId}}"
}

###############################################################################
# Admin Endpoints
###############################################################################

### Get Stats
GET {{baseUrl}}/admin/stats

### Check Duplicates
GET {{baseUrl}}/admin/check-duplicates

### Get Day Allocations - Filter by Department and Day
GET {{baseUrl}}/admin/day-allocations?day=2026-12-25&deptIdHex={{deptId}}

### Audit Trail - All Events
GET {{baseUrl}}/admin/audit-trail

### Audit Trail - Filter by Correlation ID
GET {{baseUrl}}/admin/audit-trail?correlationId=abc123

### Audit Trail - Filter by Day
GET {{baseUrl}}/admin/audit-trail?day=2026-12-25

### Bootstrap Database (Create Slots for 2 Years)
POST {{baseUrl}}/admin/bootstrap
Content-Type: application/json

###############################################################################
# Observability Endpoints
###############################################################################

### Health Check
GET {{baseUrl}}/health

### Prometheus Metrics
GET {{baseUrl}}/metrics
```

---

## Consecuencias

### Consecuencias Positivas

- **Control de Versión**: Vive en git junto con código, cambios rastreados a lo largo del tiempo
- **Formato Simple**: Sintaxis HTTP de texto plano, legible para humanos
- **Sin Herramientas Externas**: Funciona en VS Code (REST Client), Visual Studio, Rider nativamente
- **Iteración Rápida**: Ejecutar requests con atajo de teclado (Ctrl+Alt+R en VS Code)
- **Documentación**: Sirve como ejemplos vivos de uso de API
- **Compartible**: Miembros del equipo pueden clonar repo y ejecutar requests inmediatamente

### Consecuencias Negativas

- **Sin Automatización de Tests**: No adecuado para CI/CD (usar tests de integración xUnit en su lugar)
- **Sin Aserciones**: No puede verificar cuerpo/códigos de estado de respuesta (solo inspección manual)
- **Scripting Limitado**: Sin scripts pre-request, scripts de test como Postman
- **Dependencia IDE**: Requiere extensión REST Client en VS Code (no incorporado)
- **Sin Colecciones**: Menos organización que carpetas Postman (usar comentarios/secciones en su lugar)

### Consecuencias Neutrales

- **Alternativa Postman**: El equipo aún puede usar Postman para flujos de trabajo complejos si es necesario
- **Complemento Test de Integración**: Archivos .http para tests manuales rápidos, xUnit para tests automatizados
- **Solapamiento OpenAPI**: Swagger UI también documenta API, pero archivos .http muestran casos de test específicos

---

## Alternativas Consideradas

### Alternativa 1: Colecciones Postman

**Ventajas:**

- UI rica (historial, colecciones, entornos)
- Scripts pre-request y tests (JavaScript)
- Puede ejecutarse en CI con newman CLI
- Características de colaboración de equipo (Postman Cloud)
- Auto-generar snippets de código (curl, C#, etc.)

**Desventajas:**

- Formato JSON binario (no legible para humanos)
- Requiere app desktop Postman o app web
- No fácilmente controlable por versión (diffs JSON grandes)
- Vendor lock-in (formato específico Postman)
- Excesivo para testing simple de API REST

**Por qué se rechazó:** Postman es poderoso pero pesado. Los archivos .http son más simples, amigables con control de versión, y funcionan en cualquier IDE. Para escenarios de testing complejos (flujos auth, requests encadenados), usamos tests de integración xUnit en su lugar.

### Alternativa 2: Scripts curl (Bash/PowerShell)

**Ventajas:**

- Universal (funciona en cualquier plataforma con curl)
- Scripteable (puede encadenar requests, parsear respuestas)
- Sin dependencia IDE

**Desventajas:**

- Difícil de leer y mantener (escapar comillas, continuaciones de línea)
- No auto-documentado (sin formato estructurado)
- Difícil de compartir (requiere copiar/pegar comandos)
- Sin integración IDE (sin syntax highlighting, atajos de ejecución)

**Ejemplo:**

```bash
curl -k -X POST https://localhost:5000/requests/day \
  -H "Content-Type: application/json" \
  -d '{"deptIdHex":"aaa...","day":"2026-12-25","empIdHex":"bbb..."}'
```

**Por qué se rechazó:** curl es genial para comandos únicos pero pobre para documentación y compartir. Los archivos .http son más legibles y mejor integrados con IDEs.

### Alternativa 3: Swagger UI (Auto-Generado)

**Ventajas:**

- Auto-generado desde spec OpenAPI
- Interactivo (ejecutar requests en navegador)
- Sin mantenimiento manual (permanece sincronizado con código)
- Bueno para consumidores externos de API

**Desventajas:**

- Genérico (sin escenarios de test personalizados)
- No puede commitear casos de test específicos a git
- Requiere servidor corriendo para usar
- Menos flexible que archivos .http personalizados

**Por qué se rechazó:** Swagger UI complementa archivos .http (para docs externas) pero no los reemplaza. Los archivos .http permiten a desarrolladores crear escenarios de test específicos y commitearlos a control de versión.

---

## Notas de Implementación

### Configuración VS Code (Extensión REST Client)

1. Instalar extensión: `humao.rest-client`
2. Abrir `api-requests.http`
3. Hacer clic en "Send Request" sobre cada sección `###` o presionar `Ctrl+Alt+R`
4. La respuesta aparece en panel dividido

### Visual Studio 2022+ (HTTP Editor Incorporado)

1. Abrir archivo `.http` en Visual Studio
2. Hacer clic en botón verde play junto a cada request
3. La respuesta aparece en ventana Output

### Rider (HTTP Client Incorporado)

1. Abrir archivo `.http` en Rider
2. Hacer clic en icono play junto a cada request
3. La respuesta aparece en tab HTTP Response

### Variables de Entorno (http-client.env.json)

```json
{
  "dev": {
    "baseUrl": "https://localhost:5000",
    "deptId": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
    "empId": "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb"
  },
  "docker": {
    "baseUrl": "http://localhost:5000",
    "deptId": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
    "empId": "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb"
  }
}
```

**Uso en archivo .http:**

```http
@baseUrl = {{$dotenv baseUrl}}
```

### Organizar Requests

Usar `###` para separar requests y comentarios `#` para documentación:

```http
###############################################################################
# Authentication (Future)
###############################################################################

# Login and obtain JWT token
### Login
POST {{baseUrl}}/auth/login
Content-Type: application/json

{
  "username": "admin",
  "password": "admin123"
}

###############################################################################
# Worker Requests (Authenticated)
###############################################################################

### Allocate Day with JWT
POST {{baseUrl}}/requests/day
Authorization: Bearer {{jwt_token}}
Content-Type: application/json

{
  "deptIdHex": "{{deptId}}",
  "day": "2026-12-25",
  "empIdHex": "{{empId}}"
}
```

---

## Decisiones Relacionadas

- [ADR-024](024-minimal-apis-dotnet.md) - Endpoints Minimal APIs documentados en archivos .http
- [ADR-023](023-xunit-testing-framework-dotnet.md) - xUnit para tests automatizados, .http para tests manuales
- [ADR-003](003-api-contract-design.md) - Diseño de contrato API documentado en OpenAPI y archivos .http

---

## Referencias

- [VS Code REST Client Extension](https://marketplace.visualstudio.com/items?itemName=humao.rest-client)
- [Visual Studio HTTP Editor](https://learn.microsoft.com/en-us/aspnet/core/test/http-files)
- [Rider HTTP Client](https://www.jetbrains.com/help/rider/Http_client_in__product__code_editor.html)
- [HTTP Request Syntax (RFC 7230)](https://tools.ietf.org/html/rfc7230)
- [.http File Format Examples](https://github.com/jetbrains/http-request-in-editor-spec/blob/master/spec.md)
