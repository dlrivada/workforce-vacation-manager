# ADR-009: Selección de MongoDB para Pilot-0

**Estado:** Aceptado

**Fecha:** 2024-09-01

**Decisores:** Equipo de arquitectura

**Historia Técnica:** Selección inicial de tecnología para la implementación base

---

## Contexto

Pilot-0 sirve como implementación base para documentar los requisitos del sistema de asignación de vacaciones y demostrar una solución funcional rápidamente. Necesitamos una base de datos que:

- Permita prototipado rápido sin definición rígida de esquema
- Soporte modelos de datos flexibles durante el descubrimiento de requisitos
- Proporcione patrones de consulta familiares para desarrolladores JavaScript
- Pueda manejar datos orientados a documentos (empleados, departamentos, slots)
- Se integre fácilmente con Node.js

La implementación base prioriza la velocidad de desarrollo sobre características de grado de producción, ya que su propósito es:

1. Validar requisitos de negocio
2. Proporcionar una referencia funcional para comparación
3. Documentar problemas arquitectónicos que surgen de patrones pre-modernos

---

## Decisión

Usar **MongoDB 5.0+** como base de datos para Pilot-0 con la siguiente estructura:

- **Colecciones:**
  - `employees` - Registros de trabajadores y RRHH
  - `dept_caps` - Configuraciones de capacidad de departamento
  - `day_slots` - Asignaciones diarias de vacaciones
  - `audit_events` - Registro de auditoría para todas las operaciones
  - `guaranteed_weeks` - Slots de semana pre-asignados

- **Driver:** Driver nativo de MongoDB para Node.js 4.x
- **Conexión:** Conexión directa a instancia única de MongoDB (sin replica set para base)
- **Validación de esquema:** Mínima, dependiendo de validación a nivel de aplicación

```javascript
// Ejemplo de estructura de documento
{
  "_id": ObjectId("..."),
  "deptIdHex": "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
  "day": ISODate("2026-12-25T00:00:00Z"),
  "slot": 1,
  "empIdHex": "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",
  "createdAt": ISODate("2024-09-15T10:30:00Z")
}
```

---

## Consecuencias

### Consecuencias Positivas

- **Desarrollo Rápido**: La naturaleza sin esquema permite iterar sobre el modelo de datos rápidamente
- **Integración Familiar con JavaScript**: Los objetos nativos se mapean directamente a documentos
- **Lenguaje de Consulta Rico**: El pipeline de agregación de MongoDB es útil para analíticas
- **Baja Sobrecarga de Configuración**: Contenedor Docker único, no se necesitan herramientas de migración
- **Modelo de Documento se Ajusta al Dominio**: Los documentos anidados funcionan bien para estructuras de departamento

### Consecuencias Negativas

- **Sin Bloqueo a Nivel de Fila**: MongoDB carece de `FOR UPDATE SKIP LOCKED` causando condiciones de carrera durante asignación de slots de alta concurrencia
- **Soporte de Transacciones Limitado**: Solo atomicidad de documento único; transacciones multi-documento requieren replica set (no usado en base)
- **Riesgos de Consistencia Eventual**: Sin bloqueo apropiado, ocurren asignaciones duplicadas bajo carga
- **Rendimiento Bajo Contención**: Los bloqueos a nivel de documento causan contención cuando múltiples trabajadores apuntan al mismo día/departamento

### Consecuencias Neutrales

- **Ruta de Migración**: Los pilotos futuros (piloto-NodeJs, piloto-Net) usarán bases de datos relacionales con bloqueo apropiado a nivel de fila
- **Valor de Aprendizaje**: Las limitaciones de MongoDB en este caso de uso se convierten en momentos de enseñanza documentados en [PILOT0_PROBLEMS.md](../../architecture/PILOT0_PROBLEMS.md)

---

## Alternativas Consideradas

### Alternativa 1: PostgreSQL

**Ventajas:**

- Bloqueo a nivel de fila con `FOR UPDATE SKIP LOCKED`
- Transacciones ACID listas para usar
- Garantías de consistencia fuerte
- Mejor control de concurrencia

**Desventajas:**

- Requiere migraciones de esquema y planificación por adelantado
- Desarrollo inicial más lento durante el descubrimiento de requisitos
- Configuración más compleja para desarrolladores Node.js no familiarizados con SQL

**Por qué se rechazó:** Pilot-0 prioriza prototipado rápido sobre características de producción. Las fortalezas de PostgreSQL (que son críticas para producción) ralentizarían el desarrollo inicial. Estas fortalezas se aprovechan en piloto-Net en su lugar.

### Alternativa 2: MySQL

**Ventajas:**

- Transacciones ACID y bloqueo a nivel de fila
- Amplia adopción y herramientas
- Buena integración con Node.js (driver mysql2)

**Desventajas:**

- Rigidez de esquema similar a PostgreSQL
- Características de bloqueo menos avanzadas que PostgreSQL (sin `SKIP LOCKED` hasta 8.0)
- Fase de prototipado más lenta

**Por qué se rechazó:** Mismo razonamiento que PostgreSQL, además las características de bloqueo de MySQL van detrás de PostgreSQL. MySQL se usa en piloto-NodeJs para demostrar un punto medio.

### Alternativa 3: SQLite

**Ventajas:**

- Configuración cero
- Sin servidor (basado en archivo)
- Compatible con ACID

**Desventajas:**

- Pobre concurrencia (solo bloqueo a nivel de base de datos)
- No adecuado ni siquiera para pruebas base de asignaciones concurrentes
- Escalabilidad limitada

**Por qué se rechazó:** Las limitaciones de concurrencia de SQLite son peores que las de MongoDB, haciéndolo inadecuado para demostrar el problema de asignación bajo carga.

---

## Notas de Implementación

- MongoDB se ejecuta en Docker usando la imagen oficial `mongo:5.0`
- Cadena de conexión: `mongodb://mongo:27017/vacations`
- Sin autenticación en ambiente de desarrollo (red interna Docker)
- Índices creados al inicio de la aplicación:

  ```javascript
  db.day_slots.createIndex({ deptIdHex: 1, day: 1, slot: 1 }, { unique: true });
  db.employees.createIndex({ empIdHex: 1 }, { unique: true });
  ```

- Exportador Prometheus: `percona/mongodb_exporter` para observabilidad
- Persistencia de datos: Volumen Docker `pilot0-mongo-data`

**Cronología:**

- 2024-09-01: Configuración inicial de MongoDB
- 2024-09-15: Todas las colecciones e índices definidos
- 2024-10-01: Problemas de condición de carrera documentados
- 2025-01-05: Comienza comparación con pilotos de BD relacional

---

## Decisiones Relacionadas

- [ADR-005](005-use-pessimistic-locking.md) - Documenta el problema de bloqueo que esta decisión crea
- [ADR-010](010-nodejs-platform-pilot0.md) - Elección de plataforma Node.js para Pilot-0
- [ADR-007](007-two-phase-commit-for-weeks.md) - Problemas de atomicidad de asignación de semana derivados de limitaciones de MongoDB
- [ADR-012](012-split-mysql-for-nodejs.md) - Contrasta con MySQL usado en piloto-NodeJs
- [ADR-018](018-split-postgresql-for-dotnet.md) - Contrasta con PostgreSQL usado en piloto-Net

---

## Referencias

- [MongoDB Node.js Driver Documentation](https://mongodb.github.io/node-mongodb-native/)
- [MongoDB Transactions Documentation](https://www.mongodb.com/docs/manual/core/transactions/)
- [Pilot-0 Problems Documentation](../../architecture/PILOT0_PROBLEMS.md)
- [MongoDB Best Practices for Node.js](https://www.mongodb.com/docs/drivers/node/current/fundamentals/connection/)
