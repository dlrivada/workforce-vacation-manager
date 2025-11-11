# Arquitectura de Observabilidad - Sistema de Gestión de Vacaciones

## Visión General

La arquitectura de observabilidad del sistema de gestión de vacaciones está diseñada para proporcionar visibilidad completa del rendimiento, disponibilidad y comportamiento del sistema. Esta documentación describe los componentes clave, su configuración y cómo trabajan juntos para crear una solución de monitoreo integrada.

Nota sobre evidencia en tiempo de ejecución de los pilotos:

- La API .NET registra al inicio el número de procesadores y los valores mínimos/máximos del ThreadPool. Estos logs son marcadores útiles para verificar paralelismo real en proceso en hosts multi-core.
- La API Node.js se apoya en el event loop; el uso de CPU suele concentrarse en un solo núcleo salvo que se ejecuten múltiples procesos o worker threads.

## Componentes

La solución de observabilidad consiste en varios componentes interconectados:

### Prometheus

**Propósito**: Sistema de monitoreo y alertas que recolecta métricas de servicios instrumentados.

**Ubicación**: `observability/prometheus/`

**Características Clave**:

- Recolección de métricas vía HTTP en formato estándar
- Almacenamiento de series temporales
- Motor de consultas PromQL para análisis de datos
- Alertas configurables basadas en condiciones de métricas

### Grafana

**Propósito**: Plataforma de visualización para métricas que proporciona dashboards interactivos.

**Ubicación**: `observability/grafana/`

**Características Clave**:

- Dashboards personalizables
- Soporte para múltiples fuentes de datos (Prometheus, Loki)
- Anotaciones para correlacionar eventos con métricas
- Sistema de alertas visual

### Loki

**Propósito**: Sistema de agregación de logs que habilita búsqueda y visualización de logs de todos los servicios.

**Ubicación**: `observability/loki/`

**Características Clave**:

- Almacenamiento eficiente de logs
- Etiquetado tipo Prometheus para consultas estructuradas
- Integración con Grafana para visualización

### Promtail

**Propósito**: Agente que recolecta logs de servicios y los envía a Loki.

**Ubicación**: `observability/promtail/`

**Características Clave**:

- Descubrimiento automático de archivos de log
- Etiquetado basado en fuente y contenido
- Seguimiento de archivos rotados

## Flujo de Datos

1. **Recolección de Métricas**:
   - Los servicios exponen endpoints `/metrics` con datos en formato Prometheus
   - Prometheus recolecta a intervalos regulares (configurado en `prometheus.yml`)
   - Las métricas se almacenan en base de datos de series temporales

2. **Recolección de Logs**:
   - Los servicios generan logs en formato estructurado (JSON)
   - Promtail vigila archivos de log y envía entradas a Loki
   - Loki indexa y almacena logs con sus etiquetas

3. **Visualización**:
   - Grafana consulta Prometheus y Loki para datos
   - Los dashboards transforman datos crudos en visualizaciones útiles
   - Los usuarios acceden a Grafana para análisis y monitoreo

## Instrumentación

Los servicios están instrumentados para generar métricas relevantes:

### API (Node.js)

- Usa bibliotecas `prom-client` y `express-prom-bundle`
- Métricas HTTP automáticas (contadores, histogramas)
- Métricas personalizadas para lógica de negocio

### Frontend (React)

- Envía métricas de experiencia de usuario a través de API
- Captura errores del lado del cliente

### Base de Datos

- Exportador MySQL para Prometheus recolecta métricas del servidor de base de datos

## Configuración

### Prometheus

El archivo `prometheus.yml` define:

- Intervalo de recolección: 15s
- Endpoints objetivo a monitorear
- Reglas de alertas

### Grafana

Preconfigurado con:

- Conexiones de fuentes de datos (Prometheus, Loki)
- Dashboards provisionados
- Configuraciones de autenticación

### Loki

Configurado para:

- Políticas de retención de logs
- Optimización de índices
- Reglas de extracción de etiquetas

## Dashboards Disponibles

### Dashboard de Salud Operacional

**Propósito**: Monitoreo diario del sistema enfocado en disponibilidad, errores y métricas de rendimiento críticas.

**Paneles Clave**:

- Estado del servicio
- Estado de base de datos
- Errores por minuto
- Conexiones MySQL activas
- Tráfico de API
- Distribución de códigos de estado HTTP
- Tiempos de respuesta
- Uso de CPU
- Slots de vacaciones disponibles
- Comandos MySQL por segundo

**Casos de Uso**:

- Monitoreo de operaciones diarias
- Detección rápida de incidentes
- Verificación de cumplimiento de SLA

### Dashboard de Límites y Escalabilidad

**Propósito**: Analiza el comportamiento del sistema bajo diferentes niveles de carga para ayudar en planificación de capacidad.

**Paneles Clave**:

- Rendimiento vs concurrencia
- Utilización de CPU y memoria
- Carga de base de datos
- Distribución de tiempo de respuesta
- Eventos de recolección de basura
- Saturación de red
- Capacidad operacional
- Pronóstico de escalabilidad

**Casos de Uso**:

- Planificación de capacidad
- Análisis de pruebas de carga
- Identificación de cuellos de botella de rendimiento
- Evaluación de escalabilidad

### Dashboard Comparativo: Node.js vs .NET

**Propósito**: Compara rendimiento entre implementaciones de API Node.js y .NET para soportar decisiones informadas de selección tecnológica.

**Paneles Clave**:

**Métricas Básicas de Rendimiento**:

- Solicitudes por segundo
- Tiempo de respuesta (promedio, p95, p99)
- Uso de CPU
- Consumo de memoria
- Tasa de error (solo 5xx, respuestas 409 son lógica de negocio válida)
- Distribución de solicitudes día vs semana
- Tiempo de inicio
- Memoria por solicitud
- CPU por solicitud
- Consultas de base de datos

**Análisis Avanzado de Concurrencia** (Añadido después de pruebas de estrés):

- ⚡ **Eficiencia de CPU Multi-core**: .NET puede utilizar múltiples cores simultáneamente (>100% CPU posible), Node.js está limitado a ~1 core. Bajo carga alta, .NET escala mejor usando el hardware disponible.
- 🔀 **Arquitectura de Concurrencia - ThreadPool vs Event Loop**: .NET usa un ThreadPool escalable con múltiples threads (ventaja en escenarios CPU-bound y alta concurrencia). Node.js usa un event loop single-threaded (excelente para tareas I/O-bound). Cada uno brilla en su contexto.
- 📊 **Eficiencia por Core - Requests/s por % CPU**: Con carga baja-moderada, Node.js puede ser más eficiente (bajo overhead). Con carga alta, .NET aprovecha mejor múltiples cores. El contexto determina el ganador.
- 🚀 **Latencia bajo Estrés - p95 y p99**: **VENTAJA CLAVE DE .NET** - Bajo carga alta, .NET mantiene latencias estables (~100-200ms) mientras Node.js puede degradarse significativamente (~500-1000ms). El ThreadPool de .NET distribuye la carga eficientemente.

**Script de Prueba**: `dotnet run --file scripts/EXTREME-load-test.cs` (100 workers, 3 minutos)

Marcadores de logs de inicio a buscar (en .NET):

- "Processor count:" N
- "ThreadPool Min (Worker/IO): X/Y"
- "ThreadPool Max (Worker/IO): X/Y"

**Recomendación Tecnológica**:
**✅ Se recomienda .NET** para este sistema de gestión de vacaciones debido a:

1. **Estabilidad superior de latencia bajo estrés** - Crítico para aplicaciones de negocio con usuarios concurrentes
2. **Mejor utilización de múltiples cores** - Uso más eficiente del hardware de servidores modernos
3. **Arquitectura ThreadPool escalable** - Maneja picos de concurrencia con gracia
4. **Eficiencia similar en cargas moderadas** - Sin desventaja en operaciones normales

Node.js permanece competitivo para cargas de trabajo I/O-bound con tráfico moderado, pero las ventajas de .NET se hacen evidentes bajo condiciones de producción realistas con múltiples usuarios concurrentes.

**Casos de Uso**:

- Toma de decisiones tecnológicas (⭐ Caso de uso principal)
- Comparación de rendimiento bajo estrés
- Optimización de recursos y planificación de capacidad
- Planificación de migración y análisis de ROI

### Dashboard de Viabilidad del Sistema

**Propósito**: Evalúa la viabilidad general del sistema desde perspectivas técnicas y de negocio.

**Paneles Clave**:

- Requisitos funcionales validados
- Solicitudes por tipo
- Disponibilidad del sistema
- Utilización de vacaciones
- Tiempos de respuesta por operación
- Tasa de error
- Porcentaje de ocupación de slots
- Rendimiento del modelo de negocio

**Casos de Uso**:

- Evaluación de preparación para producción
- Validación de requisitos de negocio
- Soporte a decisiones estratégicas
- Reportes a stakeholders

## Información de Acceso

| Herramienta | Piloto Node.js | Piloto .NET | Puerto |
|-------------|----------------|-------------|--------|
| **API** | <http://localhost:3000> | <http://localhost:5000> | 3000/5000 |
| **Frontend** | <http://localhost:5173> | <http://localhost:5174> | 5173/5174 |
| **Grafana** | <http://localhost:3001> | <http://localhost:3002> | 3001/3002 |
| **Jaeger** | <http://localhost:16686> | <http://localhost:16686> | 16686 |

**Credenciales Predeterminadas de Grafana**: admin/admin

## Mejores Prácticas

### Para Operaciones Diarias

1. **Chequeo Matutino**: Revisar Dashboard de Salud Operacional para problemas nocturnos
2. **Respuesta a Incidentes**: Usar logs en Loki para correlacionar errores con métricas
3. **Monitoreo de Capacidad**: Revisar Dashboard de Límites semanalmente para anticipar necesidades de escalamiento

### Para Análisis de Rendimiento

1. **Establecimiento de Línea Base**: Registrar métricas de operación normal para comparación
2. **Pruebas de Carga**: Usar pruebas Artillery mientras se monitorean todos los dashboards
3. **Identificación de Cuellos de Botella**: Analizar distribución de tiempo de respuesta y carga de base de datos

### Para Reportes de Negocio

1. **Verificación de SLA**: Monitorear disponibilidad y tiempos de respuesta
2. **Métricas de Utilización**: Rastrear patrones de uso de slots de vacaciones
3. **Análisis de Tendencias**: Usar selectores de rango temporal para identificar patrones

## Solución de Problemas Comunes

### Tiempos de Respuesta Altos

1. Revisar Dashboard de Salud Operacional → panel Tiempos de Respuesta
2. Verificar conexiones de base de datos en panel Conexiones MySQL
3. Revisar logs en Loki para consultas lentas
4. Verificar uso de CPU para saturación de recursos

### Indisponibilidad del Servicio

1. Verificar panel Estado del Servicio en Salud Operacional
2. Revisar conectividad de base de datos
3. Revisar logs recientes en Loki para errores
4. Verificar estado del contenedor Docker

### Fugas de Memoria

1. Monitorear Uso de Memoria en Dashboard Comparativo a lo largo del tiempo
2. Revisar Eventos GC en Dashboard de Límites para recolección excesiva
3. Revisar código para problemas de limpieza de recursos
4. Analizar volcados de heap si es necesario

## Mejoras Futuras

- [ ] Agregar documentación para alertas configuradas
- [ ] Crear guías de solución de problemas para problemas comunes
- [ ] Documentar métricas de negocio personalizadas
- [ ] Desarrollar ejemplos de análisis de incidentes usando dashboards
- [ ] Agregar integración de tracing con Jaeger
- [ ] Implementar alertas basadas en logs

---

*Última actualización: 30 de septiembre de 2025*
