# Guía de Archivos de Peticiones HTTP

**Fecha:** 6 de octubre de 2025
**Estado:** ✅ Completo

---

## Resumen

Cada piloto incluye un archivo `api-requests.http` que proporciona peticiones HTTP listas para usar para probar y explorar la API. Estos archivos son compatibles con múltiples herramientas e IDEs.

---

## Archivos Disponibles

| Piloto | Ubicación del Archivo | Puerto | Protocolo |
|--------|----------------------|--------|-----------|
| **Piloto-Net** | `piloto-Net/api-requests.http` | 5000 | HTTPS |
| **Piloto-NodeJs** | `piloto-NodeJs/api-requests.http` | 3000 | HTTP |
| **Piloto-0 (Legacy)** | `piloto-0/api-requests.http` | 3001 | HTTP |

---

## Cómo Usar

### Opción 1: Visual Studio Code (Recomendado)

1. **Instalar la extensión REST Client:**
   - Abrir VS Code
   - Ir a Extensiones (Ctrl+Shift+X)
   - Buscar "REST Client" de Huachao Mao
   - Hacer clic en Instalar

2. **Abrir cualquier archivo `.http`:**
   ```bash
   code piloto-Net/api-requests.http
   ```

3. **Enviar peticiones:**
   - Hacer clic en "Send Request" encima de cualquier petición
   - O usar `Ctrl+Alt+R` (Windows/Linux) / `Cmd+Alt+R` (Mac)

4. **Ver respuesta:**
   - La respuesta aparece en una nueva pestaña
   - Se muestra código de estado, cabeceras y cuerpo

**Características:**
- ✅ Resaltado de sintaxis
- ✅ IntelliSense para variables
- ✅ Historial de respuestas
- ✅ Soporte de variables de entorno
- ✅ Importar/exportar a Postman

---

### Opción 2: Visual Studio (Windows)

1. **Soporte integrado** - ¡No necesita extensión!

2. **Abrir cualquier archivo `.http`:**
   - Archivo → Abrir → Seleccionar archivo `.http`
   - O arrastrar y soltar en Visual Studio

3. **Enviar peticiones:**
   - Hacer clic en el botón verde ▶️ junto a cada petición
   - O clic derecho → "Ejecutar Petición"

4. **Ver respuesta:**
   - La respuesta aparece en la ventana de Salida
   - Muestra código de estado, cabeceras y cuerpo

**Características:**
- ✅ Integración nativa con .NET
- ✅ IntelliSense completo
- ✅ Soporte de depuración
- ✅ Configuración de entornos

---

### Opción 3: IDEs JetBrains (Rider, IntelliJ, WebStorm)

1. **Soporte integrado** - ¡No necesita plugin!

2. **Abrir cualquier archivo `.http`:**
   - Clic derecho en archivo → Ejecutar
   - O hacer clic en el icono verde ▶️ en el margen

3. **Enviar peticiones:**
   - Hacer clic en ▶️ junto a cualquier petición
   - O usar atajo de teclado

4. **Ver respuesta:**
   - La respuesta aparece en la ventana de herramientas Ejecutar
   - Se muestran cabeceras y cuerpo completos

**Características:**
- ✅ Gestión de entornos
- ✅ Comparación de respuestas
- ✅ Plantillas en vivo
- ✅ Autocompletado de código

---

### Opción 4: Importar a Postman

1. **Abrir Postman**

2. **Importar:**
   - Hacer clic en botón "Import"
   - Seleccionar "File"
   - Elegir cualquier archivo `api-requests.http`
   - Hacer clic en "Import"

3. **Usar colección:**
   - Todas las peticiones se importan como colección
   - Editar variables según necesidad
   - Ejecutar peticiones normalmente

---

### Opción 5: Importar a Insomnia

1. **Abrir Insomnia**

2. **Importar:**
   - Create → File
   - Seleccionar `api-requests.http`
   - Hacer clic en "Import"

3. **Usar peticiones:**
   - Las peticiones aparecen en el espacio de trabajo
   - Ejecutar normalmente

---

### Opción 6: cURL (Línea de Comandos)

Extraer las peticiones manualmente y usar curl:

```bash
# Ejemplo de piloto-Net/api-requests.http
curl -X POST https://localhost:5000/requests/day \
  -H "Content-Type: application/json" \
  -H "Idempotency-Key: test-001" \
  -d '{
    "periodIdHex": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
    "deptIdHex": "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
    "employeeIdHex": "cccccccccccccccccccccccccccccccc",
    "day": "2025-06-15"
  }' \
  -k
```

---

## Estructura de Archivos

Cada archivo `.http` contiene:

### 1. Comentarios de Cabecera
- Nombre y descripción de la API
- Información de puerto y protocolo
- Instrucciones de uso

### 2. Sección de Variables
```http
@baseUrl = http://localhost:3000
@contentType = application/json
```

### 3. Secciones de Peticiones
- **Chequeos de salud** - Verificar que el servicio está corriendo
- **Endpoints de documentación** - Swagger UI, especificación OpenAPI
- **Asignación de días** - Peticiones de un solo día con ejemplos
- **Asignación de semanas** - Peticiones de semana completa
- **Endpoints de administración/HR** - Bootstrap, limpieza, day-allocations, check-duplicates, audit-trail, check-constraints, stats
- **Casos extremos** - Escenarios de error y pruebas de validación

### 4. Ejemplos para Cada Endpoint
- ✅ Casos de éxito
- ✅ Errores de validación (400)
- ✅ Errores de lógica de negocio (409)
- ✅ Pruebas de idempotencia
- ✅ Ejemplos de concurrencia
- ✅ Consultas de investigación HR (endpoints admin)

---

## Casos de Uso Comunes

### Probar una Nueva Funcionalidad

1. Iniciar los servicios:
   ```bash
   cd piloto-NodeJs
   docker-compose up -d
   ```

2. Abrir `piloto-NodeJs/api-requests.http`

3. Enviar petición de health check

4. Enviar tus peticiones de prueba

5. Verificar respuestas

### Explorar la API

1. Abrir cualquier archivo `api-requests.http`

2. Leer los comentarios explicando cada endpoint

3. Hacer clic en "Send Request" para ver respuestas en vivo

4. Modificar cuerpos de petición para experimentar

### Demostrar las Diferencias

Comparar los 3 archivos lado a lado para ver:

- **Diferencias en estructura de endpoints:**
  - Legacy: `POST /request` con parámetro `type`
  - Moderno: `POST /requests/day` y `POST /requests/week`

- **Diferencias en formato de petición:**
  - Legacy: `{"employeeId": "emp1", "period": "2026", "day": "2026-06-15"}`
  - Moderno: `{"periodIdHex": "aaa...", "deptIdHex": "bbb...", "employeeIdHex": "ccc...", "day": "2025-06-15"}`

- **Diferencias en características:**
  - Legacy: Sin idempotencia, sin transacciones
  - Moderno: Soporte de idempotencia, operaciones atómicas

### Preparación de Pruebas de Carga

Usar los archivos `.http` para:

1. Verificar que los endpoints funcionan
2. Obtener formatos exactos de peticiones
3. Probar casos extremos
4. Generar scripts de Artillery/JMeter

---

## Variables y Personalización

### Usar Variables

```http
@baseUrl = http://localhost:3000
@employeeId = cccccccccccccccccccccccccccccccc

POST {{baseUrl}}/requests/day
{
  "employeeIdHex": "{{employeeId}}"
}
```

### Variables Específicas de Entorno

Crear archivos `.http` separados o usar archivos de entorno:

```http
# development.http
@baseUrl = http://localhost:3000

# production.http
@baseUrl = https://api.production.com
```

### Variables Dinámicas (VS Code REST Client)

```http
# Generar GUID aleatorio
"employeeIdHex": "{{$guid}}"

# Generar entero aleatorio
"employeeId": "emp-{{$randomInt}}"

# Timestamp actual
"requestedAt": "{{$timestamp}}"
```

---

## Consejos y Mejores Prácticas

### 1. Mantener Peticiones Organizadas
- Agrupar por funcionalidad (salud, día, semana, admin)
- Añadir comentarios claros
- Usar separadores (`###`)

### 2. Usar Nombres Descriptivos
```http
### Asignar un solo día (caso de éxito)
POST {{baseUrl}}/requests/day
```

### 3. Incluir Resultados Esperados
```http
### Debería retornar 400 - formato de fecha inválido
POST {{baseUrl}}/requests/day
{
  "day": "fecha-invalida"
}
```

### 4. Probar Tanto Éxito como Fallo
- Incluir peticiones válidas
- Incluir errores de validación
- Incluir errores de lógica de negocio

### 5. Documentar Idempotencia
```http
### Primera petición - debería tener éxito
Idempotency-Key: test-001

### Reintento - debería retornar mismo resultado
Idempotency-Key: test-001
```

---

## Solución de Problemas

### Conexión Rechazada

**Problema:** No se puede conectar a la API

**Solución:**
```bash
# Verificar si los servicios están corriendo
docker ps

# Iniciar servicios si es necesario
cd piloto-NodeJs
docker-compose up -d
```

### Errores de Certificado (HTTPS)

**Problema:** Error de certificado SSL en piloto-Net (puerto 5000)

**Solución:**
- Usar flag `-k` en curl
- En VS Code REST Client, añadir a configuración:
  ```json
  {
    "rest-client.requestOptions": {
      "strictSSL": false
    }
  }
  ```
- En Visual Studio: Aceptar certificado auto-firmado

### 404 No Encontrado

**Problema:** El endpoint retorna 404

**Solución:**
- Verificar que el servicio está corriendo
- Verificar número de puerto en `@baseUrl`
- Verificar ruta del endpoint en documentación de API
- Revisar Swagger UI para rutas correctas

### 400 Petición Incorrecta

**Problema:** Error de validación

**Solución:**
- Verificar formato del cuerpo de la petición
- Verificar que todos los campos requeridos están presentes
- Verificar tipos de datos (strings, fechas, etc.)
- Ver cuerpo de respuesta para mensaje de error detallado

---

## Integración con CI/CD

Puedes usar estos archivos `.http` en pruebas automatizadas:

### Usando httpyac (herramienta CLI)

```bash
# Instalar
npm install -g httpyac

# Ejecutar todas las peticiones
httpyac piloto-NodeJs/api-requests.http

# Ejecutar petición específica
httpyac piloto-NodeJs/api-requests.http --filter "Health Check"
```

---

## Recursos Adicionales

- **Swagger UI:**
  - Piloto-Net: https://localhost:5000/swagger
  - Piloto-NodeJs: http://localhost:3000/api-docs
  - Piloto-0: http://localhost:3001/api-docs

- **Especificaciones OpenAPI:**
  - Formato JSON disponible en `/api-docs/json` en cada piloto

- **Documentación REST Client:**
  - https://marketplace.visualstudio.com/items?itemName=humao.rest-client

- **Archivos HTTP de Visual Studio:**
  - https://learn.microsoft.com/es-es/aspnet/core/test/http-files

---

## Resumen

✅ **3 archivos `.http` creados** - Uno para cada piloto
✅ **Compatible con múltiples herramientas** - VS Code, Visual Studio, Rider, IntelliJ, Postman
✅ **Ejemplos completos** - Éxito, errores, casos extremos
✅ **Bien documentado** - Comentarios explican cada petición
✅ **Listo para producción** - Puede usarse como documentación de API

**Próximos Pasos:**
1. Abrir cualquier archivo `.http` en tu IDE
2. Instalar extensión REST Client si usas VS Code
3. Empezar a hacer clic en "Send Request" para explorar las APIs
4. Personalizar para tus propias necesidades de prueba

---

**Última Actualización:** 6 de octubre de 2025
