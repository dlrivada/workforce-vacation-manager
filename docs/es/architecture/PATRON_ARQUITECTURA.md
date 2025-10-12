# Patrón de Arquitectura: Monolito de 3 Capas

**Fecha:** 6 de octubre de 2025
**Estado:** ✅ Completo

---

## Resumen

Los tres pilotos implementan una **arquitectura monolítica de 3 capas (3-tier)**, también conocida como **arquitectura por capas** o **arquitectura N-tier**. Este es un patrón clásico y bien establecido que separa las responsabilidades en tres capas distintas.

---

## Qué ES Esta Arquitectura

### ✅ Arquitectura Monolítica de 3 Capas

**Definición:** Una arquitectura por capas donde cada capa tiene una responsabilidad específica y se comunica solo con las capas adyacentes.

**Características:**

- Separación de responsabilidades en tres capas distintas
- Dependencias fluyen hacia abajo (Presentación → Negocio → Datos)
- Cada capa solo conoce la capa inmediatamente inferior
- Transacciones gestionadas en la capa de negocio

**Capas:**

1. **Capa de Presentación** - API/HTTP, rutas, controladores, validación
2. **Capa de Lógica de Negocio** - Servicios, reglas de negocio, transacciones
3. **Capa de Acceso a Datos** - Repositorios, entidades, ORM/micro-ORM

```mermaid
flowchart TD
    Client[Cliente HTTP]

    subgraph Presentation["CAPA DE PRESENTACIÓN"]
        Routes[Rutas]
        Controllers[Controladores]
        Validation[Validación]
    end

    subgraph Business["CAPA DE LÓGICA DE NEGOCIO"]
        Services[Servicios]
        Logic[Lógica de Negocio]
        Transactions[Gestión de Transacciones]
    end

    subgraph Data["CAPA DE ACCESO A DATOS"]
        Repositories[Repositorios/Acceso a Datos]
        Entities[Entidades/Modelos]
        ORM[ORM - TypeORM/Dapper]
    end

    Database[(Base de Datos<br/>MySQL/PostgreSQL/MongoDB)]

    Client --> Routes
    Routes --> Controllers
    Controllers --> Validation
    Validation --> Services
    Services --> Logic
    Logic --> Transactions
    Transactions --> Repositories
    Repositories --> Entities
    Entities --> ORM
    ORM --> Database

    style Presentation fill:#e1f5ff
    style Business fill:#fff4e1
    style Data fill:#e8f5e9
```

---

## Qué NO ES Esta Arquitectura

### ❌ NO es Microservicios

- **Microservicios:** Múltiples servicios independientes, cada uno con su propia base de datos
- **Este proyecto:** Aplicación monolítica única con una base de datos por piloto

### ❌ NO es Arquitectura Limpia / Hexagonal (Puertos y Adaptadores)

- **Clean/Hexagonal:** Dominio en el centro, dependencias apuntan hacia dentro, adaptadores de infraestructura en los bordes
- **Este proyecto:** Enfoque tradicional por capas, dependencias fluyen hacia abajo (arriba → abajo)

### ❌ NO es Domain-Driven Design (DDD)

- **DDD:** Lenguaje ubicuo, agregados, contextos acotados, modelos de dominio ricos
- **Este proyecto:** Modelos de dominio anémicos (las entidades son mayormente contenedores de datos), lógica en servicios

### ❌ NO es Arquitectura de Rebanadas Verticales

- **Rebanadas Verticales:** Funcionalidades organizadas por caso de uso, cortando todas las capas
- **Este proyecto:** Capas horizontales compartidas por todas las funcionalidades

### ❌ NO es CQRS (Segregación de Responsabilidades de Comando y Consulta)

- **CQRS:** Modelos/rutas separadas para lecturas y escrituras
- **Este proyecto:** Mismos modelos y servicios para lecturas y escrituras

---

## Comparación de Arquitectura por Piloto

### Piloto-0 (Legacy - Node.js + MongoDB)

**Estructura:**

```
piloto-0/
├── app.js                    # Capa de Presentación (rutas + controladores mezclados)
├── observability-metrics.js  # Transversal: Métricas
└── views/                    # Presentación: Plantillas Pug
```

**Características:**

- **Estructura plana** - Todo el código en un archivo (`app.js`)
- **Sin separación clara** - Rutas, controladores y lógica de negocio mezclados
- **Acceso directo a MongoDB** - Sin abstracción de acceso a datos
- **Arquitectura anémica** - Estructura mínima, intencional para demostración

**Desglose por Capas:**

1. **Presentación:** Rutas Express directamente en `app.js`
2. **Lógica de Negocio:** En línea en los manejadores de rutas (sin capa de servicio)
3. **Acceso a Datos:** Acceso directo a colecciones MongoDB (`db.collection('slots')`)

**Anti-patrones demostrados:**

- ❌ Mezcla de responsabilidades en un archivo
- ❌ Sin inyección de dependencias
- ❌ Configuración hardcodeada
- ❌ Sin gestión de transacciones

---

### Piloto-NodeJs (Node.js + TypeScript + MySQL)

**Estructura:**

```
piloto-NodeJs/api/src/
├── routes/                   # Capa de Presentación: Definiciones de rutas
│   └── allocation.routes.ts
├── controllers/              # Capa de Presentación: Manejo de peticiones
│   └── allocation.controller.ts
├── middleware/               # Transversal: Logging, métricas, correlación
│   ├── logging.middleware.ts
│   ├── metrics.middleware.ts
│   └── correlation.middleware.ts
├── validation/               # Capa de Presentación: Validación de entrada
│   └── request.schemas.ts
├── services/                 # Capa de Lógica de Negocio
│   ├── allocation.service.ts
│   ├── allocate-day.ts
│   └── audit.service.ts
├── entities/                 # Capa de Acceso a Datos: Modelos ORM
│   ├── day-slot.entity.ts
│   ├── idempotency-key.entity.ts
│   └── audit-event.entity.ts
├── data-source.ts            # Capa de Acceso a Datos: Conexión BD
├── config/                   # Configuración
│   └── app.config.ts
└── utils/                    # Utilidades (bootstrap de datos)
    └── bootstrap.util.ts
```

**Desglose por Capas:**

1. **Capa de Presentación (API/HTTP):**
   - `routes/` - Definiciones de rutas y mapeo de paths
   - `controllers/` - Manejo de petición/respuesta HTTP
   - `validation/` - Esquemas Zod para validación de entrada
   - `middleware/` - Pipeline de procesamiento de peticiones

2. **Capa de Lógica de Negocio:**
   - `services/` - Reglas de negocio
     - `allocation.service.ts` - Lógica principal de asignación
     - `allocate-day.ts` - Lógica específica de días
     - `audit.service.ts` - Gestión de trazabilidad
   - **Transacciones** - Gestionadas vía TypeORM QueryRunner
   - **Idempotencia** - Implementada en capa de servicio
   - **Control de concurrencia** - `SELECT FOR UPDATE SKIP LOCKED`

3. **Capa de Acceso a Datos:**
   - `entities/` - Entidades TypeORM (mapeo a tablas de BD)
   - `data-source.ts` - Configuración de conexión a BD
   - **ORM:** TypeORM para MySQL
   - **Repositorios:** Patrón repository integrado en TypeORM

**Responsabilidades Transversales:**

- Logging (Pino)
- Métricas (Prometheus)
- IDs de correlación
- Trazabilidad OpenTelemetry

---

### Piloto-Net (.NET 9 + C# + PostgreSQL)

**Estructura:**

```
piloto-Net/src/Api/
├── Endpoints/                # Capa de Presentación: Minimal APIs
│   ├── VacationEndpoints.cs
│   ├── HealthEndpoints.cs
│   └── AdminEndpoints.cs
├── Models/                   # Capa de Presentación: DTOs y Validación
│   ├── DayAllocationRequest.cs
│   ├── WeekAllocationRequest.cs
│   └── ValidationAttributes.cs
├── Services/                 # Capa de Lógica de Negocio
│   ├── AllocationService.cs
│   ├── AuditService.cs
│   └── IdempotencyService.cs
├── Data/                     # Capa de Acceso a Datos
│   ├── Entities/
│   │   ├── DaySlot.cs
│   │   ├── IdempotencyKey.cs
│   │   └── AuditEvent.cs
│   ├── DatabaseInitializer.cs
│   └── Sql/                  # (opcional) SQL/Query helpers para Dapper
├── Configuration/            # Inyección de Dependencias y Config
│   ├── ServiceConfiguration.cs
│   ├── TelemetryConfiguration.cs
│   └── PerformanceConfiguration.cs
└── Program.cs                # Punto de entrada de la aplicación
```

**Desglose por Capas:**

1. **Capa de Presentación (API/HTTP):**
   - `Endpoints/` - Endpoints de Minimal API de .NET
   - `Models/` - DTOs de petición/respuesta
     - Data annotations para validación
     - Atributos de validación personalizados
   - `Program.cs` - Configuración del pipeline de middleware

2. **Capa de Lógica de Negocio:**
   - `Services/` - Lógica de negocio
     - `AllocationService.cs` - Orquestación principal de asignación
     - `AuditService.cs` - Trazabilidad con hashing criptográfico
     - `IdempotencyService.cs` - Gestión de claves de idempotencia
   - **Transacciones** - Gestionadas con scopes explícitos (Dapper + Npgsql)
   - **Bloqueo pesimista** - Locks a nivel de base de datos
   - **Multi-threading** - Optimización de ThreadPool

3. **Capa de Acceso a Datos:**
   - `Data/Entities/` - Modelos de entidad (POCOs)
   - `Data/DatabaseInitializer.cs` - Creación de esquema e índices
   - `Data/Sql/` (opcional) - Consultas parametrizadas y mapeos
   - **ORM:** Dapper (micro-ORM) para PostgreSQL
   - **Patrón repository:** No usado; SQL directo vía Dapper

**Responsabilidades Transversales:**

- OpenTelemetry (trazabilidad, métricas)
- Prometheus.NET (exportación de métricas)
- Logging de ASP.NET Core
- Compresión de respuestas
- Soporte HTTP/3 (QUIC)

---

## ¿Por Qué Arquitectura de 3 Capas?

### ✅ Ventajas para Este Proyecto

1. **Simplicidad:**
   - Fácil de entender
   - Curva de aprendizaje baja
   - Estructura de carpetas directa

2. **Productividad:**
   - Desarrollo rápido
   - Separación clara de responsabilidades
   - Fácil de navegar el código

3. **Rendimiento:**
   - Proceso único, sin overhead de red
   - Acceso directo a base de datos
   - Sin complejidad de sistema distribuido

4. **Despliegue:**
   - Unidad de despliegue única
   - Fácil de contenerizar
   - Escalado simple (horizontal o vertical)

5. **Mantenibilidad:**
   - Límites claros entre capas
   - Fácil de localizar código
   - Estructura predecible

6. **Ajuste perfecto para el problema:**
   - API de propósito único (asignación de vacaciones)
   - Sin lógica de dominio compleja que requiera DDD
   - No necesita complejidad de microservicios
   - El rendimiento es crítico (monolito es más rápido)

---

## Patrones Arquitectónicos Usados DENTRO de la Estructura de 3 Capas

Aunque la estructura general es de 3 capas, ambos pilotos modernos emplean patrones adicionales:

### 1. **Inyección de Dependencias (DI)**

**Piloto-NodeJs:**

- Sin contenedor DI explícito
- Dependencias pasadas a constructores/funciones
- Singletons para servicios

**Piloto-Net:**

- Contenedor DI integrado de .NET
- Registro de servicios en `Configuration/ServiceConfiguration.cs`
- Ciclos de vida Scoped/Singleton/Transient

### 2. **Patrón Repository (Implícito)**

**Piloto-NodeJs:**

- Repositorios TypeORM
- `AppDataSource.getRepository(Entity)`

**Piloto-Net:**

- Sin DbContext; acceso a datos con Dapper
- Consultas parametrizadas y mapeo a POCOs (`connection.QueryAsync<T>(...)`)

### 3. **Patrón Service Layer**

Ambos pilotos:

- Los servicios encapsulan lógica de negocio
- Controllers/Endpoints son delgados (solo manejo HTTP)
- Los servicios pueden llamar a otros servicios

### 4. **Pipeline de Middleware**

Ambos pilotos:

- Pipeline de procesamiento de peticiones
- Logging, métricas, IDs de correlación
- Manejo de errores

### 5. **Patrón DTO (Objetos de Transferencia de Datos)**

Ambos pilotos:

- Modelos de petición/respuesta separados de entidades
- Validación en DTOs, no en entidades
- Previene ataques de over-posting

### 6. **Patrón Transaction Script**

Ambos pilotos:

- Los servicios orquestan transacciones
- Cada método de servicio = un caso de uso
- Lógica imperativa, paso a paso

---

## ¿Por Qué NO Otras Arquitecturas?

### Arquitectura Limpia / Hexagonal

**No es necesario porque:**

- ✅ Sin lógica de dominio compleja
- ✅ Infraestructura única (tipo de BD por piloto)
- ✅ No necesidad de intercambiar implementaciones
- ✅ Excesivo para este caso de uso

**Añadiría:**

- ❌ Más carpetas/archivos (infrastructure, application, domain, presentation)
- ❌ Más abstracciones (ports, adapters, use cases)
- ❌ Desarrollo más lento
- ❌ Más difícil de navegar para lógica simple

### Domain-Driven Design (DDD)

**No es necesario porque:**

- ✅ Dominio simple (solo asignación de slots)
- ✅ Sin reglas de negocio complejas
- ✅ Sin contextos acotados
- ✅ No se necesita lenguaje ubicuo

**Añadiría:**

- ❌ Agregados, value objects, eventos de dominio
- ❌ Modelos de dominio ricos (anémico está bien aquí)
- ❌ Abstracciones de repository
- ❌ Complejidad sin beneficio

### Microservicios

**No es necesario porque:**

- ✅ Contexto acotado único (asignación de vacaciones)
- ✅ Sin necesidades de escalado independiente
- ✅ Sin requisitos de autonomía de equipos
- ✅ Rendimiento crítico (monolito es más rápido)

**Añadiría:**

- ❌ Latencia de red
- ❌ Complejidad de transacciones distribuidas
- ❌ Overhead de service discovery
- ❌ Múltiples bases de datos que gestionar

### CQRS

**No es necesario porque:**

- ✅ Patrones simples de lectura/escritura
- ✅ El mismo modelo funciona para ambos
- ✅ Sin desajuste de escalabilidad lectura/escritura

**Añadiría:**

- ❌ Modelos separados de lectura/escritura
- ❌ Complejidad de event sourcing
- ❌ Problemas de consistencia eventual

---

## Comparación: 3 Capas vs. Alternativas

| Aspecto | 3 Capas (Este Proyecto) | Clean/Hexagonal | DDD | Microservicios |
|---------|-------------------------|------------------|-----|----------------|
| **Complejidad** | ⭐ Baja | ⭐⭐⭐ Media | ⭐⭐⭐⭐ Alta | ⭐⭐⭐⭐⭐ Muy Alta |
| **Curva de Aprendizaje** | ⭐ Fácil | ⭐⭐⭐ Moderada | ⭐⭐⭐⭐ Pronunciada | ⭐⭐⭐⭐⭐ Muy Pronunciada |
| **Velocidad de Desarrollo** | ⭐⭐⭐⭐⭐ Rápida | ⭐⭐⭐ Moderada | ⭐⭐ Lenta | ⭐ Muy Lenta |
| **Rendimiento** | ⭐⭐⭐⭐⭐ Excelente | ⭐⭐⭐⭐ Bueno | ⭐⭐⭐⭐ Bueno | ⭐⭐ Aceptable (overhead de red) |
| **Escalabilidad** | ⭐⭐⭐ Buena (vertical/horizontal) | ⭐⭐⭐ Buena | ⭐⭐⭐ Buena | ⭐⭐⭐⭐⭐ Excelente (independiente) |
| **Mantenibilidad** | ⭐⭐⭐⭐ Buena | ⭐⭐⭐⭐⭐ Excelente | ⭐⭐⭐⭐⭐ Excelente | ⭐⭐⭐ Moderada (distribuido) |
| **Testabilidad** | ⭐⭐⭐ Buena | ⭐⭐⭐⭐⭐ Excelente | ⭐⭐⭐⭐⭐ Excelente | ⭐⭐⭐⭐ Buena |
| **Mejor Para** | Apps simples-moderadas | Apps complejas, múltiple infra | Dominios complejos | Sistemas grandes, equipos |

---

## Anti-Patrones Evitados

Incluso con 3 capas, evitamos anti-patrones comunes:

### ✅ NO es Anti-Patrón Smart UI

- **Anti-patrón:** Toda la lógica en controllers/endpoints
- **Este proyecto:** Controllers delgados, lógica en servicios

### ✅ NO es Modelo de Dominio Anémico (mayormente)

- **Anti-patrón:** Entidades con cero comportamiento
- **Este proyecto:** Las entidades tienen algo de comportamiento (aunque limitado)
- **Nota:** Anémico es aceptable para apps CRUD-heavy

### ✅ NO es Código Espagueti

- **Anti-patrón:** Sin estructura, dependencias por todas partes
- **Este proyecto:** Capas claras, dependencias controladas

### ✅ NO es Servicio Dios

- **Anti-patrón:** Un servicio hace todo
- **Este proyecto:** Múltiples servicios enfocados (allocation, audit, idempotency)

### ✅ NO es Acceso Directo a BD desde Controllers

- **Anti-patrón:** Controllers consultan BD directamente
- **Este proyecto:** Controllers → Services → Repositories/Acceso a Datos

---

## Cuándo Evolucionar Esta Arquitectura

Considerar cambiar a una arquitectura diferente si:

### → Arquitectura Limpia / Hexagonal

- Necesidad de soportar múltiples bases de datos fácilmente
- Necesidad de intercambiar infraestructura frecuentemente
- La lógica de negocio se vuelve muy compleja
- Deseo de retrasar decisiones de infraestructura

### → Domain-Driven Design

- El dominio se vuelve significativamente más complejo
- Emergen múltiples contextos acotados
- Necesidad de lenguaje ubicuo entre equipos
- Aparecen reglas de negocio ricas

### → Microservicios

- Diferentes partes necesitan escalado independiente
- Múltiples equipos trabajando en diferentes funcionalidades
- Necesidad de despliegues independientes
- Diferentes requisitos de almacenamiento de datos por funcionalidad

### → CQRS

- Las cargas de lectura y escritura se vuelven muy diferentes
- Necesidad de modelos diferentes para lecturas vs. escrituras
- Event sourcing se vuelve beneficioso
- La trazabilidad requiere historial completo de eventos

---

## Recomendaciones

### Para APIs Pequeñas-a-Medianas (como este proyecto)

✅ **Mantener arquitectura de 3 capas**

- Simple, rápida, productiva
- Separación adecuada de responsabilidades
- Fácil de entender y mantener
- El rendimiento es excelente

### Si la complejidad crece

**Paso 1:** Añadir más patrones dentro de 3 capas

- Usar patrón repository explícitamente
- Añadir más límites de servicio
- Introducir eventos de dominio (in-process)
- Añadir patrón specification para consultas

**Paso 2:** Considerar Arquitectura Limpia

- Solo si es necesario intercambiar infraestructura
- Mantener estructura de carpetas de 3 capas, añadir inversión de dependencias
- Migración gradual posible

**Paso 3:** DDD (si realmente es necesario)

- Solo si la complejidad del dominio lo justifica
- No forzar DDD en operaciones CRUD

**❌ No saltar a microservicios prematuramente**

- La mayoría de monolitos nunca necesitan convertirse en microservicios
- Los microservicios son para escalado organizacional, no técnico

---

## En Resumen

**Estilo de Arquitectura:** Arquitectura Monolítica de 3 Capas (3-Tier)

**Por qué esta elección:**

- ✅ Apropiada para el tamaño del problema
- ✅ Desarrollo rápido y alto rendimiento
- ✅ Separación clara de responsabilidades
- ✅ Fácil de entender y mantener
- ✅ Adecuada para uso en producción

**Lo que no es:**

- ❌ NO es microservicios
- ❌ NO es arquitectura clean/hexagonal
- ❌ NO es DDD
- ❌ NO es arquitectura de rebanadas verticales
- ❌ NO es CQRS

**Trade-offs aceptados:**

- ⚖️ Menos flexibilidad de infraestructura (aceptable - una BD por piloto)
- ⚖️ No tan testable como Arquitectura Limpia (aún suficientemente bueno)
- ⚖️ Acoplamiento a tecnología de BD (aceptable - PostgreSQL/MySQL son estables)

**Resultado:** Una arquitectura pragmática, lista para producción, que se ajusta perfectamente al problema.

---

**Última Actualización:** 6 de octubre de 2025
