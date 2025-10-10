# Dashboard de Salud Operacional - Guía Completa

**Propósito del Dashboard:** Monitoreo diario del sistema enfocado en disponibilidad, errores y métricas críticas de rendimiento.

**Acceso:** http://localhost:3001 (Node.js) / http://localhost:3002 (.NET) → "Vacation System - Operational Health"

**Tasa de Actualización:** 10 segundos (auto-refresh)

---

## Descripción General del Dashboard

Este es su **dashboard de operaciones diarias** - lo primero que debe revisar cada mañana y durante incidentes. Proporciona una verificación rápida de salud en los tres pilotos (Legacy, Node.js, .NET) y destaca cualquier problema que requiera atención inmediata.

### Cuándo Usar Este Dashboard

- **Verificación matinal diaria** - Verificar operaciones nocturnas
- **Respuesta a incidentes** - Primera parada cuando se disparan alertas
- **Durante despliegues** - Monitorear impacto de cambios
- **Cambios de turno** - Vista rápida de estado para nuevos miembros del equipo
- **Reportes de SLA** - Rastrear uptime y tasas de error

---

## Fila Superior: Indicadores de Estado de Servicio

### Panel 1: 🚦 Pilot-0 (Legacy) - ESTADO

![Estado Legacy](./images/operational-health/01-legacy-status.png)

**Consulta:**
```promql
(sum(allocation_errors_total{type="duplicate_idempotency",pilot="legacy"}) > 0)
or (sum(overbookings_detected{pilot="legacy"}) > 0)
or (sum(rate(http_requests_total{pilot="legacy",status_code=~"5.."}[1m])) > 0.1)
or ((1 - up{job="legacy-api"}) > 0)
```

**Qué muestra:**
- Caja grande de color: Verde (✅ OK) o Rojo (❌ PROBLEMA)
- Verifica 4 condiciones:
  1. Errores de idempotencia duplicados
  2. Overbooking detectado
  3. Tasa de error > 10%
  4. Servicio caído

**Cómo interpretarlo:**
- **Verde (0):** Todas las verificaciones pasaron - sistema legacy saludable
- **Rojo (1+):** Al menos una verificación falló - requiere investigación

**Por qué importa:**
- Muestra problemas base en la implementación legacy
- Usado para demostrar problemas que los nuevos pilotos resuelven
- Típicamente debería mostrar rojo (es el ejemplo "malo")

**Qué buscar:**
- ⚠️ Rojo es esperado (demuestra problemas)
- ✅ Verde significa que no se detectaron problemas activos
- Usar para comparación con nuevos pilotos

**Ejemplo de interpretación:**
> "El piloto Legacy muestra ❌ PROBLEMA - esperado. Esto demuestra los problemas de overbooking y condiciones de carrera que los nuevos pilotos resuelven."

---

### Panel 2: 🚦 Node.js - ESTADO

![Estado Node.js](./images/operational-health/02-nodejs-status.png)

**Consulta:**
```promql
(sum(rate(http_requests_total{pilot="nodejs",status_code=~"5.."}[1m])) > 0.1)
or ((1 - up{job="nodejs-api"}) > 0)
or vector(0)
```

**Qué muestra:**
- Caja grande de color con estado
- Verifica 2 condiciones:
  1. Tasa de error > 10%
  2. Servicio caído

**Cómo interpretarlo:**
- **✅ OK (Verde):** Servicio saludable, tasa de error aceptable
- **❌ PROBLEMA (Rojo):** Servicio caído o alta tasa de error

**Por qué importa:**
- Indicador principal de salud para piloto Node.js
- Visibilidad inmediata de problemas críticos
- Parte del monitoreo de SLA

**Qué buscar:**
- ✅ Debería estar en verde durante operaciones normales
- ⚠️ Rojo = investigación inmediata necesaria
- Verificar durante y después de despliegues

**Escenarios comunes:**
- **Rojo después de despliegue:** Puede necesitarse rollback
- **Rojo durante alto tráfico:** Problema de capacidad
- **Rojo intermitente:** Problema de red o infraestructura

**Ejemplo de interpretación:**
> "El piloto Node.js muestra ✅ OK - servicio corriendo normalmente con tasa de error < 0.1%."

---

### Panel 3: 🚦 .NET - ESTADO

![Estado .NET](./images/operational-health/03-dotnet-status.png)

**Consulta:**
```promql
(sum(rate(http_request_duration_seconds_count{job="dotnet-api",code=~"5.."}[1m])) > 0.1)
or ((1 - up{job="dotnet-api"}) > 0)
or vector(0)
```

**Qué muestra:**
- Igual que panel de estado de Node.js
- Monitorea métricas específicas de .NET

**Cómo interpretarlo:**
- Lógica idéntica al panel de Node.js
- Verde = saludable, Rojo = problema

**Por qué importa:**
- Indicador principal de salud para piloto .NET
- Debería coincidir con estado de Node.js bajo condiciones normales
- Diferencias indican problemas específicos del piloto

**Qué buscar:**
- ✅ Debería coincidir con estado de Node.js (ambos verdes)
- ⚠️ Si uno está rojo y otro verde = problema específico del piloto
- Ambos rojos = problema de infraestructura

**Ejemplo de interpretación:**
> "El piloto .NET muestra ✅ OK - ambos pilotos saludables. Sistema listo para tráfico de producción."

---

## Fila 2: Salud de Base de Datos

### Panel 4: Estado de Base de Datos

![Estado de Base de Datos](./images/operational-health/04-database-status.png)

**Consulta:**
```promql
# MySQL (Node.js)
mysql_up{instance=~"mysql.*"}

# PostgreSQL (.NET)
pg_up{instance=~"postgres.*"}

# MongoDB (Legacy)
mongodb_up{instance=~"mongo.*"}
```

**Qué muestra:**
- 1 = Base de Datos UP
- 0 = Base de Datos DOWN
- Una línea por base de datos

**Cómo interpretarlo:**
- **Todas las líneas en 1:** Todas las bases de datos saludables
- **Cualquier línea en 0:** Esa base de datos está caída
- **Línea faltante:** Monitoreo no funciona o BD nunca se inició

**Por qué importa:**
- APIs dependen de bases de datos - si BD cae, API fallará
- Advertencia temprana antes que estado de API se vuelva rojo
- Ayuda a identificar problemas (app vs base de datos)

**Qué buscar:**
- ✅ Tres líneas horizontales en 1 (MySQL, PostgreSQL, MongoDB)
- ⚠️ Caída a 0 = reinicio o falla de base de datos
- Vacíos = problema de monitoreo

**Escenarios comunes:**
- **Una BD cae:** Ese piloto fallará verificaciones de salud
- **Todas las BDs caen:** Problema de infraestructura (Docker, red)
- **BD arriba pero API rojo:** Problema a nivel de aplicación

**Ejemplo de interpretación:**
> "Las tres bases de datos mostrando UP (1). Infraestructura saludable, bases de datos respondiendo a verificaciones de salud."

---

### Panel 5: Conexiones MySQL Activas

![Conexiones MySQL](./images/operational-health/05-mysql-connections.png)

**Consulta:**
```promql
mysql_global_status_threads_connected{instance=~"mysql.*"}
```

**Qué muestra:**
- Número de conexiones activas a MySQL
- Conteo en tiempo real
- Tendencias a lo largo del tiempo

**Cómo interpretarlo:**
- **Normal:** 10-50 conexiones durante uso activo
- **Alto:** 100+ conexiones (verificar fugas de conexión)
- **Cero:** Base de datos inactiva o problema de monitoreo

**Por qué importa:**
- Demasiadas conexiones = potencial agotamiento del pool de conexiones
- Tendencia creciente = fuga de conexión en aplicación
- Cero durante tráfico = problema de configuración

**Qué buscar:**
- ✅ Línea estable correlacionando con tráfico
- ⚠️ Línea constantemente creciente = fuga
- ⚠️ Pico repentino = tormenta de conexiones

**Escenarios comunes:**
- **Durante test de estrés:** Picos a 50-100 (normal)
- **Crecimiento gradual:** Fuga de conexión - reiniciar API
- **Plano en cero durante tráfico:** String de conexión mal configurado

**Ejemplo de interpretación:**
> "Conexiones MySQL estables en ~25 durante tráfico moderado. Pool de conexiones saludable, no se detectan fugas."

---

## Fila 3: Rastreo de Errores

### Panel 6: Errores por Minuto

![Errores por Minuto](./images/operational-health/06-errors-per-minute.png)

**Consulta:**
```promql
# Legacy
sum(rate(http_requests_total{pilot="legacy",status_code=~"5.."}[1m])) * 60

# Node.js
sum(rate(http_requests_total{pilot="nodejs",status_code=~"5.."}[1m])) * 60

# .NET
sum(rate(http_request_duration_seconds_count{job="dotnet-api",code=~"5.."}[1m])) * 60
```

**Qué muestra:**
- Conteo de errores 5xx de servidor por minuto
- Una línea por piloto
- NO incluye 409 (lógica de negocio)

**Cómo interpretarlo:**
- **Cero:** Perfecto (objetivo)
- **< 1 por minuto:** Excelente
- **1-10 por minuto:** Investigar
- **> 10 por minuto:** Problema crítico

**Por qué importa:**
- Errores de servidor = funcionalidad rota
- Impacta experiencia de usuario directamente
- Métrica de SLA (presupuesto de errores)

**Qué buscar:**
- ✅ Línea Legacy puede mostrar errores (esperado)
- ✅ Node.js y .NET deberían estar en cero
- ⚠️ Picos correlacionan con despliegues o carga

**Escenarios comunes:**
- **Legacy alto, otros cero:** Valida que nuevos pilotos funcionan
- **Todos pican juntos:** Problema de base de datos o infraestructura
- **Un piloto pica:** Bug específico del piloto

**Ejemplo de interpretación:**
> "Piloto Legacy: 5 errores/min (condiciones de carrera). Node.js y .NET: 0 errores/min. Nuevos pilotos eliminan exitosamente bugs de concurrencia."

---

### Panel 7: Tráfico de API (Peticiones/Minuto)

![Tráfico de API](./images/operational-health/07-api-traffic.png)

**Consulta:**
```promql
# Legacy
sum(rate(http_requests_total{pilot="legacy"}[1m])) * 60

# Node.js
sum(rate(http_requests_total{pilot="nodejs"}[1m])) * 60

# .NET
sum(rate(http_request_duration_seconds_count{job="dotnet-api"}[1m])) * 60
```

**Qué muestra:**
- Total de peticiones por minuto (todos los códigos de estado)
- Incluye 200, 409, 5xx - todo
- Indicador de volumen de tráfico

**Cómo interpretarlo:**
- **Operaciones normales:** 10-100 req/min
- **Pruebas de carga:** 1000-6000 req/min
- **Cero:** Sin tráfico (inactivo o problema)

**Por qué importa:**
- Contexto para otras métricas
- Línea base para planificación de capacidad
- Análisis de patrones de tráfico

**Qué buscar:**
- ✅ Patrones similares entre pilotos durante tests
- ✅ Picos corresponden a inicios de test
- ⚠️ Un piloto mucho menor = problema de enrutamiento

**Escenarios comunes:**
- **Todos los pilotos similares:** Balanceo de carga correcto
- **Un piloto mucho mayor:** Balanceador de carga mal configurado
- **Caída repentina a cero:** Servicio crasheado

**Ejemplo de interpretación:**
> "Durante test de estrés: Los tres pilotos procesando ~3000 req/min. Tráfico distribuido uniformemente entre pilotos."

---

## Fila 4: Distribución de Códigos de Estado

### Panel 8: Códigos de Estado HTTP

![Distribución de Códigos de Estado](./images/operational-health/08-status-codes.png)

**Consulta:**
```promql
# Múltiples consultas, una por código de estado
sum(rate(http_requests_total{pilot="nodejs",status_code="200"}[1m]))
sum(rate(http_requests_total{pilot="nodejs",status_code="409"}[1m]))
sum(rate(http_requests_total{pilot="nodejs",status_code="400"}[1m]))
# ... etc para cada código y piloto
```

**Qué muestra:**
- Gráfico de área apilada
- Diferentes colores para cada código de estado
- Proporciones a lo largo del tiempo

**Cómo interpretarlo:**
- **200 (Verde):** Peticiones exitosas
- **409 (Amarillo):** No hay plazas disponibles (lógica de negocio, no error)
- **400 (Naranja):** Errores de cliente (peticiones malas)
- **500 (Rojo):** Errores de servidor (problemas)

**Por qué importa:**
- Visualiza resultados de peticiones
- Distingue errores de rechazos válidos
- Análisis de patrones (ej., cuándo 409s aumentan)

**Qué buscar:**
- ✅ Mayormente verde (200s)
- ✅ Algo de amarillo (409s) durante carga alta - normal
- ⚠️ Cualquier rojo (500s) - investigar
- Patrón: 409s aumentan cuando plazas se llenan

**Escenarios comunes:**
- **Mayormente verde:** Baja competencia por plazas
- **Amarillo aumenta:** Plazas llenándose (esperado)
- **Rojo aparece:** Bugs del lado del servidor

**Ejemplo de interpretación:**
> "70% verde (200 OK), 30% amarillo (409 FULL). Sin rojo (500s). Saludable - plazas siendo consumidas como se espera."

---

## Fila 5: Métricas de Rendimiento

### Panel 9: Tiempos de Respuesta (p50, p95, p99)

![Tiempos de Respuesta](./images/operational-health/09-response-times.png)

**Consulta:**
```promql
# p50 (mediana)
histogram_quantile(0.50, sum(rate(http_request_duration_seconds_bucket{pilot="nodejs"}[1m])) by (le)) * 1000

# p95
histogram_quantile(0.95, ...) * 1000

# p99
histogram_quantile(0.99, ...) * 1000
```

**Qué muestra:**
- Tres líneas por piloto (p50, p95, p99)
- Latencia en milisegundos
- Significado de percentil:
  - p50: 50% de peticiones más rápidas que esto (mediana)
  - p95: 95% más rápidas que esto
  - p99: 99% más rápidas que esto

**Cómo interpretarlo:**
- **p50 < 50ms:** Excelente
- **p95 < 100ms:** Bueno
- **p99 < 200ms:** Aceptable
- **p99 > 500ms:** Problema

**Por qué importa:**
- Objetivos de SLA a menudo basados en p95/p99
- Muestra experiencia de usuario en peor caso
- Advertencia temprana de degradación de rendimiento

**Qué buscar:**
- ✅ p99 manteniéndose bajo 200ms
- ⚠️ Brecha ampliándose entre p50 y p99 (varianza)
- ⚠️ Todos los percentiles subiendo juntos (lentitud general)

**Escenarios comunes:**
- **Cluster apretado:** Rendimiento consistente
- **Dispersión amplia:** Algunas peticiones mucho más lentas (investigar)
- **Todos subiendo:** Base de datos lenta o contención de recursos

**Ejemplo de interpretación:**
> "Node.js: p50=20ms, p95=45ms, p99=80ms. Excelente - respuestas rápidas consistentes con baja varianza."

---

### Panel 10: Uso de CPU %

![Uso de CPU](./images/operational-health/10-cpu-usage.png)

**Consulta:**
```promql
rate(container_cpu_usage_seconds_total{name=~".*-api"}[1m]) * 100
```

**Qué muestra:**
- Porcentaje de CPU por piloto
- Puede exceder 100% (multi-núcleo)
- Uso en tiempo real

**Cómo interpretarlo:**
- **< 50%:** Carga ligera
- **50-80%:** Carga moderada
- **> 80%:** Carga alta
- **> 100%:** Uso multi-núcleo (bueno para .NET)

**Por qué importa:**
- Indicador de saturación de recursos
- Planificación de capacidad
- Correlaciona con problemas de rendimiento

**Qué buscar:**
- ✅ Escala con tráfico
- ✅ .NET puede exceder 100% (multi-núcleo)
- ⚠️ Sostenido >90% = cerca de capacidad
- ⚠️ Node.js limitado a ~100% (límite de un núcleo)

**Escenarios comunes:**
- **Durante test de estrés:** Node.js ~100%, .NET 200%+
- **Inactivo:** Todos <5%
- **Un piloto alto, otros bajos:** Ese piloto tiene problema

**Ejemplo de interpretación:**
> "Bajo carga: Node.js 95% (límite de un núcleo), .NET 180% (usando 1.8 núcleos). Ambos saludables."

---

## Fila 6: Métricas de Negocio

### Panel 11: Plazas de Vacaciones Disponibles

![Plazas Disponibles](./images/operational-health/11-available-slots.png)

**Consulta:**
```promql
sum(day_slots_available{pilot="nodejs"})
sum(day_slots_available{job="dotnet-api"})
```

**Qué muestra:**
- Conteo actual de plazas disponibles
- Disminuye cuando se hacen reservas
- Una línea por piloto

**Cómo interpretarlo:**
- **Número alto:** Mucha capacidad
- **Disminuyendo:** Plazas siendo consumidas (bueno)
- **Cero:** Todas las plazas asignadas (reset necesario para continuar testing)

**Por qué importa:**
- Indicador de capacidad de negocio
- Muestra que sistema realmente funciona (plazas siendo asignadas)
- Ayuda a planear resets de cuota durante testing

**Qué buscar:**
- ✅ Número disminuye con el tiempo durante tests
- ✅ Resetea hacia arriba después de bootstrap
- ⚠️ Estancado en mismo número = no hay asignaciones ocurriendo

**Escenarios comunes:**
- **Inicio de test:** Alto (~300 plazas)
- **Durante test:** Disminuye gradualmente
- **Llega a cero:** Respuestas 409 aumentan (esperado)
- **Después de bootstrap:** Salta de vuelta arriba

**Ejemplo de interpretación:**
> "Comenzó en 300 plazas, ahora en 50 después de 2 minutos de testing. Asignación funcionando correctamente. Reset necesario pronto para continuar test."

---

### Panel 12: Comandos MySQL por Segundo

![Comandos MySQL/s](./images/operational-health/12-mysql-commands.png)

**Consulta:**
```promql
rate(mysql_global_status_commands_total[1m])
```

**Qué muestra:**
- Operaciones de base de datos por segundo
- Incluye SELECT, INSERT, UPDATE, COMMIT
- Líneas separadas para cada tipo de comando

**Cómo interpretarlo:**
- **Alto durante tráfico:** Base de datos activa (bueno)
- **Cero durante tráfico:** Problema de conexión
- **La proporción importa:** Más SELECTs que INSERTs es normal

**Por qué importa:**
- Muestra que base de datos está realmente siendo usada
- Ayuda a identificar patrones de consultas
- Puede revelar problemas de consultas N+1 (SELECTs excesivos)

**Qué buscar:**
- ✅ Comandos escalan con tráfico de API
- ✅ Tasa de COMMIT coincide con tasa de transacción
- ⚠️ SELECTs excesivos por petición (problema N+1)

**Escenarios comunes:**
- **1 petición API = ~5-10 comandos BD:** Normal
- **1 petición API = 100+ comandos:** Problema de consulta N+1
- **Cero comandos con tráfico API:** Problema de conexión

**Ejemplo de interpretación:**
> "20 req/s de tráfico API genera ~100 comandos BD/s. Proporción de 5:1 es saludable - transacciones usando bloqueo pesimista requieren múltiples consultas."

---

## Patrones de Uso del Dashboard

### Rutina de Verificación Matinal de Salud

**Tiempo:** 5 minutos

1. **Verificar fila de estado (arriba):**
   - ¿Los tres servicios en verde? ✅ Buen inicio

2. **Escanear panel de errores:**
   - ¿Algún rojo en errores/minuto? Investigar

3. **Verificar tráfico nocturno:**
   - ¿Patrones inusuales en panel de tráfico API?

4. **Verificar bases de datos:**
   - ¿Todas las BDs arriba? ¿Conteo de conexión razonable?

5. **Verificación puntual de rendimiento:**
   - ¿Latencia p99 aún aceptable?

**Guion:**
> "Verificación matinal rápida: Todos los servicios en verde, 0 errores durante la noche, bases de datos saludables. Sistema listo para día de negocios."

---

### Flujo de Trabajo de Respuesta a Incidentes

**Cuando se dispara una alerta:**

1. **Abrir este dashboard primero**
   - Identifica qué piloto tiene problema

2. **Verificar fila de estado:**
   - Caja roja = ese piloto es el problema

3. **Mirar errores/minuto:**
   - Pico en errores 5xx = bug de aplicación
   - Plano en cero = servicio caído

4. **Verificar estado de base de datos:**
   - BD caída = problema de infraestructura
   - BD arriba, API rojo = problema de aplicación

5. **Revisar códigos de estado:**
   - Todos 500s = errores de servidor
   - Todos timeouts = problema de rendimiento

6. **Verificar despliegue reciente:**
   - ¿El problema comenzó después de desplegar?

**Guion:**
> "Alerta: Piloto .NET rojo. Panel de errores muestra 20 errores/min comenzando hace 5 minutos. Base de datos saludable. Verificando despliegues recientes..."

---

### Investigación de Degradación de Rendimiento

**Cuando usuarios reportan lentitud:**

1. **Verificar panel de tiempos de respuesta:**
   - ¿p99 está elevado?

2. **Verificar uso de CPU:**
   - CPU saturado = problema de capacidad

3. **Verificar tráfico de API:**
   - ¿Pico inusual en tráfico?

4. **Verificar comandos MySQL:**
   - Consultas excesivas = problema N+1

5. **Verificar códigos de estado:**
   - Muchos 409s = legítimo (sin plazas)
   - Muchos timeouts = sobrecarga

**Guion:**
> "Reportes de lentitud. Dashboard muestra latencia p99 de 800ms (normalmente 50ms). CPU en 95%. Comandos MySQL 10X normal. Investigando rendimiento de consultas."

---

## Patrones Comunes y Qué Significan

### Patrón: "La Sierra"
**Visto en:** Panel de Plazas Disponibles
**Se ve como:** Declive gradual luego salto repentino arriba
**Significado:** Plazas siendo consumidas, luego reset vía bootstrap
**Acción:** Normal durante testing

### Patrón: "El Acantilado"
**Visto en:** Panel de Tráfico API
**Se ve como:** Caída repentina a cero
**Significado:** Servicio crasheó o se detuvo
**Acción:** Investigación inmediata - verificar logs

### Patrón: "El Pico"
**Visto en:** Panel de Errores por Minuto
**Se ve como:** Incremento repentino luego retorno a cero
**Significado:** Problema transitorio o problema de despliegue
**Acción:** Verificar marco temporal, correlacionar con despliegues

### Patrón: "La Divergencia"
**Visto en:** Panel de Tiempos de Respuesta
**Se ve como:** p99 alejándose de p50
**Significado:** Algunas peticiones volviéndose muy lentas (outliers)
**Acción:** Investigar consultas lentas, verificar timeouts

---

## Resolución de Problemas

### No Hay Datos en Paneles

**Verificar:**
1. ¿Servicios corriendo? `docker ps`
2. ¿Prometheus scrapeando? http://localhost:9090/targets
3. ¿Métricas expuestas? http://localhost:3000/metrics

**Arreglar:**
- Reiniciar servicios
- Verificar config de Prometheus
- Verificar conectividad de red

### Datos Incorrectos

**Verificar:**
1. Rango de tiempo (arriba derecha) - debería ser "Last 15 minutes"
2. ¿Auto-refresh habilitado? Debería ser "10s"
3. ¿Caché obsoleto? Hard refresh (Ctrl+F5)

**Arreglar:**
- Ajustar rango de tiempo
- Habilitar auto-refresh
- Limpiar caché de navegador

### Panel Muestra Error

**Errores comunes:**
- "No data" = Métrica no siendo exportada
- "Division by zero" = Sin tráfico cuando consulta se ejecutó
- "Bad gateway" = Prometheus caído

**Arreglar:**
- Verificar que métrica existe en Prometheus
- Generar tráfico para popular métricas
- Reiniciar Prometheus

---

## Integración con Alertas

Este dashboard está diseñado para complementar alertas:

### Alertas Críticas (Page On-Call)
- Estado de servicio se vuelve rojo
- Tasa de error > 1%
- Base de datos caída
- Latencia p99 > 1 segundo

### Alertas de Advertencia (Email/Slack)
- Latencia p95 > 500ms
- CPU > 80% por 5 minutos
- Conteo de conexiones > 100

### Alertas de Info (Log)
- Despliegue iniciado
- Reset de cuota ejecutado
- Pico de tráfico detectado

**Cuando se dispara alerta:**
> "Abrir dashboard de Salud Operacional para triage. Paneles de estado muestran qué piloto está afectado. Paneles de error y rendimiento muestran severidad."

---

## Próximos Pasos

Después de revisar este dashboard:

1. **Si todo verde:** Sistema saludable - no se necesita acción
2. **Si se encuentran problemas:** Investigar piloto/componente específico
3. **Para análisis más profundo:** Cambiar a dashboards Comparativo o de Límites
4. **Para tendencias:** Ajustar rango de tiempo a horas/días

---

**Conclusión Clave:**

El Dashboard de Salud Operacional es su **primera línea de defensa** para monitoreo de sistema. Verifíquelo diariamente, úselo durante incidentes, y deje que guíe su resolución de problemas. Paneles verdes = equipo de operaciones feliz.

---

*Última actualización: 3 de octubre, 2025*
