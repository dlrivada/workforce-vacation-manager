# ADR-004: Adoptar Arquitectura Monolítica de 3 Capas

**Estado:** ✅ Aceptado

**Fecha:** 2024-09-15

**Decisores:** Equipo Técnico

**Historia Técnica:** Análisis del patrón arquitectónico para el sistema de asignación de vacaciones

---

## Contexto

El sistema de asignación de vacaciones requiere un patrón arquitectónico claro que:

- Separe responsabilidades efectivamente
- Permita desarrollo e iteración rápidos
- Proporcione rendimiento adecuado para la carga esperada
- Sea mantenible por un equipo pequeño
- Se ajuste al dominio del problema (asignación de slots con control de concurrencia)

Requisitos del sistema:

- **Contexto acotado único**: Asignación de slots de vacaciones
- **Rendimiento crítico**: Debe manejar peticiones concurrentes eficientemente
- **Complejidad moderada**: La lógica de negocio es directa (reglas de asignación, verificaciones de disponibilidad)
- **Equipo pequeño**: 1-3 desarrolladores manteniendo el código
- **Sin necesidad de microservicios**: No hay requisitos de escalado independiente o autonomía de equipos

Se evaluaron varios patrones arquitectónicos:

- Arquitectura Monolítica de 3 Capas (3-Tier)
- Arquitectura Limpia / Arquitectura Hexagonal
- Domain-Driven Design (DDD)
- Arquitectura de Microservicios
- Arquitectura de Rebanadas Verticales
- CQRS (Segregación de Responsabilidades de Comando y Consulta)

---

## Decisión

Adoptamos una **Arquitectura Monolítica de 3 Capas (3-Tier)** para los tres pilotos, con la siguiente estructura:

```mermaid
graph TB
    Client[Cliente/Petición HTTP]

    subgraph Presentation["CAPA DE PRESENTACIÓN"]
        Routes[Rutas/Endpoints]
        Controllers[Controladores]
        Validation[Validación de Entrada]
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

### Responsabilidades por Capa

**1. Capa de Presentación (API HTTP)**

- Definiciones de rutas y mapeo de paths
- Manejo de peticiones/respuestas HTTP
- Validación de entrada (esquemas Zod, Data Annotations)
- Pipeline de middleware (logging, métricas, IDs de correlación)

**2. Capa de Lógica de Negocio**

- Reglas de negocio y validaciones
- Orquestación de transacciones
- Gestión de idempotencia
- Control de concurrencia
- Lógica de trazabilidad

**3. Capa de Acceso a Datos**

- Gestión de conexión a base de datos
- Definiciones de entidades/modelos (mapeos ORM)
- Ejecución de consultas
- Patrón repository (explícito o implícito vía ORM)

### Implementación por Piloto

**Piloto-0 (Legacy - Demostración de Anti-patrones):**

- Estructura plana con todas las capas colapsadas en `app.js`
- Demuestra intencionalmente qué NO hacer

**Piloto-NodeJs (Node.js + TypeScript + MySQL):**

- `routes/` + `controllers/` + `middleware/` → Presentación
- `services/` → Lógica de Negocio
- `entities/` + `data-source.ts` → Acceso a Datos

**Piloto-Net (.NET 9 + C# + PostgreSQL):**

- `Endpoints/` + `Models/` → Presentación
- `Services/` → Lógica de Negocio
- `Data/` + `Entities/` → Acceso a Datos

---

## Consecuencias

### Consecuencias Positivas

- **✅ Simplicidad**: Fácil de entender y navegar para nuevos desarrolladores
- **✅ Velocidad de Desarrollo**: Implementación rápida de funcionalidades, sin overhead arquitectónico
- **✅ Rendimiento**: Proceso único, sin latencia de red entre capas
- **✅ Mantenibilidad**: Límites claros, ubicaciones de código predecibles
- **✅ Despliegue**: Unidad de despliegue única, contenerización fácil
- **✅ Testabilidad**: Suficientemente buena para la mayoría de escenarios (tests unitarios + integración)
- **✅ Ajuste Perfecto**: La arquitectura coincide con la complejidad del problema

### Consecuencias Negativas

- **❌ Acoplamiento a Infraestructura**: Vinculado a tecnología de base de datos específica por piloto
  - **Mitigación**: Trade-off aceptable; las bases de datos son estables, rara vez cambian

- **❌ Menos Testeable que Arquitectura Limpia**: Sin inversión de dependencias a nivel arquitectónico
  - **Mitigación**: Abstracciones ORM proporcionan testabilidad suficiente; se pueden mockear repositorios

- **❌ No Tan Flexible para Intercambiar Infraestructura**: No se puede cambiar fácilmente de base de datos sin cambios en el código
  - **Mitigación**: No es un requisito; cada piloto demuestra una base de datos específica

### Consecuencias Neutrales

- **⚖️ Modelos de Dominio Anémicos**: Las entidades son mayormente contenedores de datos, lógica en servicios
  - Aceptable para aplicaciones CRUD-heavy

- **⚖️ Capas Horizontales**: Compartidas por todas las funcionalidades (vs. rebanadas verticales por funcionalidad)
  - Apropiado para aplicaciones pequeñas-medianas

---

## Alternativas Consideradas

### Alternativa 1: Arquitectura Limpia / Arquitectura Hexagonal

**Pros:**

- Máxima testabilidad vía inversión de dependencias
- La infraestructura se puede intercambiar fácilmente
- Lógica de dominio completamente aislada de infraestructura

**Cons:**

- Estructura de carpetas más compleja (4-5 capas en lugar de 3)
- Más abstracciones (ports, adapters, use cases, interfaces)
- Desarrollo más lento para operaciones CRUD simples
- Excesivo para lógica de negocio directa

**Por qué se rechazó:** El dominio del problema no requiere este nivel de abstracción. No intercambiamos bases de datos frecuentemente, y la lógica de negocio es de complejidad moderada. La complejidad añadida ralentiza el desarrollo sin beneficios claros.

---

### Alternativa 2: Domain-Driven Design (DDD)

**Pros:**

- Modelos de dominio ricos con comportamiento encapsulado
- Lenguaje ubicuo entre equipo y stakeholders
- Los agregados refuerzan invariantes de negocio
- Bien adaptado para dominios complejos

**Cons:**

- Esfuerzo significativo de modelado inicial
- Requiere experiencia profunda en el dominio
- Excesivo para reglas de asignación simples
- Más código para la misma funcionalidad

**Por qué se rechazó:** El dominio es directo (disponibilidad y asignación de slots). No tenemos múltiples contextos acotados, agregados complejos, o reglas de negocio intrincadas que justifiquen la complejidad de DDD.

---

### Alternativa 3: Arquitectura de Microservicios

**Pros:**

- Escalado independiente de servicios
- Autonomía de equipos por servicio
- Diversidad tecnológica (stack diferente por servicio)
- Despliegues independientes

**Cons:**

- Latencia de red entre servicios
- Complejidad de transacciones distribuidas
- Overhead de service discovery
- Múltiples bases de datos que gestionar
- Complejidad operacional

**Por qué se rechazó:** Tenemos un contexto acotado único (asignación de vacaciones). No hay necesidad de escalado independiente o autonomía de equipos. El rendimiento es crítico, por lo que la falta de overhead de red del monolito es ventajosa.

---

### Alternativa 4: Arquitectura de Rebanadas Verticales

**Pros:**

- Funcionalidades organizadas por caso de uso, cortando todas las capas
- Cada funcionalidad es auto-contenida
- Fácil añadir/eliminar funcionalidades

**Cons:**

- Duplicación de código entre rebanadas
- Más difícil reforzar patrones compartidos
- No bien adaptado para recursos compartidos (como asignación de slots)

**Por qué se rechazó:** Nuestras funcionalidades comparten lógica significativa (bloqueo de slots, verificaciones de disponibilidad, trazabilidad). Las rebanadas verticales llevarían a duplicación. Las capas horizontales proporcionan mejor reuso de código.

---

### Alternativa 5: CQRS (Segregación de Responsabilidades de Comando y Consulta)

**Pros:**

- Modelos de lectura y escritura optimizados
- Mejor escalabilidad cuando las cargas de lectura/escritura difieren
- Ajuste natural para event sourcing

**Cons:**

- Complejidad de consistencia eventual
- Modelos separados que mantener
- Excesivo para CRUD simple

**Por qué se rechazó:** Nuestros patrones de lectura y escritura son similares. El mismo modelo funciona para ambos. No necesitamos event sourcing o almacenes separados de lectura/escritura.

---

## Notas de Implementación

### Patrones Usados Dentro de la Estructura de 3 Capas

Aunque adoptamos 3 capas, empleamos patrones adicionales:

1. **Inyección de Dependencias**
   - Piloto-NodeJs: DI manual vía parámetros de función
   - Piloto-Net: Contenedor DI integrado de .NET

2. **Patrón Repository/Acceso a Datos**
   - Piloto-NodeJs: Repositorios TypeORM
   - Piloto-Net: SQL directo vía Dapper (sin DbContext)

3. **Patrón Service Layer**
   - Controllers/endpoints delgados (solo manejo HTTP)
   - Los servicios encapsulan toda la lógica de negocio

4. **Patrón DTO**
   - Modelos de petición/respuesta separados de entidades
   - Previene ataques de over-posting

5. **Pipeline de Middleware**
   - Responsabilidades transversales (logging, métricas, correlación)
   - Pipeline de procesamiento de peticiones

6. **Patrón Transaction Script**
   - Cada método de servicio = un caso de uso
   - Lógica de transacción imperativa, paso a paso

### Anti-Patrones Evitados

- ✅ NO es Smart UI (lógica en controllers)
- ✅ NO es Servicio Dios (un servicio para todo)
- ✅ NO es Código Espagueti (dependencias no estructuradas)
- ✅ NO es Acceso Directo a BD desde Controllers

### Cuándo Evolucionar

Considerar evolucionar a una arquitectura diferente si:

**→ Arquitectura Limpia / Hexagonal:**

- Necesidad de soportar múltiples bases de datos fácilmente
- El intercambio de infraestructura se vuelve frecuente
- La lógica de negocio se vuelve significativamente más compleja

**→ Domain-Driven Design:**

- La complejidad del dominio aumenta dramáticamente
- Emergen múltiples contextos acotados
- Reglas de negocio ricas requieren encapsulación en modelo de dominio

**→ Microservicios:**

- Diferentes funcionalidades necesitan escalado independiente
- Múltiples equipos trabajan en diferentes partes
- Los despliegues independientes se vuelven críticos

**→ CQRS:**

- Las cargas de lectura y escritura se vuelven muy diferentes
- Event sourcing proporciona beneficios claros
- Modelos separados optimizan el rendimiento significativamente

---

## Decisiones Relacionadas

- [ADR-009](009-database-selection.md) - Selección de Base de Datos (soporta BD única por piloto)
- [ADR-010](010-orm-vs-micro-orm.md) - Estrategia ORM (implementación capa de acceso a datos)
- [ADR-003](003-api-contract-design.md) - Diseño de Contrato API (capa de presentación)
- [ADR-001](001-docker-deployment.md) - Despliegue Docker (unidad de despliegue única)

---

## Referencias

- [Documentación del Patrón de Arquitectura](../architecture/PATRON_ARQUITECTURA.md) - Análisis completo
- [Resumen de Arquitectura](../architecture/OVERVIEW.md) - Arquitectura de alto nivel
- [Problemas de Piloto-0](../architecture/PILOT0_PROBLEMS.md) - Anti-patrones demostrados
- [Martin Fowler - Patterns of Enterprise Application Architecture](https://martinfowler.com/books/eaa.html)
- [Patrón de Arquitectura de 3 Capas](https://en.wikipedia.org/wiki/Multitier_architecture)
