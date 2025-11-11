# Paneles de Grafana - Índice Completo de Documentación

**Propósito:** Índice central para toda la documentación de paneles de Grafana con navegación rápida y mapeo de casos de uso.

---

## 📊 Paneles Disponibles

### 1. [Análisis Comparativo Node.js vs .NET](./comparative-dashboard-guide.md) ⭐

**Caso de uso principal:** Toma de decisiones de tecnología

**Cuándo usar:**

- Antes del despliegue a producción (validar elección de tecnología)
- Durante pruebas de estrés (comparar rendimiento bajo carga)
- Para presentaciones a stakeholders (mostrar diferencias medibles)

**Paneles clave:** 9 paneles cubriendo métricas básicas + análisis avanzado de concurrencia

**Perspectiva principal:** Prueba la ventaja de latencia de 5-10X de .NET bajo carga concurrente

**Tiempo de revisión:** 10-15 minutos

**Ubicaciones de capturas:** `docs/en/observability/images/comparative-dashboard/01-*.png` hasta `09-*.png`

---

### 2. [Panel de Salud Operacional](./operational-health-dashboard-guide.md)

**Caso de uso principal:** Monitoreo de operaciones diarias

**Cuándo usar:**

- Chequeos de salud matutinos
- Respuesta a incidentes (primer panel a revisar)
- Durante despliegues (monitorear impacto)
- Cambios de turno

**Paneles clave:** 12 paneles cubriendo estado de servicio, errores, rendimiento y métricas de negocio

**Perspectiva principal:** Chequeo rápido de salud - ¿están todos los servicios en verde?

**Tiempo de revisión:** 5 minutos

**Ubicaciones de capturas:** `docs/en/observability/images/operational-health/01-*.png` hasta `12-*.png`

---

### 3. [Análisis de Límites y Escalabilidad](./limits-scalability-dashboard-guide.md)

**Caso de uso principal:** Planificación de capacidad

**Cuándo usar:**

- Análisis de pruebas de carga
- Ejercicios de planificación de capacidad
- Decisiones de escalamiento
- Optimización de rendimiento
- Validación pre-producción

**Paneles clave:** 8 paneles cubriendo límites de rendimiento, uso de recursos y proyecciones

**Perspectiva principal:** ¿Dónde están los cuellos de botella y cuándo alcanzaremos capacidad?

**Tiempo de revisión:** 15-20 minutos durante prueba de carga

**Ubicaciones de capturas:** `docs/en/observability/images/limits-scalability/01-*.png` hasta `08-*.png`

---

### 4. [Evaluación de Viabilidad del Sistema](./viability-dashboard-guide.md)

**Caso de uso principal:** Decisión de preparación para producción

**Cuándo usar:**

- Revisión pre-producción
- Presentaciones a stakeholders
- Validación de requisitos
- Justificación de ROI
- Reportes ejecutivos

**Paneles clave:** 10 paneles cubriendo requisitos funcionales, valor de negocio y validación técnica

**Perspectiva principal:** ¿Está el sistema listo para producción? (Decisión Ir/No-Ir)

**Tiempo de revisión:** 10 minutos (3 minutos para resumen ejecutivo)

**Ubicaciones de capturas:** `docs/en/observability/images/viability-dashboard/01-*.png` hasta `10-*.png`

---

## 🎯 Caso de Uso → Referencia Rápida de Panel

### Necesito... → Usar este panel

| Caso de Uso | Panel Principal | Panel de Apoyo |
|----------|-------------------|---------------------|
| **Tomar decisión de tecnología** | Análisis Comparativo | Límites y Escalabilidad |
| **Chequeo de salud diario** | Salud Operacional | - |
| **Responder a incidente** | Salud Operacional | Comparativo (si es rendimiento) |
| **Planificar capacidad** | Límites y Escalabilidad | Salud Operacional |
| **Validar listo para producción** | Viabilidad del Sistema | Todos los demás |
| **Presentar a ejecutivos** | Viabilidad del Sistema | Comparativo (breve) |
| **Demostrar ventajas de .NET** | Análisis Comparativo | - |
| **Optimizar rendimiento** | Límites y Escalabilidad | Comparativo |
| **Validar requisitos** | Viabilidad del Sistema | - |
| **Solucionar errores** | Salud Operacional | - |
| **Proyectar necesidades de escalamiento** | Límites y Escalabilidad | - |
| **Mostrar valor de negocio** | Viabilidad del Sistema | Salud Operacional |

---

## 📸 Convención de Nombres de Capturas de Pantalla

Todas las capturas siguen este patrón:

```
docs/en/observability/images/{dashboard-name}/{panel-number}-{panel-name}.png
```

### Estructura de Directorios

```
docs/en/observability/images/
├── comparative-dashboard/
│   ├── 01-requests-per-second.png
│   ├── 02-avg-response-time.png
│   ├── 03-cpu-usage.png
│   ├── 04-memory-usage.png
│   ├── 05-error-rate.png
│   ├── 06-multicore-efficiency.png
│   ├── 07-concurrency-architecture.png
│   ├── 08-efficiency-per-core.png
│   └── 09-latency-stress.png
│
├── operational-health/
│   ├── 01-legacy-status.png
│   ├── 02-nodejs-status.png
│   ├── 03-dotnet-status.png
│   ├── 04-database-status.png
│   ├── 05-mysql-connections.png
│   ├── 06-errors-per-minute.png
│   ├── 07-api-traffic.png
│   ├── 08-status-codes.png
│   ├── 09-response-times.png
│   ├── 10-cpu-usage.png
│   ├── 11-available-slots.png
│   └── 12-mysql-commands.png
│
├── limits-scalability/
│   ├── 01-performance-concurrency.png
│   ├── 02-cpu-memory-load.png
│   ├── 03-database-load.png
│   ├── 04-response-heatmap.png
│   ├── 05-gc-events.png
│   ├── 06-network-saturation.png
│   ├── 07-capacity-reserve.png
│   └── 08-scalability-forecast.png
│
└── viability-dashboard/
    ├── 01-functional-requirements.png
    ├── 02-requests-by-type.png
    ├── 03-system-availability.png
    ├── 04-slot-utilization.png
    ├── 05-response-times-operation.png
    ├── 06-error-rate-pilot.png
    ├── 07-slot-occupation.png
    ├── 08-fair-distribution.png
    ├── 09-concurrency-validation.png
    └── 10-idempotency-validation.png
```

---

## 🚀 Guía de Inicio Rápido

### Para Equipo de Operaciones Diarias

**Rutina Matutina (5 min):**

1. Abrir [Panel de Salud Operacional](./operational-health-dashboard-guide.md)
2. Revisar fila superior: ¿Todos los servicios en verde? ✅
3. Revisar panel de errores: ¿Algo rojo? Investigar
4. Listo ✅

### Para Ingenieros de Rendimiento

**Rutina de Prueba de Carga (30 min):**

1. Ejecutar prueba: `dotnet run --file scripts/EXTREME-load-test.cs`
2. Abrir [Panel de Análisis Comparativo](./comparative-dashboard-guide.md)
3. Observar Panel 9 (Latencia p95/p99) - MÉTRICA CLAVE
4. Abrir [Panel de Límites y Escalabilidad](./limits-scalability-dashboard-guide.md)
5. Identificar cuellos de botella en Panel 1 (Rendimiento vs Concurrencia)
6. Documentar hallazgos

### Para Líderes Técnicos

**Revisión de Preparación para Producción (15 min):**

1. Abrir [Panel de Viabilidad del Sistema](./viability-dashboard-guide.md)
2. Verificar Panel 1: ¿Todos los requisitos en verde? ✅
3. Revisar Panel 3: ¿Uptime > 99.5%? ✅
4. Verificar Panel 6: ¿Tasa de errores 0%? ✅
5. Validar Panel 9: ¿Cero duplicados? ✅
6. Decisión: Ir/No-Ir

### Para Ejecutivos

**Revisión de Negocio (3 min):**

1. Abrir [Panel de Viabilidad del Sistema](./viability-dashboard-guide.md)
2. Mostrar Panel 1: Todas las funcionalidades funcionando ✅
3. Mostrar Panel 3: 99.95% uptime ✅
4. Mostrar Panel 6: 0% errores vs legacy 2% ✅
5. Mensaje: "Sistema funciona, es confiable, empleados usándolo."

---

## 📋 Flujos de Trabajo Comunes de Paneles

### Flujo de Trabajo: Decisión de Tecnología

**Objetivo:** Elegir entre Node.js y .NET para producción

**Pasos:**

1. Ejecutar prueba de estrés (`dotnet run --file scripts/EXTREME-load-test.cs`)
2. Abrir [Panel Comparativo](./comparative-dashboard-guide.md)
3. Enfocarse en Panel 9: Latencia bajo estrés
   - .NET: 100-200ms ✅
   - Node.js: 500-1000ms ⚠️
4. Revisar Panel 6: Uso de múltiples núcleos
   - .NET: 200%+ (múltiples núcleos) ✅
   - Node.js: ~100% (límite de un solo núcleo) ⚠️
5. **Decisión:** .NET recomendado (5-10X mejor latencia bajo carga realista)

**Tiempo:** 10 minutos

---

### Flujo de Trabajo: Respuesta a Incidentes

**Objetivo:** Identificar y resolver rápidamente problema de producción

**Pasos:**

1. Alerta se dispara → Abrir [Panel de Salud Operacional](./operational-health-dashboard-guide.md)
2. Revisar Panel 1-3: ¿Qué pilot está rojo?
3. Revisar Panel 6: ¿Tasa de errores aumentando?
4. Revisar Panel 4: ¿Base de datos caída?
5. Revisar Panel 9: ¿Latencia elevada?
6. Diagnosticar: Bug de aplicación vs Problema de infraestructura
7. Tomar acción basada en hallazgos

**Tiempo:** 2-3 minutos para clasificación

---

### Flujo de Trabajo: Planificación de Capacidad

**Objetivo:** Determinar cuándo escalar y cuánto

**Pasos:**

1. Ejecutar prueba de carga con tráfico creciente
2. Abrir [Panel de Límites y Escalabilidad](./limits-scalability-dashboard-guide.md)
3. Panel 1: Anotar dónde se estanca el throughput
   - Node.js: ~70 req/s
   - .NET: ~120 req/s
4. Panel 7: Revisar reserva de capacidad
   - ¿Cuánto margen queda?
5. Panel 8: Revisar proyección
   - ¿Cuándo alcanzaremos límites?
6. **Decisión:** Escalar cuando reserva < 30%

**Tiempo:** 20 minutos durante prueba de carga

---

### Flujo de Trabajo: Presentación a Stakeholders

**Objetivo:** Mostrar valor de negocio y preparación del sistema

**Pasos:**

1. Abrir [Panel de Viabilidad del Sistema](./viability-dashboard-guide.md)
2. **Diapositiva 1 (30s):** Panel 1 - Todas las funcionalidades validadas ✅
3. **Diapositiva 2 (30s):** Panel 3 - 99.95% uptime ✅
4. **Diapositiva 3 (1m):** Panel 6 - Comparación de errores (Legacy 2% vs Nuevo 0%) ✅
5. Abrir [Panel Comparativo](./comparative-dashboard-guide.md)
6. **Diapositiva 4 (1m):** Panel 9 - Ventaja de latencia (5-10X mejor) ✅
7. **Conclusión:** "Funciona, confiable, rápido, empleados usándolo. Listo para producción."

**Tiempo:** 3-4 minutos de presentación

---

## 🔧 Cómo Capturar Capturas de Pantalla

### Preparación

1. **Ejecutar prueba de estrés:**

   ```powershell
   dotnet run --file scripts/EXTREME-load-test.cs
   ```

2. **Esperar estado estable:**
   - Dejar que la prueba corra 1-2 minutos
   - Capturar durante pico de estrés (minutos 2-3)

3. **Abrir Grafana:**
   - URL: <http://localhost:3002>
   - Navegar al panel

### Configuración de Captura

**Configuración del navegador:**

- Modo pantalla completa (F11)
- Ocultar barra de marcadores
- Zoom: 100% (Ctrl+0)
- Tema oscuro (coincide con panel)

**Herramienta de captura:**

- Windows: Win+Shift+S (Snipping Tool)
- O: Extensión de navegador (FireShot, Awesome Screenshot)
- Formato: PNG
- Calidad: Alta

### Qué Capturar

**Para cada panel:**

1. Incluir título del panel
2. Incluir indicador de rango de tiempo
3. Incluir leyenda (si está presente)
4. Incluir etiquetas de ejes
5. Recortar ajustadamente alrededor del panel
6. Mostrar datos durante momento interesante (carga pico)

**Momento:**

- Panel Comparativo: Durante prueba de estrés (minutos 2-3)
- Salud Operacional: Durante tráfico normal
- Límites y Escalabilidad: Durante aumento de prueba de carga
- Viabilidad: Después de completar prueba (mostrando resultados)

### Nomenclatura de Archivos

Seguir convención exacta:

```
{panel-number}-{descriptive-name}.png
```

Ejemplos:

- ✅ `01-requests-per-second.png`
- ✅ `09-latency-stress.png`
- ❌ `panel1.png`
- ❌ `Screenshot 2025-10-03.png`

### Verificación

Después de capturar, verificar:

- [ ] Texto legible (no demasiado pequeño)
- [ ] Etiquetas de ejes claras
- [ ] Leyenda visible
- [ ] Datos visibles (no panel en blanco)
- [ ] Nombre de archivo correcto
- [ ] Guardado en directorio correcto

---

## 📚 Recursos Adicionales

### Documentación Relacionada

- [Descripción General de Observabilidad](./overview.md) - Arquitectura de alto nivel
- [Guía de Pruebas de Rendimiento](../guides/performance-testing.md) - Cómo ejecutar pruebas
- [Resultados de Rendimiento](../benchmarks/RESULTADOS_RENDIMIENTO.md) - Datos de benchmark
- [Descripción General de Arquitectura](../architecture/OVERVIEW.md) - Diseño del sistema

### Scripts

- `dotnet run --file scripts/EXTREME-load-test.cs` - Prueba de estrés para Panel Comparativo
- `dotnet run --file scripts/generate-load-all-pilots.cs` - Carga general para otros paneles
- `scripts/DEMO-INSTRUCCIONES.md` - Instrucciones de demostración

### Acceso a Paneles

| Panel | Grafana Node.js | Grafana .NET |
|-----------|-----------------|--------------|
| Comparativo | <http://localhost:3001> | <http://localhost:3002> |
| Operacional | <http://localhost:3001> | <http://localhost:3002> |
| Límites | <http://localhost:3001> | <http://localhost:3002> |
| Viabilidad | <http://localhost:3001> | <http://localhost:3002> |

**Nota:** Ambas instancias de Grafana muestran los mismos paneles (datos de ambos pilots)

---

## 🎯 Resumen: ¿Qué Panel Cuándo?

```
┌─────────────────────────────────────────────────┐
│  Tu Pregunta           →   Panel a Usar          │
├─────────────────────────────────────────────────┤
│  ¿Sistema saludable?   →   Salud Operacional     │
│  ¿Qué tech usar?       →   Análisis Comparativo  │
│  ¿Listo para prod?     →   Viabilidad Sistema    │
│  ¿Dónde está límite?   →   Límites y Escalabil.  │
│  ¿Por qué está lento?  →   Comparativo + Límites │
│  ¿Cómo escalar?        →   Límites y Escalabil.  │
│  ¿Funciona?            →   Viabilidad Sistema    │
│  Mostrar valor negocio →   Viabilidad Sistema    │
└─────────────────────────────────────────────────┘
```

**Árbol de decisión rápido:**

1. **¿Ops diarias?** → Salud Operacional
2. **¿Pruebas de carga?** → Límites y Escalabilidad
3. **¿Elegir tech?** → Análisis Comparativo
4. **¿Desplegar a prod?** → Viabilidad del Sistema
5. **¿Presentar a ejecutivos?** → Viabilidad del Sistema → Comparativo (breve)

---

**Recuerda:**

- Capturar capturas durante **carga activa** para mejores visuales
- Usar **convención exacta de nombres de archivo** para que la documentación funcione
- **Panel Comparativo Panel 9** es la métrica CLAVE para recomendación de .NET

---

*Última actualización: 3 de octubre, 2025*
