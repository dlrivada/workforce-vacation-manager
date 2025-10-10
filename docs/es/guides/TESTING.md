# Guía de Testing

Esta guía cubre los procedimientos de testing para ambos pilotos de asignación de vacaciones Node.js y .NET.

---

## Tabla de Contenidos

- [Prerequisitos](#prerequisitos)
- [Tests Unitarios](#tests-unitarios)
- [Tests de Integración](#tests-de-integración)
- [Tests de Carga](#tests-de-carga)
- [Testing Manual](#testing-manual)

---

## Prerequisitos

Antes de ejecutar tests, asegúrese de tener:

- Dependencias de desarrollo instaladas
- Bases de datos de test configuradas
- Docker ejecutándose (para tests de integración)
- Artillery instalado (para tests de carga)

---

## Tests Unitarios

### Piloto Node.js

```bash
# Navegar al piloto Node.js
cd piloto-NodeJs/api

# Instalar dependencias
npm install

# Ejecutar tests unitarios
npm test

# Ejecutar tests con cobertura
npm run test:coverage

# Modo watch para desarrollo
npm run test:watch
```

### Piloto .NET

```bash
# Navegar a solución .NET
cd piloto-Net

# Restaurar dependencias
dotnet restore

# Ejecutar todos los tests
dotnet test

# Ejecutar tests con cobertura
dotnet test /p:CollectCoverage=true

# Ejecutar proyecto de test específico
dotnet test src/Api.Tests/Api.Tests.csproj
```

---

## Tests de Integración

Los tests de integración requieren contenedores de base de datos ejecutándose.

### Configurar Bases de Datos de Test

```bash
# Iniciar bases de datos de test
docker-compose -f docker-compose.test.yml up -d

# Verificar que las bases de datos están ejecutándose
docker ps | grep -E "mysql|postgres"
```

### Ejecutar Tests de Integración

**Node.js:**
```bash
# Configurar entorno de test
export NODE_ENV=test
export DB_HOST=localhost
export DB_PORT=3306

# Ejecutar tests de integración
npm run test:integration
```

**.NET:**
```bash
# Configurar entorno de test
export ASPNETCORE_ENVIRONMENT=Test
export CONNECTIONSTRINGS__DEFAULTCONNECTION="Host=localhost;Database=vacations_test;Username=app;Password=app"

# Ejecutar tests de integración
dotnet test --filter Category=Integration
```

---

## Tests de Carga

Los tests de carga simulan escenarios de alta concurrencia usando Artillery.

### Prerequisitos

```bash
# Instalar Artillery globalmente
npm install -g artillery

# Verificar instalación
artillery --version
```

### Ejecutar Tests de Carga

**Piloto Node.js:**
```bash
# Iniciar API Node.js
docker-compose up -d vacation-nodejs

# Esperar que el servicio esté listo
sleep 5

# Ejecutar test de carga
artillery run tests/load/node-load-test.yml

# Generar reporte HTML
artillery run --output report.json tests/load/node-load-test.yml
artillery report report.json
```

**Piloto .NET:**
```bash
# Iniciar API .NET
docker-compose up -d vacation-dotnet

# Esperar que el servicio esté listo
sleep 5

# Ejecutar test de carga
artillery run tests/load/dotnet-load-test.yml

# Generar reporte HTML
artillery run --output report.json tests/load/dotnet-load-test.yml
artillery report report.json
```

### Configuración de Ejemplo de Artillery

```yaml
config:
  target: 'http://localhost:3000'
  phases:
    - duration: 60
      arrivalRate: 10
      name: "Calentamiento"
    - duration: 120
      arrivalRate: 50
      name: "Carga sostenida"
    - duration: 60
      arrivalRate: 100
      name: "Carga pico"

scenarios:
  - name: "Asignar día de vacaciones"
    flow:
      - post:
          url: "/requests/day"
          json:
            periodIdHex: "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"
            deptIdHex: "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb"
            employeeIdHex: "{{ $randomString() }}"
            day: "2025-12-25"
```

---

## Testing Manual

### Testing de Endpoints de API

Use curl o Postman para probar endpoints de API manualmente.

#### Asignar un Día

```bash
curl -X POST http://localhost:3000/requests/day \
  -H "Content-Type: application/json" \
  -H "Idempotency-Key: test-key-123" \
  -d '{
    "periodIdHex": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
    "deptIdHex": "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
    "employeeIdHex": "cccccccccccccccccccccccccccccccc",
    "day": "2025-12-25"
  }'
```

**Respuesta Esperada:**
```json
{
  "status": "SUCCESS",
  "day": "2025-12-25",
  "slotId": 12345
}
```

#### Asignar Semana Completa

```bash
curl -X POST http://localhost:3000/requests/week \
  -H "Content-Type: application/json" \
  -d '{
    "periodIdHex": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
    "deptIdHex": "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
    "employeeIdHex": "cccccccccccccccccccccccccccccccc",
    "startDay": "2025-12-23"
  }'
```

**Respuesta Esperada:**
```json
{
  "status": "SUCCESS",
  "startDay": "2025-12-23",
  "slots": [
    {"day": "2025-12-23", "slotId": 100},
    {"day": "2025-12-24", "slotId": 101},
    {"day": "2025-12-25", "slotId": 102},
    {"day": "2025-12-26", "slotId": 103},
    {"day": "2025-12-27", "slotId": 104},
    {"day": "2025-12-28", "slotId": 105},
    {"day": "2025-12-29", "slotId": 106}
  ]
}
```

#### Verificación de Salud

```bash
# Node.js
curl http://localhost:3000/health

# .NET
curl http://localhost:5000/health
```

---

## Escenarios de Test

### Test de Concurrencia

Probar que múltiples solicitudes concurrentes no causen condiciones de carrera.

```bash
# Ejecutar 10 solicitudes concurrentes para el mismo día
for i in {1..10}; do
  curl -X POST http://localhost:3000/requests/day \
    -H "Content-Type: application/json" \
    -d "{
      \"periodIdHex\": \"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa\",
      \"deptIdHex\": \"bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb\",
      \"employeeIdHex\": \"employee$(uuidgen)\",
      \"day\": \"2025-12-25\"
    }" &
done
wait
```

**Esperado:** Solo 3 solicitudes deberían tener éxito (3 slots por día)

### Test de Idempotencia

Probar que reintentar la misma solicitud retorna el mismo resultado.

```bash
# Primera solicitud
curl -X POST http://localhost:3000/requests/day \
  -H "Content-Type: application/json" \
  -H "Idempotency-Key: unique-key-12345" \
  -d '{
    "periodIdHex": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
    "deptIdHex": "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
    "employeeIdHex": "cccccccccccccccccccccccccccccccc",
    "day": "2025-12-25"
  }'

# Reintentar misma solicitud (debería retornar mismo resultado)
curl -X POST http://localhost:3000/requests/day \
  -H "Content-Type: application/json" \
  -H "Idempotency-Key: unique-key-12345" \
  -d '{
    "periodIdHex": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
    "deptIdHex": "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
    "employeeIdHex": "cccccccccccccccccccccccccccccccc",
    "day": "2025-12-25"
  }'
```

**Esperado:** Ambas solicitudes retornan el mismo slotId

---

## Métricas de Rendimiento

Métricas clave para monitorear durante tests de carga:

- **Tasa de solicitudes:** Solicitudes por segundo
- **Tiempo de respuesta:** Latencias P50, P95, P99
- **Tasa de errores:** Porcentaje de solicitudes fallidas
- **Throughput:** Asignaciones exitosas por segundo
- **Conexiones de base de datos:** Conteo de conexiones activas

---

## Limpieza

```bash
# Detener bases de datos de test
docker-compose -f docker-compose.test.yml down

# Remover datos de test
docker volume prune -f

# Limpiar artefactos de test
rm -rf coverage/
rm -rf test-results/
```

---

Para más información, ver:
- [Guía de Deployment](../guides/DEPLOYMENT.md)
- [Visión General de Arquitectura](../architecture/OVERVIEW.md)
