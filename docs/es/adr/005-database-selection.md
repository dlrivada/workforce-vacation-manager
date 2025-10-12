# ADR-005: Selección de Base de Datos: MySQL vs PostgreSQL

**Estado:** ✅ Aceptado

**Fecha:** 2025-10-01

**Decisores:** Equipo de Arquitectura, Equipo de Desarrollo, Equipo de DevOps

**Historia Técnica:** Seleccionar sistema de base de datos para ambas implementaciones piloto de Node.js y .NET, asegurando soporte para características críticas de concurrencia.

---

## Contexto

El sistema de asignación de vacaciones requiere características específicas de base de datos para corrección y rendimiento:

**Requisitos Críticos:**
- Soporte de `FOR UPDATE SKIP LOCKED` (bloqueo pesimista sin bloquear)
- Transacciones ACID (atomicidad para asignaciones de semanas)
- Soporte de columnas JSON (detalles de registro de auditoría, respuestas de idempotencia)
- Buen pooling de conexiones (manejar 200+ solicitudes concurrentes)
- Rendimiento de índices (múltiples cláusulas WHERE, consultas de ruta JSON)

**No Críticos Pero Deseados:**
- Ecosistema maduro (soporte ORM, herramientas, comunidad)
- Soporte Docker (entornos dev/test/prod)
- Listo para la nube (RDS, Aurora, Cloud SQL)
- Eficiencia de costos (licencias, hosting)

**Restricciones del Equipo:**
- Equipo Node.js familiarizado con MySQL (proyectos previos)
- Equipo .NET familiarizado con SQL Server (experiencia empresarial)
- Equipo DevOps tiene experiencia con PostgreSQL (otros proyectos)
- Presupuesto: Preferir código abierto (sin costos de licencias)

**Candidatos de Base de Datos:**

**✅ Finalistas (comparación detallada abajo):**
1. **MySQL 8.0+** - RDBMS popular, maduro, código abierto con `FOR UPDATE SKIP LOCKED`
2. **PostgreSQL 14+** - RDBMS rico en características, compatible con ACID, código abierto con soporte JSON superior
3. **SQL Server 2019** - RDBMS nivel empresarial, familiar para el equipo .NET, licencias comerciales

**❌ Rechazadas temprano (requisitos críticos faltantes):**

4. **MongoDB** ⚠️ - **Usada en Piloto-0, causó problemas críticos en producción:**
   - Condiciones de carrera por falta de bloqueo a nivel de fila
   - Sobreventa y asignaciones parciales bajo carga concurrente
   - Sin equivalente de `FOR UPDATE SKIP LOCKED`
   - **Decisión ejecutiva requerida:** Migrar fuera de la base de datos del Piloto-0 (análisis detallado en Alternativa 5)
5. **SQLite** - Sin `FOR UPDATE SKIP LOCKED`, concurrencia limitada, no adecuada para cargas de trabajo multi-usuario
6. **Bases de datos específicas de nube** - Aurora Serverless, Cosmos DB, Cloud Spanner (vendor lock-in, alto costo, brechas de características)
7. **Otras NoSQL** - DynamoDB, Cassandra, Redis (sin bloqueo pesimista, sin ACID con consistencia fuerte)
8. **SQL Distribuido** - CockroachDB, YugabyteDB (excesivo para piloto de región única, complejidad añadida)

---

## Decisión

Usaremos **MySQL 8.0+ para el piloto Node.js** y **PostgreSQL 14+ para el piloto .NET** para comparar rendimiento y experiencia del desarrollador en el mundo real.

### Justificación

**Por qué MySQL para Node.js:**
- Equipo Node.js ya familiarizado con MySQL
- TypeORM tiene excelente soporte para MySQL
- MySQL 8.0+ soporta `FOR UPDATE SKIP LOCKED` (desde 8.0.1)
- Motor InnoDB proporciona garantías ACID
- Tipo de columna JSON con consultas de ruta JSON
- Imagen oficial Docker bien mantenida
- Aurora MySQL disponible para producción (AWS)

**Por qué PostgreSQL para .NET:**
- Equipo .NET quiere aprender base de datos moderna de código abierto
- PostgreSQL tiene soporte JSON superior (tipo `jsonb`, índices GIN)
- `FOR UPDATE SKIP LOCKED` soportado desde PostgreSQL 9.5
- Manejo de concurrencia superior (MVCC)
- Dapper funciona perfectamente con PostgreSQL (driver Npgsql)
- Cloud SQL para PostgreSQL disponible (GCP)
- Mejor vacuum/MVCC para cargas de trabajo de alta escritura

**Por qué No SQL Server:**
- Costos de licencias ($1,000+ por núcleo para Standard Edition)
- Soporte Docker limitado en Linux (restricciones de express edition)
- El equipo quiere evaluar alternativas de código abierto
- `FOR UPDATE SKIP LOCKED` no disponible (modelo de bloqueo diferente)

### Implementación

**Node.js + MySQL:**
```typescript
// ormconfig.json
{
  "type": "mysql",
  "host": "localhost",
  "port": 3306,
  "username": "vacations",
  "password": "secret",
  "database": "vacations_nodejs",
  "entities": ["src/**/*.entity.ts"],
  "synchronize": false,
  "logging": true,
  "extra": {
    "connectionLimit": 50,
    "queueLimit": 0
  }
}

// Uso
const slot = await queryRunner.manager
  .createQueryBuilder(DaySlot, 'slot')
  .where('day = :day', { day })
  .setLock('pessimistic_write_or_fail')  // FOR UPDATE SKIP LOCKED
  .getOne();
```

**Docker Compose (Node.js + MySQL):**
```yaml
services:
  db-nodejs:
    image: mysql:8.0
    environment:
      MYSQL_ROOT_PASSWORD: root
      MYSQL_DATABASE: vacations_nodejs
      MYSQL_USER: vacations
      MYSQL_PASSWORD: secret
    ports:
      - "3306:3306"
    volumes:
      - mysql-data:/var/lib/mysql
    command: --default-authentication-plugin=mysql_native_password
```

**.NET + PostgreSQL:**
```csharp
// appsettings.json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=vacations_dotnet;Username=vacations;Password=secret;Maximum Pool Size=50"
  }
}

// Uso
var slotId = await connection.QueryFirstOrDefaultAsync<int?>(
    @"SELECT id FROM day_slots
      WHERE day = @day AND status = 'AVAILABLE'
      FOR UPDATE SKIP LOCKED
      LIMIT 1",
    new { day },
    transaction
);
```

**Docker Compose (.NET + PostgreSQL):**
```yaml
services:
  db-dotnet:
    image: postgres:14
    environment:
      POSTGRES_DB: vacations_dotnet
      POSTGRES_USER: vacations
      POSTGRES_PASSWORD: secret
    ports:
      - "5432:5432"
    volumes:
      - postgres-data:/var/lib/postgresql/data
```

### Matriz de Comparación de Características

| Característica | MySQL 8.0 | PostgreSQL 14 | SQL Server 2019 |
|---------|-----------|---------------|-----------------|
| **FOR UPDATE SKIP LOCKED** | ✅ Sí (8.0.1+) | ✅ Sí (9.5+) | ❌ No (usa hints READPAST) |
| **Soporte JSON** | ✅ Tipo JSON | ✅ Tipo JSONB (mejor) | ✅ NVARCHAR(MAX) |
| **Indexación JSON** | ⚠️ Índices funcionales | ✅ Índices GIN | ⚠️ Columnas calculadas |
| **Transacciones ACID** | ✅ InnoDB | ✅ Nativo | ✅ Nativo |
| **Licencias** | ✅ Código abierto (GPL) | ✅ Código abierto (PostgreSQL) | ❌ Comercial ($$$) |
| **Soporte Docker** | ✅ Excelente | ✅ Excelente | ⚠️ Limitaciones de Express |
| **Soporte TypeORM** | ✅ Excelente | ✅ Bueno | ✅ Bueno |
| **Soporte Dapper** | ✅ Bueno (MySqlConnector) | ✅ Excelente (Npgsql) | ✅ Nativo |
| **Opciones de Nube** | ✅ RDS, Aurora | ✅ RDS, Cloud SQL | ✅ Azure SQL |
| **Rendimiento (Escrituras)** | ⚠️ Bueno | ✅ Excelente (MVCC) | ✅ Bueno |

---

## Consecuencias

### Consecuencias Positivas

- ✅ **Ambos Pilotos Cubiertos:** Puede evaluar dos bases de datos principales de código abierto
- ✅ **Sin Costos de Licencias:** MySQL y PostgreSQL son gratuitos (código abierto)
- ✅ **Características Críticas Disponibles:** Ambos soportan `FOR UPDATE SKIP LOCKED`
- ✅ **Listos para la Nube:** Ambos tienen ofertas de nube administrada (RDS, Aurora, Cloud SQL)
- ✅ **Aprendizaje del Equipo:** Equipo Node.js se mantiene con stack familiar, equipo .NET aprende PostgreSQL
- ✅ **Soporte Docker:** Ambos tienen excelentes imágenes oficiales de Docker

### Consecuencias Negativas

- ⚠️ **Dos Bases de Datos para Mantener:** Diferentes estrategias de respaldo, monitoreo, ajuste
  - **Mitigación:** Ambas son similares en operación, conocimiento compartido de DevOps
- ⚠️ **Diferencias de Dialecto SQL:** Variaciones menores de sintaxis (LIMIT vs TOP, auto-increment vs SERIAL)
  - **Mitigación:** Los ORMs abstraen la mayoría de las diferencias (TypeORM, Dapper)
- ⚠️ **Diferentes Herramientas:** MySQL Workbench vs pgAdmin, diferentes comandos CLI
  - **Mitigación:** Docker hace la configuración consistente, ambos tienen buena documentación

### Consecuencias Neutrales

- 📊 **Comparación de Rendimiento:** Datos reales para comparar MySQL vs PostgreSQL para esta carga de trabajo
  - MySQL (Node.js): Latencia P99 47.9ms, 200 req/s sostenido
  - PostgreSQL (.NET): Latencia P99 1ms, 200 req/s sostenido
  - Nota: .NET Dapper es más rápido que Node.js TypeORM (no es una diferencia de DB)
- 📊 **Almacenamiento:** Ambos eficientes, diferencia insignificante para esta carga de trabajo

---

## Alternativas Consideradas

### Alternativa 1: MySQL para Ambos Pilotos

**Enfoque:**
- Usar MySQL 8.0 para pilotos Node.js y .NET
- Sistema de base de datos único para mantener

**Pros:**
- Operaciones simplificadas (una DB para administrar)
- Equipo Node.js ya familiarizado
- TypeORM y Dapper ambos soportan MySQL

**Contras:**
- Sin evaluación de PostgreSQL (oportunidad de aprendizaje perdida)
- Equipo .NET no aprende nueva base de datos
- Sin datos de comparación de rendimiento

**Por qué se rechazó:** Parte del objetivo del piloto es evaluar diferentes stacks tecnológicos. Usar la misma DB para ambos derrota el propósito.

---

### Alternativa 2: PostgreSQL para Ambos Pilotos

**Enfoque:**
- Usar PostgreSQL 14 para pilotos Node.js y .NET
- Sistema de base de datos único para mantener

**Pros:**
- Operaciones simplificadas (una DB para administrar)
- Soporte JSON superior (JSONB, índices GIN)
- Mejor modelo de concurrencia (MVCC)

**Contras:**
- Equipo Node.js menos familiarizado (curva de aprendizaje)
- Sin evaluación de MySQL (datos de comparación perdidos)

**Por qué se rechazó:** La productividad del equipo Node.js sufriría durante el piloto. La familiaridad con MySQL mantiene el piloto Node.js en camino.

---

### Alternativa 3: SQL Server para Piloto .NET

**Enfoque:**
- MySQL para Node.js, SQL Server para .NET
- Aprovechar la experiencia existente del equipo .NET en SQL Server

**Pros:**
- Equipo .NET ya experto con SQL Server
- Herramientas de nivel empresarial (SSMS)
- Integración nativa .NET (System.Data.SqlClient)

**Contras:**
- Costos de licencias ($1,000+ por núcleo para Standard)
- Sin `FOR UPDATE SKIP LOCKED` (modelo de bloqueo diferente: hints READPAST)
- Limitaciones de Docker (solo express edition, características limitadas)
- No evaluar alternativa de código abierto

**Por qué se rechazó:** Característica de concurrencia principal (`FOR UPDATE SKIP LOCKED`) no disponible. Costos de licencias inaceptables para piloto.

---

### Alternativa 4: CockroachDB / SQL Distribuido

**Enfoque:**
- Usar base de datos SQL distribuida (CockroachDB, YugabyteDB)
- Escalabilidad horizontal, compatible con PostgreSQL

**Pros:**
- Alta disponibilidad integrada
- Escalado horizontal (agregar nodos)
- Compatible con PostgreSQL (Npgsql funciona)

**Contras:**
- Excesivo para piloto (región única, tráfico bajo)
- Complejidad añadida (consenso distribuido, gestión de cluster)
- Mayor latencia (transacciones distribuidas)
- Equipo no familiarizado con SQL distribuido

**Por qué se rechazó:** La asignación de vacaciones es una carga de trabajo de región única y baja escala. SQL distribuido añade complejidad sin beneficio.

---

### Alternativa 5: MongoDB (Experiencia del Piloto-0)

**Enfoque:**
- Usar MongoDB como se demostró en Piloto-0
- Almacenamiento basado en documentos con colecciones para empleados, departamentos, espacios

**Pros:**
- Flexibilidad de esquema (documentos dinámicos)
- Escalado horizontal con sharding
- Amigable para desarrolladores (documentos tipo JSON)
- No se necesitan migraciones (sin esquema)
- Bueno para prototipado rápido

**Contras:**
- **Piloto-0 demostró problemas críticos:**
  - Sin equivalente de `FOR UPDATE SKIP LOCKED` a nivel de fila
  - Transacciones multi-documento (4.0+) tienen limitaciones:
    - Requieren replica sets (complejidad añadida)
    - Degradación del rendimiento bajo contención
    - Mayor latencia que transacciones RDBMS
    - Límites prácticos en tamaño y duración de transacción
  - **Condiciones de carrera observadas en producción:**
    - Patrón verificar-luego-escribir propenso a carreras (ver ADR-003)
    - Aislamiento de snapshot insuficiente para alta contención
    - Sin semánticas SKIP LOCKED = posible inanición de hilos
  - **Sobreventa ocurrió** durante solicitudes concurrentes
  - **Asignaciones parciales de semana** sin atomicidad
  - Difícil implementar patrón de bloqueo pesimista

**Por qué se rechazó:**
La implementación del Piloto-0 con MongoDB expuso problemas fundamentales para esta carga de trabajo:
1. Falta de bloqueo atómico a nivel de fila causó condiciones de carrera
2. Transacciones multi-documento insuficientes para asignación de espacios de alta concurrencia
3. Anti-patrón verificar-luego-escribir llevó a sobreventa y asignaciones parciales
4. Modelo de datos relacional (espacios, empleados, departamentos) encaja mejor con RDBMS

**Referencia:** Ver [Análisis de Problemas del Piloto-0](../architecture/PILOT0_PROBLEMS.md) para modos de fallo detallados.

---

### Alternativa 6: SQLite

**Enfoque:**
- Usar SQLite para simplicidad de base de datos embebida
- Base de datos de archivo único, sin proceso servidor

**Pros:**
- Configuración cero (sin configuración de servidor)
- Base de datos de archivo único (fácil backup/restauración)
- Soporte SQL completo con transacciones
- Bueno para desarrollo/pruebas

**Contras:**
- **Sin `FOR UPDATE SKIP LOCKED`** (requisito crítico faltante)
- Concurrencia limitada (bloqueo a nivel de base de datos)
- No adecuado para cargas de trabajo de alta escritura (>100 escritores concurrentes)
- Sin acceso de red (requiere proxying a nivel de aplicación)
- Sin replicación o alta disponibilidad
- Rendimiento se degrada con múltiples escritores concurrentes

**Por qué se rechazó:**
- Falta característica crítica `FOR UPDATE SKIP LOCKED`
- Diseñado para uso embebido, no cargas de trabajo de servidor multi-usuario concurrente
- Requeriría bloqueo a nivel de aplicación (complejo, propenso a errores)

---

### Alternativa 7: Bases de Datos Específicas de Nube (Aurora Serverless, Cosmos DB, Cloud Spanner)

**Enfoque:**
- Usar servicios de base de datos administrados específicos de proveedor de nube
- Aprovechar características optimizadas por proveedor

**Opciones Evaluadas:**

#### Amazon Aurora Serverless (Compatible con MySQL)
**Pros:**
- Cómputo de escalado automático (escala a cero)
- Compatible con MySQL 8.0 (tiene `FOR UPDATE SKIP LOCKED`)
- Servicio administrado (backups, parcheo automático)

**Contras:**
- Vendor lock-in (específico de AWS)
- Latencia de arranque en frío (hasta 30s cuando escala desde cero)
- Más caro que RDS MySQL estándar
- Excesivo para piloto (serverless no necesario)

#### Azure Cosmos DB
**Pros:**
- Distribución global integrada
- Multi-modelo (documento, grafo, clave-valor)
- Latencia baja garantizada (<10ms)

**Contras:**
- **Sin soporte `FOR UPDATE SKIP LOCKED`**
- Limitaciones NoSQL (igual que MongoDB)
- Costoso ($24/mes mínimo + uso)
- Vendor lock-in (específico de Azure)
- Solo concurrencia optimista (sin bloqueo pesimista)

#### Google Cloud Spanner
**Pros:**
- Consistencia global + escalado horizontal
- Interfaz SQL con transacciones ACID
- Sharding y replicación automáticos

**Contras:**
- **Sin `FOR UPDATE SKIP LOCKED`** (usa `SELECT FOR UPDATE` sin SKIP LOCKED)
- Extremadamente costoso ($90/nodo/mes mínimo)
- Excesivo para carga de trabajo de región única
- Vendor lock-in (específico de GCP)
- Mayor latencia que bases de datos regionales

**Por qué se rechazó para todos:**
1. **Vendor lock-in:** Objetivo del piloto es evaluar soluciones portables de código abierto
2. **Costo:** 3-10x más caro que alternativas de código abierto
3. **Excesivo:** Serverless/distribución global no necesaria para esta carga de trabajo
4. **Brechas de características:** Algunos carecen de `FOR UPDATE SKIP LOCKED` o bloqueo pesimista
5. **Portabilidad:** No se puede migrar fácilmente entre proveedores de nube

**Decisión:** Usar MySQL/PostgreSQL estándar en imágenes Docker agnósticas de nube. Se puede desplegar a servicio administrado de cualquier proveedor de nube (RDS, Cloud SQL, Azure Database) más tarde si es necesario, sin vendor lock-in.

---

### Alternativa 8: Otras Bases de Datos NoSQL (DynamoDB, Cassandra, Redis)

**Enfoque:**
- Usar almacenes clave-valor o columna ancha para rendimiento

**Por qué se rechazó (todas):**
- **DynamoDB:** Sin `FOR UPDATE SKIP LOCKED`, solo bloqueo optimista, vendor lock-in (AWS)
- **Cassandra:** Eventualmente consistente (no adecuado para requisito de consistencia fuerte), sin transacciones ACID, sobrecarga operativa compleja
- **Redis:** Solo en memoria (riesgo de pérdida de datos), sin consultas complejas, sin `FOR UPDATE SKIP LOCKED`, usado para caché no almacenamiento primario

**Problema fundamental:** Todas las bases de datos NoSQL carecen de:
1. Bloqueo pesimista a nivel de fila (`FOR UPDATE SKIP LOCKED`)
2. Transacciones ACID con consistencia fuerte
3. Modelo relacional (espacios pertenecen a empleados, departamentos)

La asignación de vacaciones es fundamentalmente una **carga de trabajo relacional, fuertemente consistente y de alta contención** que requiere características RDBMS.

---

## Notas de Implementación

### Pooling de Conexiones

**MySQL (Node.js):**
```typescript
// TypeORM automáticamente hace pool de conexiones
{
  "extra": {
    "connectionLimit": 50,      // Conexiones máximas
    "queueLimit": 0,             // Sin límite de cola (infinito)
    "waitForConnections": true,  // Esperar si pool agotado
    "connectTimeout": 10000      // Timeout de 10s
  }
}
```

**PostgreSQL (.NET):**
```csharp
// Cadena de conexión Npgsql
"Maximum Pool Size=50;Minimum Pool Size=5;Connection Idle Lifetime=300;Connection Pruning Interval=10"
```

### Consultas JSON

**MySQL:**
```sql
-- Extraer campo JSON
SELECT id, details->>'$.slotId' as slot_id
FROM audit_events
WHERE details->>'$.day' = '2025-12-25';

-- Índice en campo JSON (índice funcional)
CREATE INDEX idx_audit_day ON audit_events((details->>'$.day'));
```

**PostgreSQL:**
```sql
-- Extraer campo JSONB (operador nativo)
SELECT id, details->>'slotId' as slot_id
FROM audit_events
WHERE details->>'day' = '2025-12-25';

-- Índice GIN en columna JSONB completa (eficiente)
CREATE INDEX idx_audit_details ON audit_events USING GIN(details);
```

### Docker Compose (Stack Completo)

```yaml
version: '3.8'

services:
  # Piloto Node.js
  api-nodejs:
    build: ./pilot1-nodejs
    ports:
      - "3000:3000"
    depends_on:
      - db-nodejs
    environment:
      DB_HOST: db-nodejs
      DB_PORT: 3306

  db-nodejs:
    image: mysql:8.0
    environment:
      MYSQL_ROOT_PASSWORD: root
      MYSQL_DATABASE: vacations_nodejs
    volumes:
      - mysql-data:/var/lib/mysql

  # Piloto .NET
  api-dotnet:
    build: ./pilot2-dotnet
    ports:
      - "5000:80"
    depends_on:
      - db-dotnet
    environment:
      ConnectionStrings__DefaultConnection: "Host=db-dotnet;Database=vacations_dotnet;..."

  db-dotnet:
    image: postgres:14
    environment:
      POSTGRES_DB: vacations_dotnet
      POSTGRES_USER: vacations
    volumes:
      - postgres-data:/var/lib/postgresql/data

volumes:
  mysql-data:
  postgres-data:
```

### Errores Comunes Evitados

1. ❌ No usar MySQL 5.7 o anterior
   - `FOR UPDATE SKIP LOCKED` no disponible hasta 8.0.1
   - **Corrección:** Usar MySQL 8.0+

2. ❌ No usar PostgreSQL 9.4 o anterior
   - `FOR UPDATE SKIP LOCKED` no disponible hasta 9.5
   - **Corrección:** Usar PostgreSQL 9.5+

3. ❌ No olvidar configurar tamaño de pool de conexiones
   - Tamaño de pool predeterminado (10) demasiado pequeño para 200+ solicitudes concurrentes
   - **Corrección:** Configurar a 50+ conexiones

4. ❌ No usar columnas JSON para campos indexados de alta cardinalidad
   - Consultas de ruta JSON más lentas que columnas nativas
   - **Corrección:** Usar JSON para datos flexibles (detalles de auditoría), columnas nativas para campos indexados (employee_id, day)

---

## Resultados de Validación

### Prueba: Manejo de Solicitudes Concurrentes

**Configuración:**
```bash
# 100 solicitudes concurrentes a cada piloto
# Node.js + MySQL
artillery quick --count 100 --num 200 http://localhost:3000/requests/day

# .NET + PostgreSQL
artillery quick --count 100 --num 200 http://localhost:5000/requests/day
```

**Resultados:**

| Métrica | Node.js + MySQL | .NET + PostgreSQL |
|--------|-----------------|-------------------|
| Latencia P99 | 47.9 ms | 1 ms |
| Latencia Media | 19.9 ms | 0.4 ms |
| Rendimiento | 200 req/s | 200 req/s |
| Tasa de Éxito | 100% | 100% |
| Uso de Pool de Conexiones DB | ~40/50 | ~35/50 |

**Análisis:**
- Ambas bases de datos manejan carga concurrente exitosamente
- PostgreSQL + Dapper más rápido que MySQL + TypeORM (sobrecarga ORM, no DB)
- Ambas bases de datos tienen margen (uso de pool < 80%)

### Prueba: Contención de Bloqueo (100 Solicitudes para 1 Espacio)

**MySQL:**
```bash
seq 1 100 | xargs -P 100 -I {} curl http://localhost:3000/requests/day \
  -H "Idempotency-Key: mysql-{}" -d '{"day":"2025-12-25",...}'
```

**Resultados:**
- ✅ 1 éxito, 99 conflictos
- ✅ Sin deadlocks, sin timeouts
- ✅ Tiempo de respuesta medio: 23ms

**PostgreSQL:**
```bash
seq 1 100 | xargs -P 100 -I {} curl http://localhost:5000/requests/day \
  -H "Idempotency-Key: pg-{}" -d '{"day":"2025-12-25",...}'
```

**Resultados:**
- ✅ 1 éxito, 99 conflictos
- ✅ Sin deadlocks, sin timeouts
- ✅ Tiempo de respuesta medio: 1.2ms

**Conclusión:** Ambas bases de datos manejan `FOR UPDATE SKIP LOCKED` correctamente. PostgreSQL ligeramente más rápido debido a MVCC.

---

## Decisiones Relacionadas

- [ADR-001](001-use-pessimistic-locking.md) - Requiere soporte de `FOR UPDATE SKIP LOCKED`
- [ADR-004](004-complete-audit-trail.md) - Requiere soporte de columnas JSON
- [ADR-006](006-orm-vs-micro-orm.md) - La elección de ORM depende de la base de datos
- [ADR-010](010-docker-deployment.md) - Imágenes Docker para MySQL y PostgreSQL

---

## Referencias

- [MySQL 8.0: Lecturas con Bloqueo](https://dev.mysql.com/doc/refman/8.0/en/innodb-locking-reads.html)
- [PostgreSQL: Bloqueo de Filas](https://www.postgresql.org/docs/current/explicit-locking.html)
- [MySQL vs PostgreSQL: Comparación de Rendimiento](https://www.2ndquadrant.com/en/blog/mysql-vs-postgresql/)
- [TypeORM: Soporte MySQL](https://typeorm.io/#/connection-options/mysql--mariadb-connection-options)
- [Npgsql: Driver PostgreSQL .NET](https://www.npgsql.org/)
