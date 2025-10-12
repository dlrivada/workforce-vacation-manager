# Guía de Interpretación de Datos de Benchmarks

**Última Actualización:** 12 de octubre de 2025

Esta guía te ayuda a interpretar los datos de benchmarks de rendimiento del sistema de asignación de vacaciones y tomar decisiones tecnológicas informadas.

---

## Comprendiendo las Métricas

### Métricas de Latencia

#### Latencia Media
**Qué es:** El tiempo de respuesta promedio en todas las solicitudes.

**Cómo interpretarla:**
- **< 50ms:** Excelente - Los usuarios no notarán ningún retraso
- **50-100ms:** Bueno - Aceptable para la mayoría de aplicaciones web
- **100-200ms:** Regular - Notorio pero tolerable
- **> 200ms:** Malo - Los usuarios percibirán el sistema como lento

**Ejemplo de nuestras pruebas:**
- Node.js: 19.9ms (Excelente)
- .NET: 0.4ms (Excepcional)

#### Latencia P95 / P99
**Qué es:** El tiempo de respuesta que es más rápido que el 95% o 99% de las solicitudes.

**Por qué importa:** La media puede ocultar valores atípicos. P95/P99 muestra lo que experimentan tus usuarios más lentos.

**Cómo interpretarla:**
- P95 < 100ms: La mayoría de usuarios tiene una experiencia rápida
- P99 < 200ms: Incluso los usuarios con menos suerte obtienen tiempos razonables
- P99 > 500ms: Algunos usuarios notarán lentitud

**Ejemplo de nuestras pruebas de carga extrema:**
- Node.js P95: 500-1000ms bajo estrés (se degrada significativamente)
- .NET P95: 100-200ms bajo estrés (se mantiene estable)

**Punto Clave:** La estabilidad de P99 bajo carga es crucial para la satisfacción del usuario durante eventos de alta demanda como aperturas de ventanas de vacaciones.

---

### Métricas de Throughput

#### Solicitudes por Segundo (req/s)
**Qué es:** Cuántas solicitudes puede manejar el sistema simultáneamente.

**Cómo interpretarlo:**
- **< 50 req/s:** Adecuado para equipos pequeños (< 100 empleados)
- **50-200 req/s:** Organizaciones medianas (100-1000 empleados)
- **> 200 req/s:** Grandes empresas o escenarios de carga pico

**Ejemplo de nuestras pruebas:**
- Node.js: 200 req/s sostenidos (prueba Artillery)
- .NET: 100 req/s probados (duración de prueba más corta)

**Nota:** Ambos sistemas pueden manejar cargas más altas; estos números reflejan la configuración de prueba más que límites reales.

#### Tasa de Éxito
**Qué es:** Porcentaje de solicitudes que se completan exitosamente (HTTP 200 o 409 esperado).

**Cómo interpretarla:**
- **100%:** Perfecto - Sin errores o timeouts
- **99-99.9%:** Aceptable - Pocos errores transitorios
- **< 99%:** Preocupante - Investigar causa de fallos

**Ejemplo de nuestras pruebas:**
- Node.js: 100% (20,100 solicitudes)
- .NET: 100% (1,000 solicitudes)

---

### Utilización de Recursos

#### Utilización de CPU
**Por qué importa:** Qué tan eficientemente el sistema usa los núcleos de CPU disponibles.

**Cómo interpretarlo:**
- **Limitado a un núcleo:** La aplicación no puede escalar con más núcleos de CPU
- **Escalado multi-núcleo:** La aplicación se beneficia de núcleos adicionales
- **Saturación > 80%:** Puede necesitar planificación de capacidad

**Ejemplo de nuestras pruebas de carga extrema:**
- Node.js: Limitado a ~1 núcleo (event loop de un solo hilo)
- .NET: Escala a través de múltiples núcleos (ThreadPool)

**Impacto en el Negocio:** .NET proporciona mejor ROI en la inversión de hardware de servidor.

#### ThreadPool / Modelo de Concurrencia
**Qué es:** Cómo la aplicación maneja múltiples solicitudes simultáneas.

**Cómo interpretarlo:**

**Node.js (Event Loop):**
- **Fortaleza:** Excelente para tareas I/O-bound con muchas conexiones
- **Debilidad:** Operaciones CPU-bound bloquean todo el event loop
- **Mejor para:** Alta I/O, cargas de trabajo con bajo CPU

**.NET (ThreadPool):**
- **Fortaleza:** Escala con carga concurrente, usa múltiples núcleos
- **Debilidad:** Overhead de memoria ligeramente mayor por solicitud
- **Mejor para:** Cargas de trabajo CPU-bound o alta concurrencia

**Ejemplo de nuestras pruebas:**
- Node.js: 1 hilo siempre
- .NET: 10-50+ hilos dinámicamente

---

## Leyendo la Comparación de Rendimiento

### Cuándo Node.js Gana

**Escenario:** Carga baja a moderada (< 50 usuarios concurrentes)
- Menor latencia en cargas normales (19.9ms media)
- Modelo de despliegue más simple
- Menor huella de recursos

**Elige Node.js si:**
- Tu organización tiene < 100 empleados
- Las solicitudes de vacaciones se distribuyen a lo largo del día (no concentradas)
- El equipo tiene fuerte experiencia en JavaScript/TypeScript
- El presupuesto para hardware de servidor está limitado

### Cuándo .NET Gana

**Escenario:** Alta carga concurrente (100+ usuarios simultáneos)
- 5-10X mejor estabilidad de latencia bajo estrés (100-200ms vs 500-1000ms)
- Utilización eficiente multi-núcleo
- Mantiene rendimiento durante eventos de "ventana de apertura"

**Elige .NET si:**
- Múltiples usuarios compiten por slots limitados simultáneamente
- Eventos de "ventana de apertura" crean picos de tráfico
- La experiencia de usuario y equidad percibida son prioridades del negocio
- El ROI del hardware de servidor importa

---

## Aplicación al Mundo Real

### El Escenario de Apertura de Ventana de Vacaciones

**Contexto de Negocio:**
- 1000 empleados
- El período de vacaciones abre lunes 8:00 AM
- Solo 3 slots disponibles por día (nivel departamento)
- Días más populares: 24-25 de diciembre, semana del 4 de julio

**Qué sucede:**
- Primeros 5 minutos: 500+ empleados solicitan simultáneamente
- Alta contención por fechas populares
- El sistema debe sentirse justo y responsivo

**Rendimiento bajo este escenario:**

| Aspecto | Node.js | .NET |
|---------|---------|------|
| **Latencia P95** | 500-1000ms | 100-200ms |
| **Percepción del usuario** | "Lento, injusto" | "Rápido, responsivo" |
| **Preocupación de equidad** | Algunos usuarios perciben el retraso como mal funcionamiento | Experiencia consistente para todos |
| **Riesgo de negocio** | Quejas a RRHH, sesgo percibido | Quejas mínimas |

**Recomendación:** Para este caso de uso, la estabilidad de latencia de .NET es crítica para la equidad percibida.

---

## Interpretando Códigos de Estado HTTP

### 200 OK - Slot Asignado
**Qué significa:** El empleado obtuvo exitosamente un slot de vacaciones.

**Tasa esperada:**
- Días populares: ~0.3% (3 slots / 1000 solicitudes)
- Días poco populares: Mucho mayor (10-50%)

**Si ves:**
- Demasiados 200s: Verificar que los límites de slot se apliquen
- Cero 200s: El sistema puede estar roto

### 409 Conflict - Slot Lleno
**Qué significa:** El empleado solicitó un día lleno, sin slots disponibles.

**Tasa esperada:**
- Días populares: ~99.7% (997 rechazos / 1000 solicitudes)
- Días poco populares: Mucho menor

**Esto es BUENO:** Muestra que los límites de slot funcionan correctamente.

### 400 Bad Request - Error de Validación
**Qué significa:** Entrada inválida (formato de fecha incorrecto, campos faltantes).

**Tasa esperada:** Debe ser muy baja (< 1%)

**Si está elevada:** Verificar validación del lado del cliente.

### 500 Internal Server Error
**Qué significa:** Error de aplicación (conexión a base de datos, bug).

**Tasa esperada:** 0% en producción

**Si hay CUALQUIER 500:** Investigar inmediatamente - indica problema del sistema.

---

## Verificación de Pruebas de Concurrencia

### Cómo Verificar que el Control de Concurrencia Funciona

#### Verificación 1: Sin Asignaciones Duplicadas
**Consulta SQL (MySQL - Node.js):**
```sql
SELECT day, slot_no, COUNT(*) as duplicates
FROM day_slots
WHERE status = 'ALLOCATED'
GROUP BY day, slot_no
HAVING COUNT(*) > 1;
```

**Esperado:** 0 filas

**Si ves filas:** El control de concurrencia está roto - bug crítico.

#### Verificación 2: Máximo 3 Slots Por Día Aplicado
**Consulta SQL (PostgreSQL - .NET):**
```sql
SELECT day, dept_id, COUNT(*) as slot_count
FROM day_slots
WHERE status = 'ALLOCATED'
GROUP BY day, dept_id
HAVING COUNT(*) > 3;
```

**Esperado:** 0 filas

**Si ves filas:** Restricción violada - investigar inmediatamente.

#### Verificación 3: Completitud de Pista de Auditoría
**Consulta SQL (ambos):**
```sql
SELECT
    COUNT(*) FILTER (WHERE result = 'SUCCESS') as successful,
    COUNT(*) FILTER (WHERE result = 'CONFLICT') as conflicts,
    COUNT(*) FILTER (WHERE result = 'ERROR') as errors
FROM audit_events
WHERE event_type = 'DAY_ALLOCATION_ATTEMPT'
    AND created_at > NOW() - INTERVAL '1 hour';
```

**Esperado:**
- Successful = Número de slots ALLOCATED
- Conflicts = Solicitudes rechazadas
- Errors = 0

---

## Interpretaciones Erróneas Comunes de Benchmarks

### Error 1: Comparar Diferentes Configuraciones de Prueba
**Incorrecto:** "Node.js es más rápido porque hizo 20,100 solicitudes vs 1,000 de .NET"

**Correcto:** Estas fueron diferentes configuraciones de prueba (duración, perfil de carga). Compara métricas como latencia P99 y tasa de éxito, no conteos absolutos de solicitudes.

### Error 2: Ignorar Condiciones de Carga
**Incorrecto:** "Node.js tiene 19.9ms de latencia media vs 0.4ms de .NET, entonces Node.js es más lento"

**Correcto:** En cargas *normales*, ambos son suficientemente rápidos. La diferencia crítica aparece bajo carga *extrema concurrente* (escenario de ventana de apertura).

### Error 3: Enfocarse Solo en la Media
**Incorrecto:** "La latencia media es buena, así que el rendimiento está bien"

**Correcto:** La latencia P95/P99 bajo estrés te dice sobre la experiencia de usuario en el peor caso. La media oculta valores atípicos.

### Error 4: No Considerar el Contexto de Negocio
**Incorrecto:** "Este sistema maneja 200 req/s, así que está bien para 1000 empleados"

**Correcto:** Si 500 empleados solicitan simultáneamente a las 8:00 AM, son 500 req en los primeros segundos - efectivamente un pico infinito de req/s.

---

## Usando Dashboards de Grafana para Análisis

### Dashboards Clave para Monitorear

#### 1. Análisis Comparativo Node.js vs .NET
**Propósito:** Comparación en tiempo real durante pruebas de carga

**Paneles clave para observar:**
1. **Tasa de Solicitudes**: ¿Ambos sistemas reciben carga similar?
2. **Latencia P95/P99**: ¿Cómo se comparan los tiempos de respuesta bajo estrés?
3. **Utilización de CPU**: ¿Node.js está saturando un solo núcleo?
4. **Escalado de ThreadPool** (.NET): ¿El ThreadPool está creciendo para manejar la carga?
5. **Tasa de Errores**: ¿Algún sistema está arrojando errores 5xx?

**Cómo se ve el éxito:**
- P99 se mantiene por debajo de 200ms bajo carga
- Sin errores 5xx
- Utilización de CPU escala con la carga (para .NET)
- Tasa de errores se mantiene en 0%

#### 2. Dashboard de Salud Operacional
**Propósito:** Monitoreo de producción diario

**Métricas clave:**
- Uptime de API: Debe ser 100%
- Connection pool de base de datos: Debe mantenerse por debajo del 80% de utilización
- Tasa de errores: Debe ser 0%
- Tiempo de respuesta: Debe mantenerse consistente

#### 3. Dashboard de Límites y Escalabilidad
**Propósito:** Planificación de capacidad

**Úsalo para responder:**
- ¿Cuándo necesitaremos más capacidad?
- ¿Cuál es nuestro margen de seguridad?
- ¿Estamos alcanzando límites de base de datos?

---

## Próximos Pasos Después del Benchmarking

### 1. Validar con Datos Similares a Producción
- Importar conteo realista de empleados
- Usar estructuras de departamento reales
- Probar con longitudes reales de períodos de vacaciones

### 2. Establecer Líneas Base
- Registrar latencia P95/P99 actual
- Establecer umbrales de alerta (ej: P99 > 200ms)
- Documentar tasas de éxito esperadas

### 3. Planificar para Carga Pico
- Calcular usuarios simultáneos en el peor caso
- Agregar margen de seguridad de 2-3X
- Probar a pico + 50%

### 4. Configurar Monitoreo Continuo
- Desplegar Prometheus + Grafana en producción
- Configurar alertas (PagerDuty, Slack)
- Crear runbooks para problemas comunes

---

## Recursos Adicionales

- [Resultados de Rendimiento](./RESULTADOS_RENDIMIENTO.md) - Datos detallados de benchmarks
- [Comparación de Pilotos](../architecture/pilot-comparison.md) - Diferencias de arquitectura técnica
- [Guía de Pruebas de Rendimiento](../guides/performance-testing.md) - Cómo ejecutar tus propios benchmarks
- [Resumen Ejecutivo](../executive/RESUMEN_EJECUTIVO.md) - Perspectiva de negocio

---

*Última actualización: 12 de octubre de 2025*
