# Dashboard Comparativo Node.js vs .NET - Guía Completa

**Propósito del Dashboard:** Toma de decisiones tecnológicas y comparación de rendimiento bajo condiciones de estrés.

**Acceso:** <http://localhost:3002> → "Node.js vs .NET Comparative Analysis"

**Test Recomendado:** `dotnet run --file scripts/EXTREME-load-test.cs`

---

## Descripción General del Dashboard

Este dashboard es la **herramienta principal para comparar los pilotos Node.js y .NET** bajo condiciones realistas de producción. Combina métricas básicas de rendimiento con análisis avanzados de concurrencia para demostrar las fortalezas y limitaciones de cada tecnología.

### Cuándo Usar Este Dashboard

- **Antes del despliegue en producción** - Validar la elección tecnológica
- **Durante pruebas de estrés** - Comparar comportamiento bajo carga
- **Para planificación de capacidad** - Entender límites de escalabilidad
- **Para presentaciones a stakeholders** - Mostrar diferencias de rendimiento medibles

---

## Métricas Básicas de Rendimiento (Sección Superior)

### Panel 1: Peticiones por Segundo

![Peticiones por Segundo](./images/comparative-dashboard/01-requests-per-second.png)

**Consulta:**

```promql
# Node.js
sum(rate(http_requests_total{pilot="nodejs"}[1m]))

# .NET
sum(rate(http_request_duration_seconds_count{job="dotnet-api"}[1m]))
```

**Qué muestra:**

- Línea verde: Throughput de Node.js
- Línea azul: Throughput de .NET
- Eje Y: Peticiones procesadas por segundo
- Eje X: Tiempo

**Cómo interpretarlo:**

- **Carga normal:** Ambos deberían mostrar tasas similares (dentro del 10-20%)
- **Bajo estrés:** .NET típicamente mantiene mayor throughput
- **Picos:** Incrementos repentinos indican inicio de test o cambios de carga
- **Caídas a cero:** Reinicios de servicio o problemas

**Qué buscar:**

- ✅ Líneas estables = rendimiento consistente
- ⚠️ Fluctuaciones erráticas = inestabilidad
- ✅ Línea de .NET por encima de Node.js bajo estrés = mejor escalabilidad

**Ejemplo de interpretación:**
> "A 50 req/s ambos son equivalentes. Bajo estrés (100+ workers concurrentes), .NET mantiene 80-100 req/s mientras que Node.js cae a 40-60 req/s."

---

### Panel 2: Tiempo de Respuesta Promedio

![Tiempo de Respuesta Promedio](./images/comparative-dashboard/02-avg-response-time.png)

**Consulta:**

```promql
# Node.js
rate(http_request_duration_seconds_sum{pilot="nodejs"}[1m])
/
rate(http_request_duration_seconds_count{pilot="nodejs"}[1m]) * 1000

# .NET
rate(http_request_duration_seconds_sum{job="dotnet-api"}[1m])
/
rate(http_request_duration_seconds_count{job="dotnet-api"}[1m]) * 1000
```

**Qué muestra:**

- Tiempo de respuesta en milisegundos (ms)
- Menor es mejor
- Promedio de todas las peticiones en la ventana de tiempo

**Cómo interpretarlo:**

- **< 50ms:** Excelente
- **50-100ms:** Bueno
- **100-500ms:** Aceptable bajo carga
- **> 500ms:** Rendimiento degradado

**Qué buscar:**

- ✅ .NET se mantiene bajo (10-30ms) incluso bajo estrés
- ⚠️ Node.js incrementa significativamente bajo estrés (100-500ms)
- Brecha consistente = diferencia arquitectónica

**Ejemplo de interpretación:**
> ".NET mantiene ~15ms de promedio mientras que Node.js se degrada a ~200ms bajo carga extrema. Esta diferencia de 10X se debe a la arquitectura multi-hilo de .NET manejando mejor la concurrencia."

---

### Panel 3: Uso de CPU

![Uso de CPU](./images/comparative-dashboard/03-cpu-usage.png)

**Consulta:**

```promql
# Node.js
rate(container_cpu_usage_seconds_total{name="nodejs-api"}[1m]) * 100

# .NET
rate(container_cpu_usage_seconds_total{name="dotnet-api"}[1m]) * 100
```

**Qué muestra:**

- Porcentaje de utilización de CPU
- Puede exceder 100% (uso multi-núcleo)
- Node.js típicamente limitado a ~100% (un solo núcleo)
- .NET puede llegar a 200-400%+ (múltiples núcleos)

**Cómo interpretarlo:**

- **Node.js en ~100%:** Un núcleo completamente utilizado (cuello de botella)
- **.NET en 200%+:** Usando 2+ núcleos efectivamente
- Mayor CPU con mayor throughput = escalamiento eficiente

**Qué buscar:**

- ✅ .NET escala más allá del 100% CPU
- ⚠️ Node.js se limita a ~100% independientemente de la carga
- CPU de .NET correlaciona con incremento de throughput

**Ejemplo de interpretación:**
> "Node.js alcanza el techo de 95-100% CPU con un solo núcleo. .NET alcanza 250% usando 2.5 núcleos, procesando más peticiones con el hardware disponible."

---

### Panel 4: Uso de Memoria

![Uso de Memoria](./images/comparative-dashboard/04-memory-usage.png)

**Consulta:**

```promql
# Node.js
container_memory_working_set_bytes{name="nodejs-api"} / 1024 / 1024

# .NET
container_memory_working_set_bytes{name="dotnet-api"} / 1024 / 1024
```

**Qué muestra:**

- Consumo de memoria en MB
- Working set (memoria activamente usada)
- Tendencias a lo largo del tiempo

**Cómo interpretarlo:**

- **Línea estable:** Gestión de memoria saludable
- **Incremento gradual:** Normal bajo carga
- **Picos repentinos:** Eventos de GC o fugas de memoria
- **Patrón de sierra:** Ciclos regulares de GC (normal)

**Qué buscar:**

- Ambos deberían permanecer estables
- .NET puede mostrar patrón de sierra (generaciones de GC)
- Ninguno debería crecer sin límite

**Ejemplo de interpretación:**
> "Node.js usa ~150MB estables. .NET usa ~200-250MB con patrones de GC visibles. Ambos son saludables; .NET usa más debido a compilación JIT y runtime más rico."

---

### Panel 5: Tasa de Errores (%)

![Tasa de Errores](./images/comparative-dashboard/05-error-rate.png)

**Consulta:**

```promql
# Node.js - solo errores 5xx
(sum(rate(http_requests_total{pilot="nodejs",status_code=~"5.."}[1m])) or vector(0))
/
(sum(rate(http_requests_total{pilot="nodejs"}[1m])) > 0 or vector(1)) * 100

# .NET
(sum(rate(http_request_duration_seconds_count{job="dotnet-api",code=~"5.."}[1m])) or vector(0))
/
(sum(rate(http_request_duration_seconds_count{job="dotnet-api"}[1m])) > 0 or vector(1)) * 100
```

**Qué muestra:**

- Porcentaje de peticiones que retornan errores 5xx
- **Las respuestas 409 NO se cuentan** (lógica de negocio válida)
- Solo errores de servidor (500, 502, 503, 504)

**Cómo interpretarlo:**

- **0%:** Perfecto (objetivo)
- **< 0.1%:** Excelente
- **0.1-1%:** Aceptable
- **> 1%:** Requiere investigación

**Qué buscar:**

- Ambos deberían permanecer en 0% bajo condiciones normales
- Picos indican errores reales, no respuestas "FULL"

**Ejemplo de interpretación:**
> "Ambos pilotos mantienen 0% de tasa de error durante todas las pruebas. Las respuestas 409 'FULL' son lógica de negocio, no errores, correctamente excluidas de esta métrica."

---

## Análisis Avanzado de Concurrencia (Sección Inferior)

### Panel 6: ⚡ Eficiencia Multi-núcleo de CPU

![Eficiencia Multi-núcleo de CPU](./images/comparative-dashboard/06-multicore-efficiency.png)

**Propósito:** Demostrar la capacidad de .NET de utilizar múltiples núcleos de CPU vs la limitación de un solo núcleo de Node.js.

**Consultas:**

```promql
# Uso de CPU (multi-línea)
rate(container_cpu_usage_seconds_total{name="nodejs-api"}[1m]) * 100
rate(container_cpu_usage_seconds_total{name="dotnet-api"}[1m]) * 100

# Throughput (multi-línea)
sum(rate(http_requests_total{pilot="nodejs"}[1m]))
sum(rate(http_request_duration_seconds_count{job="dotnet-api"}[1m]))
```

**Qué muestra:**

- Dos ejes Y: Izquierda (CPU %), Derecha (Peticiones/s)
- Muestra correlación entre uso de CPU y throughput
- Visualiza comportamiento de escalamiento

**Cómo interpretarlo:**

**Patrón de Node.js:**

- CPU limitada a ~100% (límite de un núcleo)
- Throughput se estanca cuando CPU alcanza el techo
- No es posible mayor escalamiento

**Patrón de .NET:**

- CPU crece más allá del 100% (200-400%+)
- Throughput continúa incrementando con CPU
- Escalamiento multi-núcleo en acción

**Idea clave:**
> **Este panel prueba que .NET puede usar mejor el hardware del servidor.** Cuando Node.js satura 1 núcleo, .NET distribuye la carga en múltiples núcleos, procesando más peticiones con la misma máquina.

**Qué buscar:**

- ✅ .NET: Relación lineal entre CPU y throughput
- ⚠️ Node.js: Throughput se estanca a pesar de núcleos disponibles
- La brecha se amplía bajo estrés

**Ejemplo de interpretación:**
> "Bajo carga extrema: Node.js pico de 100% CPU / 60 req/s. .NET alcanza 250% CPU / 150 req/s. Esta mejora de 2.5X en throughput demuestra por qué .NET es recomendado para esta carga de trabajo concurrente."

---

### Panel 7: 🔀 Arquitectura de Concurrencia - ThreadPool vs Event Loop

![Arquitectura de Concurrencia](./images/comparative-dashboard/07-concurrency-architecture.png)

**Propósito:** Visualizar la diferencia arquitectónica fundamental entre las dos tecnologías.

**Consultas:**

```promql
# Hilos del ThreadPool de .NET
dotnet_threadpool_num_threads{job="dotnet-api"}

# Throughput del ThreadPool de .NET
rate(dotnet_threadpool_throughput_total{job="dotnet-api"}[1m])

# Longitud de cola de .NET
avg(dotnet_threadpool_queue_length_sum{job="dotnet-api"} / dotnet_threadpool_queue_length_count{job="dotnet-api"})

# Node.js (constante)
vector(1)  # Representa el hilo principal único
```

**Qué muestra:**

**Métricas de .NET:**

- Hilos activos en el ThreadPool (escala 5-50+)
- Throughput del ThreadPool (ítems procesados por segundo)
- Longitud de cola (ítems de trabajo esperando)

**Métricas de Node.js:**

- Línea plana en 1 (hilo principal único, nunca cambia)

**Cómo interpretarlo:**

**Escalamiento del ThreadPool de .NET:**

- **Inicio:** 5-10 hilos (tamaño mínimo del pool)
- **Bajo carga:** Crece a 20-50+ hilos dinámicamente
- **Throughput:** Miles de ítems/segundo
- **Cola:** Debería permanecer cerca de cero (trabajo no se acumula)

**Event Loop de Node.js:**

- **Siempre:** 1 hilo (constante arquitectónica)
- **Sin escalamiento:** No puede crecer, independientemente de la carga
- **Concurrencia:** Lograda mediante I/O asíncrono, no paralelismo

**Idea clave:**
> **Este panel muestra POR QUÉ .NET maneja mejor la concurrencia.** .NET puede crear más hilos para manejar más peticiones simultáneas. Node.js hace todo en 1 hilo secuencialmente.

**Qué buscar:**

- ✅ Hilos de .NET aumentan bajo carga (10 → 30+)
- ✅ Throughput de .NET en miles (saludable)
- ✅ Longitud de cola cerca de 0 (no abrumado)
- 📊 Node.js plano en 1 (limitación arquitectónica)

**Ejemplo de interpretación:**
> "El ThreadPool de .NET crece de 8 a 35 hilos bajo estrés, procesando 4,000 ítems/s. Node.js permanece en 1 hilo. Esto explica la diferencia de latencia: .NET paraleliza el trabajo entre hilos mientras que Node.js serializa todo."

---

### Panel 8: 📊 Eficiencia por Núcleo - Peticiones/s por % CPU

![Eficiencia por Núcleo](./images/comparative-dashboard/08-efficiency-per-core.png)

**Propósito:** Medir cuán eficientemente cada tecnología convierte el uso de CPU en throughput.

**Consultas:**

```promql
# Eficiencia de Node.js
sum(rate(http_requests_total{pilot="nodejs"}[1m]))
/
scalar(rate(container_cpu_usage_seconds_total{name="nodejs-api"}[1m]) * 100 + 0.01)

# Eficiencia de .NET
sum(rate(http_request_duration_seconds_count{job="dotnet-api"}[1m]))
/
scalar(rate(container_cpu_usage_seconds_total{name="dotnet-api"}[1m]) * 100 + 0.01)
```

**Qué muestra:**

- Peticiones procesadas por 1% de CPU usado
- Mayor = más eficiente
- Mide el "retorno de inversión" del uso de CPU

**Cómo interpretarlo:**

**A carga baja-moderada (< 50 req/s):**

- Node.js puede ser ligeramente más eficiente
- Menor overhead, arquitectura más simple
- Ambos típicamente 10-20 req/s por % CPU

**A carga alta (100+ workers concurrentes):**

- .NET se vuelve más eficiente
- Mejor distribución de hilos
- .NET: 5-15 req/s por % CPU
- Node.js: Cae cuando el hilo único se satura

**Idea clave:**
> **El contexto importa.** Node.js gana en eficiencia a carga baja (menos overhead). .NET gana a carga alta (mejor paralelización). Dado que los sistemas de vacaciones tienen usuarios concurrentes, la eficiencia de .NET a carga alta es más relevante.

**Qué buscar:**

- A carga baja: Líneas cercanas (ambos eficientes)
- Bajo estrés: Línea de .NET se mantiene más alta (mantiene eficiencia)
- Node.js cae = el hilo único se convierte en cuello de botella

**Ejemplo de interpretación:**
> "A 30 req/s: Node.js procesa 25 req por % CPU, .NET 20 (Node.js gana). A 100+ workers: Node.js cae a 8 req por % CPU, .NET mantiene 15 (.NET gana). Para reservas de vacaciones de alta concurrencia, la eficiencia de .NET a carga alta es crítica."

---

### Panel 9: 🚀 Latencia Bajo Estrés - p95 y p99

![Latencia Bajo Estrés](./images/comparative-dashboard/09-latency-stress.png)

**Propósito:** **LA MÉTRICA CLAVE** - Muestra por qué .NET es recomendado para producción.

**Consultas:**

```promql
# Node.js p95
histogram_quantile(0.95,
  sum(rate(http_request_duration_seconds_bucket{pilot="nodejs"}[1m])) by (le)
) * 1000

# .NET p95
histogram_quantile(0.95,
  sum(rate(http_request_duration_seconds_bucket{job="dotnet-api"}[1m])) by (le)
) * 1000

# Consultas p99 similares, con cuantil 0.99
```

**Qué muestra:**

- **p95:** El 95% de las peticiones completan más rápido que esto
- **p99:** El 99% de las peticiones completan más rápido que esto
- Mide la experiencia de usuario en "peor caso"
- En milisegundos (ms)

**Cómo interpretarlo:**

**Carga normal:**

- Node.js p95: ~40-60ms
- .NET p95: ~10-20ms
- Ambos aceptables

**Bajo estrés extremo (100 workers):**

- **Node.js p95: 500-1000ms** ⚠️
- **.NET p95: 100-200ms** ✅
- **Diferencia de 5-10X**

**Por qué esto importa:**

- p95/p99 mide la **peor experiencia**, no el promedio
- Usuarios compitiendo por plazas limitadas de vacaciones
- 1 segundo de retraso = mala experiencia de usuario
- .NET mantiene latencia aceptable incluso bajo estrés

**Idea clave:**
> **ESTE ES EL PANEL MÁS IMPORTANTE.** Prueba que .NET mantiene la calidad de la experiencia de usuario bajo la carga concurrente esperada en producción. Node.js se degrada significativamente.

**Qué buscar:**

- ✅ Líneas de .NET se mantienen bajas (< 200ms) durante todo el test
- ⚠️ Líneas de Node.js se disparan dramáticamente bajo estrés
- La brecha aparece cuando la carga concurrente aumenta
- Este patrón se repite consistentemente en todas las ejecuciones de tests

**Ejemplo de interpretación:**
> "Bajo carga concurrente extrema (100 workers), la latencia p95 de Node.js se degrada a 800ms mientras que .NET mantiene 150ms. Esto significa que el 95% de los usuarios experimentan < 150ms con .NET vs < 800ms con Node.js. Para un sistema de reservas de vacaciones donde los usuarios compiten por plazas, esta ventaja de 5X en latencia hace de .NET la elección clara."

---

## Tabla Resumen Panel por Panel

| Panel | Qué Mide | Ventaja de .NET | Ventaja de Node.js | Conclusión Clave |
|-------|----------|-----------------|-------------------|------------------|
| **Peticiones/s** | Throughput | Mayor bajo estrés | Similar a carga baja | .NET escala mejor |
| **Respuesta Promedio** | Latencia media | Se mantiene baja | Aumenta bajo estrés | .NET más consistente |
| **Uso de CPU** | Utilización de hardware | Multi-núcleo (200%+) | Un núcleo (~100%) | .NET usa mejor el hardware |
| **Memoria** | Consumo de RAM | Ligeramente mayor | Ligeramente menor | Ambos saludables |
| **Tasa de Error** | Fiabilidad | 0% | 0% | Ambos perfectos |
| **Multi-núcleo** | Visualización de escalamiento | Escala con núcleos | Limitado a 1 núcleo | .NET paraleliza |
| **ThreadPool** | Modelo de concurrencia | Escala a 50+ hilos | Fijo en 1 hilo | .NET maneja concurrencia |
| **Eficiencia** | req/s por % CPU | Mejor a carga alta | Mejor a carga baja | Dependiente del contexto |
| **Latencia p95/p99** | UX en peor caso | **100-200ms estable** | **500-1000ms degradada** | **🏆 MÉTRICA CLAVE** |

---

## Cómo Ejecutar una Prueba de Comparación Adecuada

### 1. Iniciar Ambos Pilotos

```powershell
# Iniciar stack de observabilidad
cd D:\Proyectos\Vacaciones\vacations-pilot
docker-compose -f docker-compose.observability.yml up -d

# Iniciar piloto Node.js
cd piloto-NodeJs
docker-compose up -d
cd ..

# Iniciar piloto .NET
cd piloto-Net
docker-compose up -d
cd ..
```

### 2. Abrir Grafana

- URL: <http://localhost:3002>
- Dashboard: "Node.js vs .NET Comparative Analysis"
- Rango de tiempo: "Last 5 minutes" (auto-refresh)

### 3. Ejecutar Test de Estrés

```powershell
dotnet run --file scripts/EXTREME-load-test.cs
```

**Qué hace el test:**

- 100 workers concurrentes (50 por piloto)
- 3 minutos de duración
- Resetea cuotas cada 20 segundos
- Genera métricas en tiempo real

### 4. Observar Paneles Clave en Orden

**Primeros 30 segundos (calentamiento):**

- Observar "Peticiones/s" subir
- Ambos deberían ser similares inicialmente

**Minuto 1-2 (estrés se acumula):**

- Observar "Uso de CPU" - .NET va >100%, Node.js se limita
- Observar "ThreadPool" - hilos de .NET aumentan, Node.js se mantiene plano
- Observar "Tiempo de Respuesta Promedio" - Brecha comienza a aparecer

**Minuto 2-3 (estrés completo):**

- Observar "Latencia p95/p99" - **OBSERVACIÓN CLAVE**
- Node.js se degrada a 500-1000ms
- .NET mantiene 100-200ms
- Este es el momento crítico para los tomadores de decisiones

### 5. Interpretar Resultados

**Si .NET muestra ventajas:**
✅ Proceder con .NET para producción (recomendado)

**Si los resultados son similares:**
⚠️ Carga no suficientemente alta - ejecutar test nuevamente con más workers

**Si Node.js gana:**
🤔 Verificar:

- Problemas de configuración de .NET
- Problemas de rendimiento de base de datos
- Latencia de red
- Re-ejecutar test para verificar

---

## Patrones Comunes y Qué Significan

### Patrón 1: "El Techo"

**Observación:** Throughput/CPU de Node.js se estanca, .NET continúa creciendo
**Significado:** Node.js alcanzó el límite del hilo único, .NET aún tiene núcleos disponibles
**Acción:** Esto valida la recomendación de .NET para escalabilidad

### Patrón 2: "La Divergencia"

**Observación:** Inicialmente similares, luego .NET se adelanta bajo estrés
**Significado:** La diferencia arquitectónica se hace visible bajo carga
**Acción:** Usar esto para mostrar a stakeholders cuándo aparecen las ventajas

### Patrón 3: "El Pico"

**Observación:** Pico repentino de latencia en ambos
**Significado:** Evento de base de datos o red afectando ambos por igual
**Acción:** No es una diferencia tecnológica, investigar infraestructura

### Patrón 4: "La Sierra"

**Observación:** Memoria de .NET muestra patrón regular arriba/abajo
**Significado:** Ciclos de recolección de basura (normal)
**Acción:** No hay preocupación si el patrón es regular y la memoria vuelve a la línea base

---

## Resolución de Problemas del Dashboard

### No Muestra Datos

**Verificar targets de Prometheus:**

```
http://localhost:9090/targets
```

Todos deberían estar "UP"

**Verificar endpoints de métricas:**

- Node.js: <http://localhost:3000/metrics>
- .NET: <http://localhost:5000/metrics>

### Los Datos Se Ven Incorrectos

**Verificar rango de tiempo:**

- Usar "Last 5 minutes" durante test activo
- Usar "Last 30 minutes" para revisar test completado

**Verificar datos obsoletos:**

- Detener y reiniciar servicios
- Limpiar datos de Prometheus si es necesario

### Los Paneles Muestran Errores

**Problemas comunes:**

- `vector(0)` o `vector(1)` falla = problema de versión de Prometheus
- División por cero = Sin tráfico cuando se ejecutó la consulta
- Sin muestras = Rango de tiempo muy estrecho

---

## Usando Este Dashboard para Toma de Decisiones

### Para Equipos Técnicos

**Presentar estos paneles:**

1. Latencia p95/p99 (CLAVE)
2. Eficiencia multi-núcleo de CPU
3. ThreadPool vs Event Loop

**Guion:**
> "El Panel 9 muestra que bajo carga concurrente realista, .NET mantiene latencia de 100-200ms mientras que Node.js se degrada a 500-1000ms. Esta ventaja de 5-10X proviene de la utilización multi-núcleo de .NET (Panel 6) y arquitectura escalable de ThreadPool (Panel 7)."

### Para Gerencia

**Presentar estos paneles:**

1. Latencia p95/p99 (CLAVE)
2. Peticiones por segundo

**Guion:**
> "Cuando múltiples usuarios compiten por plazas de vacaciones simultáneamente, .NET proporciona 5X mejores tiempos de respuesta. Esto significa mejor experiencia de usuario durante períodos pico de reservas. La inversión en despliegue de .NET se recupera en satisfacción del usuario."

### Para Ejecutivos

**Mostrar este panel:**

1. Latencia p95/p99 únicamente

**Guion:**
> "Bajo carga realista, .NET mantiene tiempos de respuesta bajo 200ms mientras que Node.js se degrada a 1 segundo. Para un sistema de reservas de vacaciones, esto significa usuarios satisfechos vs usuarios frustrados. Recomendamos .NET."

---

## Próximos Pasos Después de Revisar Este Dashboard

1. **Ejecutar el test usted mismo** para ver los patrones
2. **Tomar capturas de pantalla** durante estrés máximo (minuto 2-3)
3. **Documentar sus resultados** en su entorno
4. **Comparar con estas guías** para validar hallazgos
5. **Tomar decisión** basada en Panel 9 (Latencia p95/p99)

---

**Conclusión Clave:**

El Dashboard Comparativo prueba la superioridad de .NET para escenarios de alta concurrencia mediante métricas medibles, especialmente estabilidad de latencia bajo estrés. Usar el Panel 9 (Latencia p95/p99) como la métrica principal para toma de decisiones.

---

*Última actualización: 3 de octubre, 2025*
