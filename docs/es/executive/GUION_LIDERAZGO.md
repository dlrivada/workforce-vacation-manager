# Guion de Liderazgo Técnico: Del Análisis del Problema a la Solución Lista para Producción

**Tipo de Documento:** Guía de Liderazgo y Metodología de Proyecto
**Audiencia:** Líderes de Ingeniería, Gerentes de Proyecto, Desarrolladores Senior en transición a roles de liderazgo
**Última Actualización:** 12 de noviembre de 2025
**Versión:** 2.0

---

## Propósito y Audiencia

Este documento está diseñado para un **colega líder de ingeniería que es nuevo en su rol de liderazgo** y desea entender cómo este proyecto fue gestionado desde la identificación del problema hasta la implementación lista para producción.

A diferencia de los resúmenes ejecutivos típicos, este guion documenta la **metodología real, el proceso de toma de decisiones y el gobierno técnico** utilizados en este proyecto. Sirve como referencia comprensiva para:

- Entender cómo analizar y reproducir problemas sistemáticamente
- Tomar decisiones estratégicas de stack tecnológico basadas en capacidades del equipo
- Implementar gestión rigurosa de testing y calidad
- Crear sistemas de documentación multi-capa
- Gestionar deuda técnica y riesgo
- Balancear pragmatismo a corto plazo con excelencia a largo plazo

**Léelo secuencialmente.** Cada sección se construye sobre las anteriores e incluye ejemplos prácticos de este proyecto.

---

## Tabla de Contenidos

1. [Contexto del Proyecto y Problema de Negocio](#1-contexto-del-proyecto-y-problema-de-negocio)
2. [Metodología: Problema a Solución](#2-metodología-problema-a-solución)
3. [Testing y Gestión de Calidad](#3-testing-y-gestión-de-calidad)
4. [Sistema de Documentación](#4-sistema-de-documentación)
5. [Observabilidad y Métricas](#5-observabilidad-y-métricas)
6. [Gestión de Calidad y CI/CD](#6-gestión-de-calidad-y-cicd)
7. [Lecciones Aprendidas](#7-lecciones-aprendidas)
8. [Guía Práctica de Onboarding](#8-guía-práctica-de-onboarding)

---

## 1. Contexto del Proyecto y Problema de Negocio

### 1.1 El Problema de Negocio

**Situación:** Múltiples unidades de negocio reportaron que las asignaciones de vacaciones estaban colisionando bajo alta demanda. El sistema existente no podía garantizar:

- Equidad (primero en llegar, primero en ser atendido)
- Consistencia (sin dobles reservas)
- Auditoría (quién obtuvo qué, cuándo y por qué)

**Lo que está en juego:**

- Satisfacción de empleados (vacaciones es un beneficio crítico)
- Cumplimiento legal (rastros de auditoría requeridos)
- Eficiencia operacional (carga de trabajo de RRHH)
- Confiabilidad del sistema (carga pico durante "ventanas de apertura")

**Insight Crítico:** Esto no es solo un problema de "hacer que funcione". Es un problema de **concurrencia, consistencia y cumplimiento** que requiere pensamiento arquitectónico profundo.

### 1.2 Objetivos del Proyecto

**Metas Principales:**

1. **Entender el problema profundamente** a través de reproducción controlada
2. **Documentar modos de fallo** para prevenir recurrencia
3. **Implementar soluciones correctas** usando patrones probados
4. **Validar exhaustivamente** a través de testing multi-nivel
5. **Optimizar estratégicamente** para escala de producción
6. **Capturar conocimiento** para aprendizaje organizacional

**Criterios de Éxito:**

- Cero condiciones de carrera bajo carga concurrente
- 100% idempotencia (reintentos seguros)
- Operaciones de semana atómicas (todo o nada)
- Rastro de auditoría completo
- Latencia estable bajo estrés (p95 < 200ms)
- Documentación comprehensiva

### 1.3 Análisis de Stakeholders

```mermaid
graph TB
    subgraph "Stakeholders"
        E[Empleados] -->|Necesitan| F[Asignación justa de vacaciones]
        HR[Dpto. RRHH] -->|Necesita| A[Cumplimiento de auditoría]
        IT[Operaciones TI] -->|Necesita| R[Sistema confiable]
        L[Liderazgo] -->|Necesita| ROI[ROI en inversión]
    end

    subgraph "Entregables del Proyecto"
        F --> P1[Asignación sin condiciones de carrera]
        A --> P2[Rastro de auditoría completo]
        R --> P3[Confiabilidad grado producción]
        ROI --> P4[Mejoras medibles]
    end

    style E fill:#9f9,stroke:#333,stroke-width:2px
    style P1 fill:#9cf,stroke:#333,stroke-width:2px
```

**Lección de Liderazgo:** Cada stakeholder tiene diferentes criterios de éxito. La corrección técnica por sí sola no es suficiente—necesitas auditoría, rendimiento y ROI medible.

---

## 2. Metodología: Problema a Solución

### 2.1 Fase 1: Análisis y Comprensión

**Enfoque:** Antes de escribir cualquier código de producción, analizamos el espacio del problema sistemáticamente.

#### 2.1.1 Análisis de Requisitos

**Requisitos Funcionales:**

- Empleados solicitan días de vacaciones (día individual o semana completa)
- Sistema verifica disponibilidad (máximo 3 slots por departamento por día)
- Asignación es inmediata (sin flujo de aprobación)
- Sistema previene dobles reservas

**Requisitos No Funcionales (Críticos):**

- **Concurrencia:** Manejar 200+ solicitudes simultáneas durante "ventana de apertura"
- **Idempotencia:** Reintentos de red no deben crear duplicados
- **Atomicidad:** Asignaciones de semana son todo-o-nada (sin semanas parciales)
- **Auditoría:** Cada solicitud registrada con IDs de correlación
- **Rendimiento:** Latencia p95 < 500ms bajo estrés (Node.js), < 200ms (.NET)

**Decisión de Liderazgo:** Pasamos tiempo significativo en requisitos no funcionales porque **ahí es donde fallan los sistemas de producción**. Los equipos junior a menudo omiten este análisis.

#### 2.1.2 Análisis de Riesgos

**Riesgos Identificados:**

| Riesgo | Impacto | Probabilidad | Estrategia de Mitigación |
|--------|---------|--------------|--------------------------|
| Condiciones de carrera | Corrupción de datos | **ALTA** | Bloqueo pesimista (FOR UPDATE SKIP LOCKED) |
| Asignaciones duplicadas | Violación de regla de negocio | **ALTA** | Patrón de claves de idempotencia |
| Fallos parciales de semana | Confusión del usuario | **MEDIA** | Confirmación en dos fases (HOLD → ALLOCATE) |
| Sin rastro de auditoría | Fallo de cumplimiento | **ALTA** | Registro comprehensivo de eventos |
| Degradación de rendimiento | UX pobre | **MEDIA** | Testing de carga + optimización de stack |

**Insight Clave:** Identificamos "condiciones de carrera" como el riesgo técnico #1 tempranamente. Muchos equipos descubren esto solo en producción.

#### 2.1.3 Definición de Criterios de Éxito

**Resultados Medibles:**

- ✅ 100% tasa de aprobación de tests (346 tests a través de todos los pilotos)
- ✅ Cero condiciones de carrera detectadas en tests de carga (20,000+ solicitudes)
- ✅ Cero asignaciones duplicadas de tests de idempotencia
- ✅ Estabilidad de latencia p95 bajo estrés
- ✅ Documentación completa (arquitectura, guías, ADRs)

### 2.2 Fase 2: Reproducción Controlada (Piloto-0)

**Filosofía:** "Si no puedes reproducirlo, no lo entiendes."

#### 2.2.1 Propósito del Piloto-0

**Meta Estratégica:** Crear una **herramienta de enseñanza** que demuestre errores arquitectónicos comunes.

**Qué es el Piloto-0:**

- Un ambiente controlado que reproduce patrones pre-modernos
- MongoDB + Node.js (JavaScript, sin TypeScript)
- Lógica simple "verificar-luego-escribir"
- Sin bloqueo, sin idempotencia, sin atomicidad

**Qué NO es el Piloto-0:**

- ❌ Una solución lista para producción
- ❌ Una "versión 1.0" que evolucionó a versión 2.0
- ❌ Un punto de partida aceptable para producción

**Distinción Crítica:** El Piloto-0 es **arquitectónicamente incorrecto por diseño**. Es una línea base para documentar modos de fallo.

#### 2.2.2 Razón de Elección de Tecnología

**¿Por qué MongoDB + JavaScript?**

- Representa el enfoque común de "desarrollador junior" primero
- Rápido de escribir (gratificación inmediata)
- Parece funcionar en pruebas locales
- **Falla espectacularmente bajo condiciones de producción**

**Código de Ejemplo (Piloto-0 - Incorrecto):**

```javascript
// ❌ INCORRECTO: Vulnerabilidad de condición de carrera
async function allocateDay(employeeId, day) {
  // Paso 1: Verificar disponibilidad
  const availableSlot = await db.collection('slots').findOne({
    day: day,
    status: 'AVAILABLE'
  });

  if (!availableSlot) {
    return { status: 'FULL' };
  }

  // ⚠️ PROBLEMA: Otra solicitud puede llegar aquí antes del paso 2

  // Paso 2: Actualizar slot
  await db.collection('slots').updateOne(
    { _id: availableSlot._id },
    { $set: { status: 'ALLOCATED', employeeId: employeeId } }
  );

  return { status: 'SUCCESS', slotId: availableSlot._id };
}
```

**Qué Sale Mal:**

1. Dos solicitudes ejecutan el Paso 1 simultáneamente
2. Ambas ven el mismo slot disponible
3. Ambas ejecutan el Paso 2
4. La última escritura gana, la primera asignación se pierde silenciosamente

#### 2.2.3 Modos de Fallo Documentados

**Resultados de Test:** `piloto-0/scripts/test-api.cs`

```bash
[PASS] health endpoint
[PASS] day request success (2025-11-01)
[FAIL] idempotency protection (problema conocido)
      HTTPs 200/200  # Ambas solicitudes exitosas = asignación duplicada
[FAIL] overbooking protection (<=3 per day) (problema conocido)
      HTTPs: 200/200/200/200  # La 4ta solicitud exitosa = violó restricción
```

**Documentación Clave:** `docs/es/architecture/PILOT0_PROBLEMS.md`

Este documento usa:

- Diagramas de secuencia mostrando condiciones de carrera
- Ejemplos de código comparando enfoques incorrectos vs correctos
- Casos de test probando los fallos
- Explicaciones detalladas de por qué cada patrón falla

**Lección de Liderazgo:** Tener un **ambiente de fallo controlado** es invaluable para:

- Entrenar desarrolladores junior
- Justificar decisiones arquitectónicas a stakeholders
- Crear comparaciones claras "antes/después"
- Documentación que es concreta, no teórica

