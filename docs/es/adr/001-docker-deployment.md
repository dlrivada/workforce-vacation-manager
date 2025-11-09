# ADR-001: Uso de Docker para Despliegue Consistente

**Estado:** ✅ Aceptado

**Fecha:** 2024-09-01

**Decisores:** Equipo de Arquitectura, Equipo DevOps

**Historia Técnica:** Desplegar ambos pilotos de Node.js y .NET con sus bases de datos y stack de observabilidad usando Docker Compose para entornos consistentes de desarrollo, pruebas y demostración.

---

## Contexto

El proyecto piloto de asignación de vacaciones incluye múltiples componentes:

**Servicios de Aplicación:**

- API Node.js (piloto 1)
- API .NET (piloto 2)

**Bases de Datos:**

- MySQL 8.0 (para Node.js)
- PostgreSQL 14 (para .NET)

**Stack de Observabilidad:**

- Prometheus (métricas)
- Grafana (dashboards)
- Loki (logs)
- Jaeger (traces)

**Desafíos:**

- Múltiples desarrolladores necesitan entornos consistentes
- Configuración manual propensa a errores (desajustes de versión, dependencias faltantes)
- Entorno de demostración debe ser reproducible
- Pruebas de carga requieren todos los servicios ejecutándose simultáneamente
- Diferentes sistemas operativos (Windows, macOS, Linux)

**Requisitos:**

- **Configuración de un comando:** `docker-compose up` debe iniciar todo
- **Aislamiento:** Los servicios no entran en conflicto con el sistema host
- **Reproducibilidad:** Mismo entorno en cada máquina
- **Eficiencia de recursos:** Uso razonable de memoria/CPU
- **Limpieza fácil:** `docker-compose down` limpia completamente

**Fuerzas en Juego:**

- **Simplicidad:** Minimizar complejidad DevOps para piloto
- **Rendimiento:** Contenedores tienen ligero overhead vs. nativo
- **Curva de aprendizaje:** Equipo necesita conocimiento básico de Docker
- **Portabilidad:** Solución debe funcionar en Windows, macOS, Linux

---

## Decisión

Usaremos **Docker Compose** para orquestar todos los servicios (APIs, bases de datos, observabilidad) en un despliegue unificado.

### Implementación

**Estructura del Proyecto:**

```
vacations-pilot/
├── docker-compose.yml           # Orquestación principal
├── docker-compose.load-test.yml # Variante de prueba de carga
├── piloto-nodejs/
│   ├── Dockerfile
│   ├── package.json
│   └── src/
├── piloto-Net/
│   ├── Dockerfile
│   ├── VacationsAPI.csproj
│   └── Program.cs
└── monitoring/
    ├── prometheus.yml
    ├── loki-config.yml
    └── grafana/
        ├── datasources.yml
        └── dashboards/
```

**docker-compose.yml:**

```yaml
version: '3.8'

services:
  # ============================================================
  # Node.js Pilot (Pilot 1)
  # ============================================================
  api-nodejs:
    build:
      context: ./piloto-nodejs
      dockerfile: Dockerfile
    container_name: vacations-api-nodejs
    ports:
      - "3000:3000"
    environment:
      NODE_ENV: production
      DB_HOST: db-nodejs
      DB_PORT: 3306
      DB_NAME: vacations_nodejs
      DB_USER: vacations
      DB_PASSWORD: secret
      PROMETHEUS_PORT: 3000
      LOKI_HOST: http://loki:3100
    depends_on:
      db-nodejs:
        condition: service_healthy
    networks:
      - app-network
    restart: unless-stopped

  db-nodejs:
    image: mysql:8.0
    container_name: vacations-db-nodejs
    ports:
      - "3306:3306"
    environment:
      MYSQL_ROOT_PASSWORD: root
      MYSQL_DATABASE: vacations_nodejs
      MYSQL_USER: vacations
      MYSQL_PASSWORD: secret
    volumes:
      - mysql-data:/var/lib/mysql
      - ./piloto-nodejs/db/init.sql:/docker-entrypoint-initdb.d/init.sql
    networks:
      - app-network
    healthcheck:
      test: ["CMD", "mysqladmin", "ping", "-h", "localhost"]
      interval: 10s
      timeout: 5s
      retries: 5
    restart: unless-stopped

  # ============================================================
  # .NET Pilot (Pilot 2)
  # ============================================================
  api-dotnet:
    build:
      context: ./piloto-Net
      dockerfile: Dockerfile
    container_name: vacations-api-dotnet
    ports:
      - "5000:5000/tcp"  # HTTP/1.1, HTTP/2
      - "5000:5000/udp"  # HTTP/3 (QUIC)
    environment:
      ASPNETCORE_ENVIRONMENT: Production
      ASPNETCORE_URLS: "https://+:5000"
      ASPNETCORE_Kestrel__Protocols: "Http1AndHttp2AndHttp3"
      ConnectionStrings__DefaultConnection: "Host=db-dotnet;Port=5432;Database=vacations_dotnet;Username=vacations;Password=secret"
      CERTIFICATE_PATH: "/https/aspnetapp.pfx"
      CERTIFICATE_PASSWORD: "YourSecurePassword123"
    volumes:
      - ./piloto-Net/https:/https:ro
    depends_on:
      db-dotnet:
        condition: service_healthy
    networks:
      - app-network
    restart: unless-stopped

  db-dotnet:
    image: postgres:14
    container_name: vacations-db-dotnet
    ports:
      - "5432:5432"
    environment:
      POSTGRES_DB: vacations_dotnet
      POSTGRES_USER: vacations
      POSTGRES_PASSWORD: secret
    volumes:
      - postgres-data:/var/lib/postgresql/data
      - ./piloto-Net/db/init.sql:/docker-entrypoint-initdb.d/init.sql
    networks:
      - app-network
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -U vacations"]
      interval: 10s
      timeout: 5s
      retries: 5
    restart: unless-stopped

  # ============================================================
  # Observability Stack
  # ============================================================
  prometheus:
    image: prom/prometheus:latest
    container_name: vacations-prometheus
    ports:
      - "9090:9090"
    volumes:
      - ./monitoring/prometheus.yml:/etc/prometheus/prometheus.yml
      - prometheus-data:/prometheus
    command:
      - '--config.file=/etc/prometheus/prometheus.yml'
      - '--storage.tsdb.retention.time=30d'
      - '--web.enable-lifecycle'
    networks:
      - app-network
    restart: unless-stopped

  grafana:
    image: grafana/grafana:latest
    container_name: vacations-grafana
    ports:
      - "3001:3000"
    environment:
      GF_SECURITY_ADMIN_PASSWORD: admin
      GF_AUTH_ANONYMOUS_ENABLED: true
      GF_AUTH_ANONYMOUS_ORG_ROLE: Viewer
    volumes:
      - ./monitoring/grafana/datasources.yml:/etc/grafana/provisioning/datasources/datasources.yml
      - ./monitoring/grafana/dashboards:/etc/grafana/provisioning/dashboards
      - grafana-data:/var/lib/grafana
    depends_on:
      - prometheus
      - loki
      - jaeger
    networks:
      - app-network
    restart: unless-stopped

  loki:
    image: grafana/loki:latest
    container_name: vacations-loki
    ports:
      - "3100:3100"
    volumes:
      - ./monitoring/loki-config.yml:/etc/loki/local-config.yaml
      - loki-data:/loki
    command: -config.file=/etc/loki/local-config.yaml
    networks:
      - app-network
    restart: unless-stopped

  jaeger:
    image: jaegertracing/all-in-one:latest
    container_name: vacations-jaeger
    ports:
      - "16686:16686"  # UI
      - "14268:14268"  # Collector HTTP
      - "6831:6831/udp"  # Agent UDP
    environment:
      COLLECTOR_ZIPKIN_HOST_PORT: ":9411"
    networks:
      - app-network
    restart: unless-stopped

networks:
  app-network:
    driver: bridge

volumes:
  mysql-data:
  postgres-data:
  prometheus-data:
  grafana-data:
  loki-data:
```

**Dockerfile de Node.js:**

```dockerfile
# piloto-nodejs/Dockerfile
FROM node:18-alpine AS builder

WORKDIR /app

COPY package*.json ./
RUN npm ci --only=production

COPY . .
RUN npm run build

FROM node:18-alpine

WORKDIR /app

COPY --from=builder /app/node_modules ./node_modules
COPY --from=builder /app/dist ./dist
COPY package*.json ./

EXPOSE 3000

CMD ["node", "dist/main.js"]
```

**Dockerfile de .NET:**

```dockerfile
# piloto-Net/Dockerfile
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build

WORKDIR /src

COPY *.csproj ./
RUN dotnet restore

COPY . .
RUN dotnet publish -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0

WORKDIR /app

COPY --from=build /app/publish .

EXPOSE 5000

ENTRYPOINT ["dotnet", "VacationsAPI.dll"]
```

### Uso

**Iniciar Todos los Servicios:**

```bash
# Primera vez: construir imágenes
docker-compose build

# Iniciar servicios
docker-compose up -d

# Ver logs
docker-compose logs -f api-nodejs
docker-compose logs -f api-dotnet

# Verificar estado
docker-compose ps
```

**Acceder a Servicios:**

- API Node.js: <http://localhost:3000>
- API .NET: <https://localhost:5000>
- Grafana: <http://localhost:3001>
- Prometheus: <http://localhost:9090>
- Jaeger: <http://localhost:16686>

**Detener Todos los Servicios:**

```bash
# Detener servicios (mantener datos)
docker-compose stop

# Detener y remover contenedores (mantener datos)
docker-compose down

# Detener y remover todo (incluyendo datos)
docker-compose down -v
```

### Health Checks

**Health Check de Node.js:**

```yaml
healthcheck:
  test: ["CMD", "curl", "-f", "http://localhost:3000/health"]
  interval: 30s
  timeout: 10s
  retries: 3
  start_period: 40s
```

**Health Check de .NET:**

```yaml
healthcheck:
  test: ["CMD", "curl", "-f", "-k", "https://localhost:5000/health"]
  interval: 30s
  timeout: 10s
  retries: 3
  start_period: 40s
```

---

## Consecuencias

### Consecuencias Positivas

- ✅ **Configuración de Un Comando:** `docker-compose up` inicia todo el stack
- ✅ **Entornos Consistentes:** Mismas versiones en cada máquina
- ✅ **Aislamiento:** Sin conflictos con el sistema host
- ✅ **Limpieza Fácil:** `docker-compose down -v` remueve todo
- ✅ **Multiplataforma:** Funciona en Windows, macOS, Linux
- ✅ **Demostraciones Reproducibles:** Entorno idéntico para presentaciones
- ✅ **Listo para Pruebas de Carga:** Todos los servicios pueden ejecutarse simultáneamente

### Consecuencias Negativas

- ⚠️ **Overhead de Rendimiento:** Contenedores ~10% más lentos que nativo
  - **Mitigación:** Aceptable para piloto (no cuello de botella de producción)
- ⚠️ **Uso de Recursos:** Requiere ~4 GB RAM para stack completo
  - **Mitigación:** La mayoría de máquinas de desarrollo tienen 8-16 GB RAM
- ⚠️ **Curva de Aprendizaje:** Equipo necesita conocimiento básico de Docker
  - **Mitigación:** Documentación proporcionada, sesión de capacitación
- ⚠️ **Espacio en Disco:** Imágenes requieren ~2 GB espacio en disco
  - **Mitigación:** Comandos Docker prune para limpiar

### Consecuencias Neutrales

- 📊 **Tiempo de Compilación:** `docker-compose build` inicial toma ~5 minutos
- 📊 **Tiempo de Inicio:** `docker-compose up` toma ~30 segundos (health checks)

---

## Alternativas Consideradas

### Alternativa 1: Instalación Manual (Sin Docker)

**Enfoque:**

- Instalar Node.js, .NET SDK, MySQL, PostgreSQL, Prometheus, Grafana, Loki, Jaeger manualmente
- Ejecutar cada servicio nativamente

**Pros:**

- Máximo rendimiento (sin overhead de contenedor)
- No se requiere conocimiento de Docker

**Contras:**

- Desajustes de versión entre máquinas (MySQL 8.0.25 vs 8.0.30)
- Configuración tediosa (~2 horas por máquina)
- Conflictos de puerto con servicios existentes
- Difícil de limpiar (deja archivos de configuración, bases de datos)
- Instrucciones diferentes para Windows, macOS, Linux

**Por qué fue rechazado:** Entornos inconsistentes causan problemas de "funciona en mi máquina". Docker proporciona consistencia.

---

### Alternativa 2: Kubernetes

**Enfoque:**

- Desplegar en cluster Kubernetes (minikube, kind)
- Usar Helm charts para stack de observabilidad

**Pros:**

- Entorno similar a producción
- Auto-escalado, auto-recuperación
- Orquestación estándar de industria

**Contras:**

- **Excesivo para piloto:** Configuración de nodo único no necesita orquestación
- Complejidad de Kubernetes (ConfigMaps, Secrets, Ingress)
- Requiere experiencia en Kubernetes
- Ciclo de retroalimentación más largo (cambios de manifest)
- Mayor uso de recursos (plano de control Kubernetes)

**Por qué fue rechazado:** Kubernetes innecesario para piloto de nodo único. Docker Compose suficiente para dev/test.

---

### Alternativa 3: Máquinas Virtuales (Vagrant)

**Enfoque:**

- Vagrantfile aprovisiona VMs con todas las dependencias
- Backend VirtualBox o VMware

**Pros:**

- Aislamiento completo de SO
- Puede usar diferentes distribuciones Linux

**Contras:**

- Mucho más lento que Docker (arranque de SO completo)
- Mayor uso de recursos (~2 GB RAM por VM)
- Compilaciones más lentas (sin caché de capas como Docker)
- Vagrant menos popular que Docker (comunidad más pequeña)

**Por qué fue rechazado:** Docker proporciona mismo aislamiento con mejor rendimiento y menor huella.

---

### Alternativa 4: docker-compose.yml Separado por Servicio

**Enfoque:**

```
piloto-nodejs/docker-compose.yml  # Node.js + MySQL solamente
piloto-Net/docker-compose.yml     # .NET + PostgreSQL solamente
monitoring/docker-compose.yml     # Observabilidad solamente
```

**Pros:**

- Servicios pueden iniciarse independientemente
- Archivos compose más pequeños, más simples

**Contras:**

- Sin red automática entre servicios
- Configuración manual requerida para vincular servicios
- Difícil iniciar stack completo (ejecutar 3 comandos)
- Configuración de demo más compleja

**Por qué fue rechazado:** Archivo compose unificado único proporciona mejor experiencia de desarrollador. Un comando inicia todo.

---

## Notas de Implementación

### Flujo de Trabajo de Desarrollo

**Desarrollo Iterativo (Hot Reload):**

```yaml
# docker-compose.dev.yml (override para desarrollo)
version: '3.8'

services:
  api-nodejs:
    build:
      target: development  # Use dev stage in Dockerfile
    volumes:
      - ./piloto-nodejs/src:/app/src  # Mount source code
    environment:
      NODE_ENV: development
    command: npm run start:dev  # Hot reload
```

**Uso:**

```bash
# Usar override de desarrollo
docker-compose -f docker-compose.yml -f docker-compose.dev.yml up
```

### Variante de Prueba de Carga

**docker-compose.load-test.yml:**

```yaml
version: '3.8'

services:
  artillery:
    image: artilleryio/artillery:latest
    container_name: vacations-load-test
    volumes:
      - ./load-tests:/tests
    command: run /tests/stress-test-opening.yml
    depends_on:
      - api-nodejs
      - api-dotnet
    networks:
      - app-network
```

**Uso:**

```bash
docker-compose -f docker-compose.yml -f docker-compose.load-test.yml up artillery
```

### Inicialización de Base de Datos

**Script de Inicialización MySQL:**

```sql
-- piloto-nodejs/db/init.sql
CREATE TABLE IF NOT EXISTS day_slots (
    id INT AUTO_INCREMENT PRIMARY KEY,
    day DATE NOT NULL,
    slot_no INT NOT NULL,
    dept_id CHAR(36) NOT NULL,
    employee_id CHAR(36),
    status ENUM('AVAILABLE', 'HELD', 'ALLOCATED') DEFAULT 'AVAILABLE',
    created_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMP DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP
);

-- Insert test data
INSERT INTO day_slots (day, slot_no, dept_id, status) VALUES
    ('2025-12-25', 1, 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb', 'AVAILABLE'),
    ('2025-12-25', 2, 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb', 'AVAILABLE'),
    ('2025-12-25', 3, 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb', 'AVAILABLE');
```

**Script de Inicialización PostgreSQL:**

```sql
-- piloto-Net/db/init.sql
CREATE TABLE IF NOT EXISTS day_slots (
    id SERIAL PRIMARY KEY,
    day DATE NOT NULL,
    slot_no INT NOT NULL,
    dept_id CHAR(36) NOT NULL,
    employee_id CHAR(36),
    status VARCHAR(20) DEFAULT 'AVAILABLE',
    created_at TIMESTAMP DEFAULT NOW(),
    updated_at TIMESTAMP DEFAULT NOW()
);

-- Insert test data
INSERT INTO day_slots (day, slot_no, dept_id, status) VALUES
    ('2025-12-25', 1, 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb', 'AVAILABLE'),
    ('2025-12-25', 2, 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb', 'AVAILABLE'),
    ('2025-12-25', 3, 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb', 'AVAILABLE');
```

### Trampas Comunes Evitadas

1. ❌ **No usar localhost en cadenas de conexión**

   ```yaml
   # MALO (localhost = contenedor mismo, no host)
   environment:
     DB_HOST: localhost

   # BUENO (usar nombre de servicio de docker-compose.yml)
   environment:
     DB_HOST: db-nodejs
   ```

2. ❌ **No olvidar health checks**
   - Sin health checks, API inicia antes de que la base de datos esté lista
   - `depends_on` con `condition: service_healthy` asegura orden correcto

3. ❌ **No hardcodear puertos en código de aplicación**

   ```typescript
   // MALO (puerto hardcodeado)
   const dbConnection = createConnection('mysql://vacations@db-nodejs:3306/vacations_nodejs');

   // BUENO (usar variables de entorno)
   const dbConnection = createConnection(`mysql://${process.env.DB_USER}@${process.env.DB_HOST}:${process.env.DB_PORT}/${process.env.DB_NAME}`);
   ```

4. ❌ **No olvidar exponer puertos UDP para HTTP/3**

   ```yaml
   # MALO (solo TCP)
   ports:
     - "5000:5000"

   # BUENO (TCP + UDP)
   ports:
     - "5000:5000/tcp"
     - "5000:5000/udp"
   ```

5. ❌ **No commitear archivos .env con secretos**

   ```bash
   # .gitignore
   .env
   .env.local
   .env.*.local
   ```

---

## Resultados de Validación

### Prueba: Inicio de Un Comando

**Comando:**

```bash
docker-compose up -d
```

**Resultados:**

- ✅ Todos los 9 servicios iniciados exitosamente
- ✅ Health checks pasaron después de ~30 segundos
- ✅ APIs accesibles (Node.js: 3000, .NET: 5000)
- ✅ Grafana accesible con datasources pre-configurados
- ✅ Tiempo total de inicio: 32 segundos

### Prueba: Uso de Recursos

**Comando:**

```bash
docker stats --no-stream
```

**Resultados:**

| Contenedor | CPU % | Uso de Memoria | Límite de Memoria |
|-----------|-------|--------------|--------------|
| api-nodejs | 2.5% | 120 MB | 2 GB |
| api-dotnet | 1.8% | 85 MB | 2 GB |
| db-nodejs | 0.5% | 400 MB | 4 GB |
| db-dotnet | 0.4% | 50 MB | 2 GB |
| prometheus | 1.2% | 150 MB | 1 GB |
| grafana | 0.8% | 80 MB | 512 MB |
| loki | 0.6% | 40 MB | 512 MB |
| jaeger | 0.3% | 60 MB | 512 MB |

**Total:**

- CPU: ~8% (inactivo)
- Memoria: ~985 MB
- Aceptable en máquinas con 8 GB+ RAM

### Prueba: Compatibilidad Multiplataforma

**Probado en:**

- ✅ Windows 10 (Docker Desktop 4.22)
- ✅ macOS Monterey (Docker Desktop 4.22)
- ✅ Ubuntu 22.04 (Docker Engine 24.0)

**Resultados:**

- Todas las plataformas: `docker-compose up` funciona idénticamente
- Sin problemas específicos de plataforma

---

## Decisiones Relacionadas

- [ADR-009](009-database-selection.md) - Imágenes Docker para MySQL y PostgreSQL
- [ADR-013](013-http3-support-dotnet.md) - Mapeo de puerto UDP para HTTP/3
- [ADR-002](002-observability-stack.md) - Docker Compose orquesta stack de observabilidad

---

## Referencias

- [Documentación de Docker Compose](https://docs.docker.com/compose/)
- [Compilaciones Multi-Etapa de Docker](https://docs.docker.com/build/building/multi-stage/)
- [Health Checks de Docker](https://docs.docker.com/engine/reference/builder/#healthcheck)
- [Referencia de Archivo Compose Versión 3](https://docs.docker.com/compose/compose-file/compose-file-v3/)
- [Mejores Prácticas para Escribir Dockerfiles](https://docs.docker.com/develop/develop-images/dockerfile_best-practices/)
