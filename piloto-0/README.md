# Pilot-0 - Baseline Implementation (For Comparison)

**[🇪🇸 Leer en Español](#piloto-0---implementación-base-para-comparación)** | **[🇬🇧 Read in English](#pilot-0---baseline-implementation-for-comparison)**

<!-- Tech Stack -->
![MongoDB](https://img.shields.io/badge/MongoDB-5.0-47A248?logo=mongodb&logoColor=white)
![Node.js](https://img.shields.io/badge/Node.js-20-339933?logo=node.js&logoColor=white)
![Express.js](https://img.shields.io/badge/Express.js-4.x-000000?logo=express&logoColor=white)
![Pug](https://img.shields.io/badge/Pug-Templates-A86454?logo=pug&logoColor=white)
![Bootstrap](https://img.shields.io/badge/Bootstrap-5-7952B3?logo=bootstrap&logoColor=white)

<!-- Testing -->
![Mocha](https://img.shields.io/badge/Mocha-Tests-8D6748?logo=mocha&logoColor=white)
![Chai](https://img.shields.io/badge/Chai-Assertions-A30701?logo=chai&logoColor=white)
![Tests](https://img.shields.io/badge/tests-14_passing_2_pending-yellow)

<!-- DevOps -->
![Docker](https://img.shields.io/badge/Docker-Compose-2496ED?logo=docker&logoColor=white)
![Swagger](https://img.shields.io/badge/Swagger-OpenAPI-85EA2D?logo=swagger&logoColor=black)

<!-- Status -->
![Status](https://img.shields.io/badge/Status-DEPRECATED-red)
![Purpose](https://img.shields.io/badge/Purpose-Educational_Only-orange)

**Status:** DEPRECATED - For educational and comparison purposes only

**WARNING:** This implementation contains critical concurrency bugs that make it unsuitable for production use.

---

## Overview

Pilot-0 is the original vacation allocation system implementation using MongoDB. This pilot was intentionally preserved to demonstrate the critical problems that arise from improper handling of concurrent requests in vacation management systems.

**Purpose:**

- Educational reference showing what NOT to do
- Baseline for comparison with modern implementations
- Documentation of problems that modern pilots solve

**Web Interface:** This pilot includes a simple web UI (`http://localhost:3000/app`) with three tabs (Worker, HR, Admin) to demonstrate the system's functionality and limitations.

---

## Quick Start

```bash
# 1. Start complete system
docker-compose up -d

# 2. Open Web UI
open http://localhost:3000/app

# 3. View Swagger API
open http://localhost:3000/api-docs
```

The web interface provides:

- **Worker Tab**: Request vacation days and view allocation results
- **HR Tab**: View all allocations for specific days
- **Admin Tab**: System statistics and integrity checks

---

## Critical Problems

### 1. Race Conditions

Multiple users can book the same vacation slot simultaneously, causing data corruption and overbooking.

**Impact:**

- Silent data loss
- Employees think they have vacation when they don't
- Business conflicts and disputes

### 2. No Transaction Support

MongoDB's lack of ACID transactions in this implementation means operations are not atomic.

**Impact:**

- Partial updates possible
- Inconsistent state between booking steps
- No rollback capability

### 3. Overbooking Under Load

Under concurrent load, the system allocates more slots than available.

**Impact:**

- Business rules violated (max slots per day exceeded)
- Unfair advantage for some employees
- System reliability compromised

### 4. No Idempotency

Duplicate requests (network retries) create multiple bookings for the same logical request.

**Impact:**

- Duplicate allocations
- Wasted vacation slots
- Cleanup operations required

---

## Why This Approach Failed

```text
❌ Simple SELECT + UPDATE is NOT safe for concurrent access
❌ No database-level locking mechanism
❌ No transaction guarantees
❌ No duplicate request detection
```

**The fundamental issue:** This implementation assumes single-threaded, sequential access. In reality, web applications receive concurrent requests that must be handled correctly.

---

## How Modern Pilots Fix This

The Node.js and .NET pilots address all these problems:

✅ **Pessimistic Locking** - `FOR UPDATE SKIP LOCKED` prevents race conditions
✅ **Transaction Support** - ACID guarantees with MySQL/PostgreSQL
✅ **Idempotency Keys** - Duplicate requests handled safely
✅ **Atomic Operations** - Week allocations succeed or fail completely
✅ **Audit Trail** - Every operation logged for debugging

[📖 See detailed problems analysis](../docs/en/architecture/PILOT0_PROBLEMS.md)

---

## Technology Stack

**This pilot used:**

- **MongoDB** (NoSQL database)
- **Express.js** + **Node.js** for REST API
- **Pug templates** for Web UI (Worker, HR, Admin tabs)
- Basic read/update operations
- No locking mechanism
- No transaction support

**Frontend Features:**

- Worker tab: Request vacation days for employees
- HR tab: View and verify day allocations
- Admin tab: System statistics, duplicate checks, audit trail
- Bootstrap-based responsive UI

**Problems with this stack for vacation allocation:**

- MongoDB's document model doesn't provide row-level locking
- No ACID transaction guarantees at the time of implementation
- Concurrent updates cause race conditions
- No built-in idempotency support

---

## Learning Resources

### Understanding the Problems

1. Read [PILOT0_PROBLEMS.md](../docs/en/architecture/PILOT0_PROBLEMS.md) for detailed analysis
2. Compare with [Node.js implementation](../piloto-NodeJs/README.md)
3. Compare with [.NET implementation](../piloto-Net/README.md)

### Key Takeaways

- **Concurrency is hard** - Simple solutions fail under load
- **Use proper tools** - Relational databases with ACID transactions
- **Test under load** - Bugs only appear with concurrent requests
- **Learn from mistakes** - This pilot shows what NOT to do

---

## Recommendation

Important: DO NOT USE THIS IMPLEMENTATION

Instead, use one of the modern pilots:

- [Node.js Pilot](../piloto-NodeJs/README.md) - Production-ready, good for moderate load
- [.NET Pilot](../piloto-Net/README.md) ⭐ - Production-ready, recommended for high concurrency

---

## Why Keep This Code?

This pilot is preserved for:

1. **Education** - Teaching developers about concurrency problems
2. **Comparison** - Showing the improvement in modern implementations
3. **Documentation** - Reference for what problems were solved
4. **History** - Understanding the evolution of the system

---

## Next Steps

If you're evaluating vacation management systems:

1. **Understand the problems** - Read this README and PILOT0_PROBLEMS.md
2. **Review modern solutions** - Study Node.js and .NET pilots
3. **Choose the right tool** - See [main README](../README.md) for recommendations
4. **Deploy with confidence** - Modern pilots are production-ready

---

# Piloto-0 - Implementación Base (Para Comparación)

**Estado:** OBSOLETO - Solo para propósitos educativos y de comparación

**ADVERTENCIA:** Esta implementación contiene bugs críticos de concurrencia que la hacen inadecuada para uso en producción.

---

## Descripción General

Piloto-0 es la implementación original del sistema de asignación de vacaciones usando MongoDB. Este piloto fue intencionalmente preservado para demostrar los problemas críticos que surgen del manejo inadecuado de solicitudes concurrentes en sistemas de gestión de vacaciones.

**Propósito:**

- Referencia educativa mostrando qué NO hacer
- Línea base para comparación con implementaciones modernas
- Documentación de problemas que los pilotos modernos resuelven

**Interfaz Web:** Este piloto incluye una interfaz web simple (`http://localhost:3000/app`) con tres pestañas (Worker, HR, Admin) para demostrar la funcionalidad y limitaciones del sistema.

---

## Inicio Rápido

```bash
# 1. Iniciar sistema completo
docker-compose up -d

# 2. Abrir interfaz web
open http://localhost:3000/app

# 3. Ver API Swagger
open http://localhost:3000/api-docs
```

La interfaz web proporciona:

- **Pestaña Worker**: Solicitar días de vacaciones y ver resultados de asignación
- **Pestaña HR**: Ver todas las asignaciones para días específicos
- **Pestaña Admin**: Estadísticas del sistema y verificaciones de integridad

---

## Problemas Críticos

### 1. Condiciones de Carrera

Múltiples usuarios pueden reservar el mismo slot de vacaciones simultáneamente, causando corrupción de datos y sobreventa.

**Impacto:**

- Pérdida silenciosa de datos
- Empleados piensan que tienen vacaciones cuando no las tienen
- Conflictos y disputas de negocio

### 2. Sin Soporte de Transacciones

La falta de transacciones ACID de MongoDB en esta implementación significa que las operaciones no son atómicas.

**Impacto:**

- Actualizaciones parciales posibles
- Estado inconsistente entre pasos de reserva
- Sin capacidad de rollback

### 3. Sobreventa Bajo Carga

Bajo carga concurrente, el sistema asigna más slots de los disponibles.

**Impacto:**

- Reglas de negocio violadas (slots máximos por día excedidos)
- Ventaja injusta para algunos empleados
- Confiabilidad del sistema comprometida

### 4. Sin Idempotencia

Solicitudes duplicadas (reintentos de red) crean múltiples reservas para la misma solicitud lógica.

**Impacto:**

- Asignaciones duplicadas
- Slots de vacaciones desperdiciados
- Operaciones de limpieza requeridas

---

## Por Qué Este Enfoque Falló

```
❌ Simple SELECT + UPDATE NO es seguro para acceso concurrente
❌ Sin mecanismo de bloqueo a nivel de base de datos
❌ Sin garantías de transacciones
❌ Sin detección de solicitudes duplicadas
```

**El problema fundamental:** Esta implementación asume acceso secuencial de un solo hilo. En realidad, las aplicaciones web reciben solicitudes concurrentes que deben manejarse correctamente.

---

## Cómo los Pilotos Modernos Arreglan Esto

Los pilotos Node.js y .NET abordan todos estos problemas:

✅ **Bloqueo Pesimista** - `FOR UPDATE SKIP LOCKED` previene condiciones de carrera
✅ **Soporte de Transacciones** - Garantías ACID con MySQL/PostgreSQL
✅ **Claves de Idempotencia** - Solicitudes duplicadas manejadas de forma segura
✅ **Operaciones Atómicas** - Asignaciones de semana tienen éxito o fallan completamente
✅ **Pista de Auditoría** - Cada operación registrada para depuración

[📖 Ver análisis detallado de problemas](../docs/en/architecture/PILOT0_PROBLEMS.md)

---

## Stack Tecnológico

**Este piloto usó:**

- **MongoDB** (base de datos NoSQL)
- **Express.js** + **Node.js** para API REST
- **Plantillas Pug** para interfaz web (pestañas Worker, HR, Admin)
- Operaciones básicas de lectura/actualización
- Sin mecanismo de bloqueo
- Sin soporte de transacciones

**Características del Frontend:**

- Pestaña Worker: Solicitar días de vacaciones para empleados
- Pestaña HR: Ver y verificar asignaciones de días
- Pestaña Admin: Estadísticas del sistema, verificación de duplicados, pista de auditoría
- UI responsiva basada en Bootstrap

**Problemas con este stack para asignación de vacaciones:**

- El modelo de documentos de MongoDB no proporciona bloqueo a nivel de fila
- Sin garantías de transacciones ACID al momento de la implementación
- Actualizaciones concurrentes causan condiciones de carrera
- Sin soporte integrado de idempotencia

---

## Recursos de Aprendizaje

### Entendiendo los Problemas

1. Leer [PILOT0_PROBLEMS.md](../docs/en/architecture/PILOT0_PROBLEMS.md) para análisis detallado
2. Comparar con [implementación Node.js](../piloto-NodeJs/README.md)
3. Comparar con [implementación .NET](../piloto-Net/README.md)

### Conclusiones Clave

- **La concurrencia es difícil** - Las soluciones simples fallan bajo carga
- **Use herramientas apropiadas** - Bases de datos relacionales con transacciones ACID
- **Pruebe bajo carga** - Los bugs solo aparecen con solicitudes concurrentes
- **Aprenda de los errores** - Este piloto muestra qué NO hacer

---

## Recomendación

**NO USE ESTA IMPLEMENTACIÓN**

En su lugar, use uno de los pilotos modernos:

- [Piloto Node.js](../piloto-NodeJs/README.md) - Listo para producción, bueno para carga moderada
- [Piloto .NET](../piloto-Net/README.md) ⭐ - Listo para producción, recomendado para alta concurrencia

---

## Por Qué Mantener Este Código?

Este piloto se preserva para:

1. **Educación** - Enseñar a desarrolladores sobre problemas de concurrencia
2. **Comparación** - Mostrar la mejora en implementaciones modernas
3. **Documentación** - Referencia de qué problemas fueron resueltos
4. **Historia** - Entender la evolución del sistema

---

## Próximos Pasos

Si está evaluando sistemas de gestión de vacaciones:

1. **Entienda los problemas** - Lea este README y PILOT0_PROBLEMS.md
2. **Revise soluciones modernas** - Estudie los pilotos Node.js y .NET
3. **Elija la herramienta correcta** - Vea [README principal](../README.md) para recomendaciones
4. **Despliegue con confianza** - Los pilotos modernos están listos para producción
