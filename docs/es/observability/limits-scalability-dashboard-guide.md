# Panel de Límites y Escalabilidad - Guía Completa

**Propósito del Panel:** Analizar el comportamiento del sistema bajo diferentes niveles de carga para ayudar en la planificación de capacidad e identificar límites de escalabilidad.

**Acceso:** http://localhost:3001 / http://localhost:3002 → "Limits and Scalability Analysis"

**Uso Recomendado:** Durante pruebas de carga y ejercicios de planificación de capacidad.

---

## Descripción General del Panel

Este panel te ayuda a **entender los límites de tu sistema** antes de alcanzarlos en producción. Úsalo durante las pruebas de carga para identificar cuellos de botella, planificar capacidad y validar que tu sistema puede manejar las cargas pico esperadas.

### Cuándo Usar Este Panel

- **Planificación de capacidad** - ¿Cuánto tráfico podemos manejar?
- **Análisis de pruebas de carga** - ¿Dónde están los cuellos de botella?
- **Decisiones de escalamiento** - ¿Necesitamos más recursos?
- **Pruebas de rendimiento** - ¿Está funcionando nuestra optimización?
- **Validación pre-producción** - ¿Listos para lanzamiento?

---

## Documentación de Paneles

### Panel 1: Rendimiento vs Concurrencia

![Performance vs Concurrency](./images/limits-scalability/01-performance-concurrency.png)

**Propósito:** Muestra cómo cambian el throughput y la latencia a medida que aumenta la carga concurrente.

**Consultas:**
```promql
# Throughput
sum(rate(http_requests_total{pilot="nodejs"}[1m]))

# Latency p95
histogram_quantile(0.95, sum(rate(http_request_duration_seconds_bucket[1m])) by (le)) * 1000
```

**Lo que muestra:**
- Dos ejes Y: Throughput (izquierda), Latencia (derecha)
- A medida que aumenta la carga, observa ambas métricas

**Cómo interpretar:**

**Escalamiento saludable:**
- El throughput aumenta linealmente con la carga
- La latencia se mantiene relativamente plana
- Esto significa que el sistema escala bien

**Alcanzando límites:**
- El throughput se estanca (no puede subir más)
- La latencia comienza a subir exponencialmente
- Este es tu techo de capacidad

**Qué buscar:**
- ✅ Node.js: Lineal hasta ~60-80 req/s
- ✅ .NET: Lineal hasta ~100-150 req/s
- ⚠️ ¿Dónde se estanca cada pilot?
- ⚠️ ¿En qué punto la latencia se dispara?

**Ejemplo de interpretación:**
> "Node.js mantiene throughput lineal hasta 70 req/s, luego se estanca. La latencia salta de 50ms a 500ms. Este es el límite de un solo hilo. .NET continúa escalando hasta 120 req/s antes de estancarse, la latencia se mantiene bajo 200ms."

**Valor de negocio:**
> "Podemos manejar con seguridad 60 usuarios concurrentes con Node.js o 100 con .NET antes de que el rendimiento se degrade."

---

### Panel 2: Utilización de CPU y Memoria Bajo Carga

![CPU Memory Load](./images/limits-scalability/02-cpu-memory-load.png)

**Propósito:** Rastrear el consumo de recursos a medida que aumenta la carga para identificar cuellos de botella de recursos.

**Consultas:**
```promql
# CPU
rate(container_cpu_usage_seconds_total{name=~".*-api"}[1m]) * 100

# Memory
container_memory_working_set_bytes{name=~".*-api"} / 1024 / 1024
```

**Lo que muestra:**
- Porcentaje de CPU (puede exceder 100%)
- Memoria en MB
- Ambas métricas a lo largo del tiempo

**Cómo interpretar:**

**Patrones de CPU:**
- Node.js alcanza máximo de ~100% (un solo núcleo)
- .NET puede alcanzar 200-400% (múltiples núcleos)
- CPU alto con bajo throughput = ineficiencia

**Patrones de memoria:**
- Aumento gradual = normal
- Picos repentinos = GC o fuga de memoria
- Crecimiento constante = fuga de memoria

**Qué buscar:**
- ✅ CPU escala con throughput
- ✅ Memoria estable o dientes de sierra (GC)
- ⚠️ CPU al máximo pero bajo throughput = cuello de botella en otra parte
- ⚠️ Memoria creciendo constantemente = fuga

**Ejemplo de interpretación:**
> "CPU: Node.js en techo de 95%, .NET en 220% usando 2.2 núcleos. Memoria: Node.js estable en 150MB, .NET 200-250MB con ciclos de GC visibles. Ambos saludables - .NET usa más CPU para lograr mayor throughput."

**Decisión de capacidad:**
> "Node.js necesita más instancias (escalamiento horizontal). .NET puede usar máquina más grande (escalamiento vertical)."

---

### Panel 3: Carga de Base de Datos - Consultas por Segundo

![Database Load](./images/limits-scalability/03-database-load.png)

**Propósito:** Identificar si la base de datos se convierte en cuello de botella antes que la aplicación.

**Consultas:**
```promql
rate(mysql_global_status_queries[1m])
rate(pg_stat_database_tup_fetched[1m])
```

**Lo que muestra:**
- Consultas de base de datos por segundo
- Métricas separadas para MySQL y PostgreSQL
- Se correlaciona con el throughput de la API

**Cómo interpretar:**

**Proporción normal:**
- 1 petición de API = 5-10 consultas de BD (con bloqueo pesimista)
- Crecimiento lineal con tráfico de API

**Patrones problemáticos:**
- 1 petición de API = 50+ consultas = problema N+1
- Las consultas de BD se estancan mientras el tráfico de API crece = cuello de botella de BD
- Acumulación de consultas lentas = índices faltantes

**Qué buscar:**
- ✅ Crecimiento lineal con tráfico de API
- ✅ Consultas/segundo coincide con proporción esperada
- ⚠️ Estancamiento = límite de capacidad de base de datos
- ⚠️ Consultas excesivas = código ineficiente

**Ejemplo de interpretación:**
> "A 50 API req/s: MySQL maneja 300 consultas/s, PostgreSQL 250 consultas/s. Proporción de 6:1 y 5:1 respectivamente. Ambas bases de datos escalando linealmente. No se detectó cuello de botella."

**Cuándo preocuparse:**
> "Si consultas/s se estanca mientras el tráfico de API aún tiene margen, la base de datos es el cuello de botella. Considera ajuste de pool de conexiones, optimización de consultas o réplicas de lectura."

---

### Panel 4: Distribución de Tiempo de Respuesta (Mapa de Calor)

![Response Time Heatmap](./images/limits-scalability/04-response-heatmap.png)

**Propósito:** Visualizar la distribución de latencia a lo largo del tiempo para identificar patrones y valores atípicos.

**Consulta:**
```promql
sum(rate(http_request_duration_seconds_bucket[1m])) by (le)
```

**Lo que muestra:**
- Mapa de calor: Tiempo (X), Rangos de latencia (Y), Intensidad (Color)
- Colores cálidos = más peticiones en ese rango de latencia
- Muestra cambio de distribución a lo largo del tiempo

**Cómo interpretar:**

**Patrón bueno:**
- Agrupación estrecha en baja latencia (< 100ms)
- Consistente a lo largo del tiempo
- Sin bandas atípicas

**Patrones problemáticos:**
- Bandas verticales = ralentizaciones periódicas
- Deriva hacia arriba = rendimiento degradándose
- Múltiples agrupaciones = bimodal (peticiones rápidas y lentas)

**Qué buscar:**
- ✅ Banda horizontal estrecha (consistente)
- ⚠️ Banda se ensancha bajo carga (varianza)
- ⚠️ Bandas atípicas (algunas peticiones muy lentas)
- ⚠️ Tendencia ascendente (volviéndose más lento)

**Ejemplo de interpretación:**
> "Primer minuto: agrupación estrecha en 20-40ms. Bajo estrés (minutos 2-3): banda de Node.js se extiende a 100-500ms. Banda de .NET se ensancha ligeramente a 50-150ms. Prueba visual de la mejor estabilidad de .NET."

---

### Panel 5: Eventos de Recolección de Basura

![GC Events](./images/limits-scalability/05-gc-events.png)

**Propósito:** Monitorear frecuencia de GC e impacto en el rendimiento (principalmente para .NET).

**Consultas:**
```promql
# .NET GC counts
rate(dotnet_gc_collection_count_total[1m])

# .NET GC pause time
rate(dotnet_gc_pause_duration_seconds[1m])
```

**Lo que muestra:**
- Eventos de GC por segundo (por generación)
- Tiempo empleado en GC (tiempo de pausa)
- Colecciones Gen0/Gen1/Gen2

**Cómo interpretar:**

**GC normal de .NET:**
- Gen0: Frecuente (cada pocos segundos)
- Gen1: Ocasional (cada pocos minutos)
- Gen2: Raro (cada varios minutos)
- Bajo tiempo de pausa (< 10ms)

**Patrones problemáticos:**
- Colecciones Gen2 excesivas = presión de memoria
- Alto tiempo de pausa = GC impactando el rendimiento
- Crecimiento constante = fuga de memoria

**Qué buscar:**
- ✅ Principalmente colecciones Gen0/Gen1
- ✅ Gen2 raro y breve
- ✅ Tiempo de pausa < 10ms
- ⚠️ Gen2 frecuente = problemas de heap
- ⚠️ Pausas largas = cuello de botella de GC

**Ejemplo de interpretación:**
> ".NET: Gen0 cada 2-3 segundos (normal), Gen1 cada 30 segundos, Gen2 cada 5 minutos. Tiempo de pausa promediando 5ms. Comportamiento de GC saludable - sin presión de memoria."

---

### Panel 6: Saturación de Red

![Network Saturation](./images/limits-scalability/06-network-saturation.png)

**Propósito:** Detectar si la red se convierte en cuello de botella (raro pero posible).

**Consultas:**
```promql
rate(container_network_receive_bytes_total[1m]) / 1024 / 1024
rate(container_network_transmit_bytes_total[1m]) / 1024 / 1024
```

**Lo que muestra:**
- Throughput de red en MB/s
- Tráfico entrante y saliente
- Por contenedor

**Cómo interpretar:**

**Niveles normales:**
- < 10 MB/s para tráfico típico de API
- Recepción ≈ Transmisión (peticiones y respuestas)

**Indicadores de problemas:**
- Estancamiento en límite de red (1 Gbps = 125 MB/s)
- Asimétrico (una dirección mucho mayor)
- Caídas/errores

**Qué buscar:**
- ✅ Tráfico escala con tasa de peticiones
- ✅ Muy por debajo de la capacidad de red
- ⚠️ Se estanca en límite de interfaz
- ⚠️ Gran disparidad entre RX/TX

**Ejemplo de interpretación:**
> "Red pico: 8 MB/s durante prueba de carga extrema. Muy por debajo del límite de interfaz de 1 Gbps (125 MB/s). La red no es un cuello de botella. CPU/threading es el factor limitante."

---

### Panel 7: Reserva de Capacidad Operacional

![Capacity Reserve](./images/limits-scalability/07-capacity-reserve.png)

**Propósito:** Calcular margen antes de alcanzar límites de recursos.

**Consultas:**
```promql
# CPU headroom
100 - (rate(container_cpu_usage_seconds_total[1m]) * 100)

# Memory headroom
(container_spec_memory_limit_bytes - container_memory_working_set_bytes) / 1024 / 1024

# Connection pool available
max_connections - current_connections
```

**Lo que muestra:**
- Capacidad restante antes de saturación
- Múltiples dimensiones de recursos
- Cuánto margen tienes

**Cómo interpretar:**

**Reservas saludables:**
- CPU: > 30% disponible
- Memoria: > 512 MB disponible
- Conexiones: > 20% disponible

**Reservas bajas:**
- CPU: < 10% disponible = cerca de capacidad
- Memoria: < 100 MB disponible = riesgo de OOM
- Conexiones: < 5 disponibles = riesgo de agotamiento

**Qué buscar:**
- ✅ Todas las reservas > 20%
- ⚠️ Cualquier reserva < 10% = acción necesaria
- ⚠️ Tendiendo hacia cero = escalar

**Ejemplo de interpretación:**
> "Bajo carga pico: Node.js margen de CPU 5% (necesita escalamiento), margen de memoria 60% (suficiente). .NET margen de CPU 40% (espacio para crecer), margen de memoria 30% (aceptable). Node.js en capacidad, .NET puede manejar más."

**Decisión de capacidad:**
> "Desplegar 2 instancias más de Node.js para restaurar margen de CPU a 50%."

---

### Panel 8: Proyección de Escalabilidad

![Scalability Forecast](./images/limits-scalability/08-scalability-forecast.png)

**Propósito:** Predecir en qué nivel de tráfico alcanzarás los límites.

**Enfoque:**
- Grafica throughput actual vs uso de recursos
- Extrapola a límites de recursos
- Muestra capacidad máxima proyectada

**Consultas:**
```promql
# Current throughput
sum(rate(http_requests_total[1m]))

# Resource usage trend
predict_linear(cpu_usage[1h], 3600)  # Predicts 1 hour ahead
```

**Lo que muestra:**
- Proyección lineal de tendencias actuales
- Punto de ruptura estimado
- Tiempo/tráfico hasta límites

**Cómo interpretar:**

**Zona segura:**
- Uso actual < 50% del límite proyectado
- Horas/días antes de alcanzar capacidad

**Zona de advertencia:**
- Uso actual 50-80% del límite proyectado
- Planificación necesaria

**Zona crítica:**
- Uso actual > 80% del límite proyectado
- Acción inmediata requerida

**Qué buscar:**
- ✅ Mucho margen (< 50% del límite)
- ⚠️ Aproximándose a límites (> 70%)
- ⚠️ Crecimiento no lineal = problema de escalamiento exponencial

**Ejemplo de interpretación:**
> "Actual: 50 req/s, CPU al 60%. Proyección lineal: alcanzará 100% CPU a 85 req/s. Margen seguro: 35 req/s. Si el tráfico crece 20%/mes, tenemos 6 meses antes de necesitar escalar."

---

## Usando Este Panel para Planificación de Capacidad

### Paso 1: Establecer Línea Base del Rendimiento Actual

Ejecutar carga moderada (50% del pico esperado):
- Anotar throughput logrado
- Anotar utilización de recursos
- Anotar percentiles de latencia

**Métricas de línea base:**
- Throughput: 40 req/s
- CPU: 45%
- Memoria: 200 MB
- Latencia p95: 60ms

### Paso 2: Prueba de Estrés para Encontrar Límites

Aumentar gradualmente la carga hasta que el rendimiento se degrade:
- Observar panel de Rendimiento vs Concurrencia
- Identificar dónde se estanca el throughput
- Anotar cuándo se dispara la latencia

**Métricas de límite:**
- Throughput máximo: 70 req/s (Node.js), 120 req/s (.NET)
- CPU en límite: 95% (Node.js), 80% (.NET)
- Latencia en límite: 500ms (Node.js), 200ms (.NET)

### Paso 3: Calcular Margen de Seguridad

Estándar de la industria: Planificar para 2X la carga pico esperada

**Cálculo de ejemplo:**
- Pico esperado: 50 req/s
- Capacidad objetivo: 100 req/s (2X seguridad)
- Límite Node.js: 70 req/s ❌ (insuficiente)
- Límite .NET: 120 req/s ✅ (adecuado)

**Decisión:** Usar .NET, o desplegar 2 instancias de Node.js

### Paso 4: Monitorear Reservas

Usar panel de Reserva de Capacidad para rastrear margen:
- Establecer alertas en < 30% de reserva
- Revisar semanalmente durante períodos de crecimiento

**Umbrales de alerta:**
- Advertencia: < 30% de reserva
- Crítico: < 15% de reserva
- Emergencia: < 5% de reserva

### Paso 5: Planificar Disparadores de Escalamiento

**Escalamiento horizontal (agregar instancias):**
- Disparador: CPU > 70% sostenido por 5 minutos
- Acción: Agregar 1 instancia
- Resultado: Distribuir carga, restaurar reserva

**Escalamiento vertical (máquina más grande):**
- Disparador: Memoria > 80% sostenida
- Acción: Aumentar límite de memoria
- Resultado: Más margen antes de OOM

---

## Cuellos de Botella Comunes y Cómo Identificarlos

### Cuello de Botella de CPU
**Síntomas:**
- CPU al 95-100%
- Throughput estancado
- Latencia subiendo

**Visto en:** Panel de CPU y Memoria
**Solución:** Escalar horizontalmente (Node.js) o verticalmente (.NET)

### Cuello de Botella de Base de Datos
**Síntomas:**
- Consultas de BD se estancan
- CPU de API tiene margen
- Pool de conexiones agotado

**Visto en:** Panel de Carga de Base de Datos
**Solución:** Optimizar consultas, agregar índices, ajuste de pool de conexiones

### Cuello de Botella de Memoria
**Síntomas:**
- Memoria > 90%
- GC Gen2 frecuente
- Errores OOM en logs

**Visto en:** Panel de Eventos de GC
**Solución:** Corregir fugas de memoria, aumentar tamaño de heap, optimizar asignaciones

### Cuello de Botella de Un Solo Hilo (Node.js)
**Síntomas:**
- CPU atascada en ~100%
- No puede escalar más allá de 1 núcleo
- Latencia se degrada bajo carga

**Visto en:** Panel de Rendimiento vs Concurrencia
**Solución:** Usar .NET (multi-hilo) o desplegar múltiples instancias de Node.js

---

## Integración con Pruebas de Carga

### Antes de la Prueba de Carga

1. Anotar métricas de línea base (sistema inactivo)
2. Establecer rango de tiempo en "Últimos 30 minutos"
3. Habilitar auto-actualización (30s)

### Durante la Prueba de Carga

**Observar estos paneles en orden:**
1. Rendimiento vs Concurrencia (indicador principal)
2. CPU y Memoria (saturación de recursos)
3. Carga de Base de Datos (cuello de botella secundario)
4. Mapa de Calor de Tiempo de Respuesta (experiencia del usuario)

**Tomar capturas de pantalla en:**
- 25% carga pico
- 50% carga pico
- 75% carga pico
- 100% carga pico
- 150% carga pico (estrés)

### Después de la Prueba de Carga

1. Identificar dónde se estancó el throughput
2. Calcular capacidad máxima segura (70% del estancamiento)
3. Determinar escalamiento necesario para crecimiento esperado
4. Documentar hallazgos para planificación de capacidad

---

## Resolución de Problemas con Este Panel

### Problema: El rendimiento se degrada bajo carga

**Pasos de investigación:**
1. Revisar Rendimiento vs Concurrencia
   - ¿Dónde se dispara la latencia?
2. Revisar CPU y Memoria
   - ¿Qué recurso está saturado?
3. Revisar Carga de Base de Datos
   - ¿Es la BD el cuello de botella?
4. Revisar Mapa de Calor de Tiempo de Respuesta
   - ¿Todas las peticiones son lentas o solo algunas?

### Problema: No se puede alcanzar el throughput esperado

**Pasos de investigación:**
1. Revisar utilización de CPU
   - ¿CPU al máximo?
2. Revisar cantidad de nodos
   - ¿Corriendo suficientes instancias?
3. Revisar rendimiento de base de datos
   - ¿Consultas suficientemente rápidas?
4. Revisar red
   - ¿Alguna saturación?

### Problema: Rendimiento inconsistente

**Pasos de investigación:**
1. Revisar Mapa de Calor de Tiempo de Respuesta
   - ¿Múltiples agrupaciones? (bimodal)
2. Revisar Eventos de GC
   - ¿Pausas de GC causando picos?
3. Revisar Carga de Base de Datos
   - ¿Consultas lentas intermitentemente?
4. Revisar Reserva de Capacidad
   - ¿Contención de recursos?

---

## Conclusiones Clave

### Para Node.js
- **Límite:** ~70 req/s por instancia (un solo núcleo)
- **Escalamiento:** Horizontal (más instancias)
- **Cuello de botella:** CPU (un solo hilo)
- **Recomendación:** Bueno para <50 req/s sostenido

### Para .NET
- **Límite:** ~120 req/s por instancia (múltiples núcleos)
- **Escalamiento:** Vertical u horizontal
- **Cuello de botella:** Ninguno hasta carga alta
- **Recomendación:** Mejor para alta concurrencia

### Sabiduría General
> "Prueba de carga hasta que algo se rompa, luego planifica operar al 50% de ese límite."

> "Si un recurso está al 80%, estás a un pico de tráfico de una caída."

> "La escalabilidad no se trata de manejar la carga pico - se trata de manejar 2X la carga pico cómodamente."

---

*Última actualización: 3 de octubre, 2025*
