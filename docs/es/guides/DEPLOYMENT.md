# Guía de Deployment

Esta guía cubre los procedimientos de deployment para ambos pilotos de asignación de vacaciones Node.js y .NET.

---

## Tabla de Contenidos

- [Prerequisitos](#prerequisitos)
- [Deployment del Piloto Node.js](#deployment-del-piloto-nodejs)
- [Deployment del Piloto .NET](#deployment-del-piloto-net)
- [Deployment con Docker](#deployment-con-docker)
- [Variables de Entorno](#variables-de-entorno)
- [Health Checks](#health-checks)

---

## Prerequisitos

Antes de hacer deployment de cualquier piloto, asegúrese de tener:

- Docker y Docker Compose instalados
- Base de datos PostgreSQL accesible (para piloto .NET)
- Base de datos MySQL accesible (para piloto Node.js)
- Acceso de red al entorno de deployment objetivo
- Variables de entorno apropiadas configuradas

---

## Deployment del Piloto Node.js

### Desarrollo Local

```bash
# Navegar al directorio del piloto Node.js
cd piloto-NodeJs/api

# Instalar dependencias
npm install

# Configurar variables de entorno
export DB_HOST=localhost
export DB_PORT=3306
export DB_USER=app
export DB_PASSWORD=app
export DB_NAME=vacations
export PORT=3000

# Ejecutar migraciones de base de datos si es necesario
npm run migrate

# Iniciar aplicación
npm start
```

### Deployment con Docker

```bash
# Construir imagen Docker
docker build -t vacation-api-nodejs:latest -f piloto-NodeJs/api/Dockerfile piloto-NodeJs/api

# Ejecutar contenedor
docker run -d \
  --name vacation-nodejs \
  -p 3000:3000 \
  -e DB_HOST=mysql \
  -e DB_PORT=3306 \
  -e DB_USER=app \
  -e DB_PASSWORD=app \
  -e DB_NAME=vacations \
  vacation-api-nodejs:latest
```

---

## Deployment del Piloto .NET

### Desarrollo Local

```bash
# Navegar al directorio del piloto .NET
cd piloto-Net/src/Api

# Restaurar dependencias
dotnet restore

# Configurar variables de entorno
export CONNECTIONSTRINGS__DEFAULTCONNECTION="Host=localhost;Database=vacations;Username=app;Password=app"
export ASPNETCORE_URLS="http://+:5000"

# Ejecutar aplicación
dotnet run
```

### Deployment con Docker

```bash
# Construir imagen Docker
docker build -t vacation-api-dotnet:latest -f piloto-Net/Dockerfile piloto-Net

# Ejecutar contenedor
docker run -d \
  --name vacation-dotnet \
  -p 5000:5000 \
  -e CONNECTIONSTRINGS__DEFAULTCONNECTION="Host=postgres;Database=vacations;Username=app;Password=app" \
  vacation-api-dotnet:latest
```

---

## Deployment con Docker Compose

Usar docker-compose simplifica el deployment multi-contenedor.

```bash
# Iniciar todos los servicios (bases de datos + APIs)
docker-compose up -d

# Ver logs
docker-compose logs -f

# Detener todos los servicios
docker-compose down

# Detener y remover volúmenes (reinicio limpio)
docker-compose down -v
```

---

## Variables de Entorno

### Piloto Node.js

| Variable | Descripción | Predeterminado |
|----------|-------------|----------------|
| `DB_HOST` | Dirección de host MySQL | `localhost` |
| `DB_PORT` | Puerto MySQL | `3306` |
| `DB_USER` | Usuario de base de datos | `app` |
| `DB_PASSWORD` | Contraseña de base de datos | `app` |
| `DB_NAME` | Nombre de base de datos | `vacations` |
| `PORT` | Puerto del servidor HTTP | `3000` |
| `NODE_ENV` | Entorno (development/production) | `development` |
| `DB_SYNC` | Auto-sincronizar schema (1=habilitado) | `0` |

### Piloto .NET

| Variable | Descripción | Predeterminado |
|----------|-------------|----------------|
| `CONNECTIONSTRINGS__DEFAULTCONNECTION` | String de conexión PostgreSQL | - |
| `ASPNETCORE_URLS` | URLs de escucha HTTP | `http://+:5000` |
| `ASPNETCORE_ENVIRONMENT` | Entorno (Development/Production) | `Production` |

---

## Health Checks

Ambos pilotos exponen endpoints de verificación de salud para monitoreo.

### Health Check Node.js

```bash
curl http://localhost:3000/health

# Respuesta:
# {"ok":true,"service":"vacation-api","uptime":"125 seconds"}
```

### Health Check .NET

```bash
curl http://localhost:5000/health

# Respuesta:
# {"ok":true,"timestamp":"2025-10-01T12:00:00Z"}
```

---

## Consideraciones de Producción

- Usar archivos de configuración específicos por entorno
- Habilitar HTTPS/TLS en producción
- Configurar niveles de logging apropiados
- Configurar monitoreo y alertas
- Implementar estrategia de respaldo de base de datos
- Usar gestión de secretos para credenciales
- Configurar proxy reverso (nginx, etc.)
- Habilitar rate limiting

---

## Solución de Problemas

### Problemas de Conexión

```bash
# Probar conectividad de base de datos
docker exec -it <nombre-contenedor> /bin/sh
# Desde dentro del contenedor, probar conexión DB
```

### Ver Logs

```bash
# Logs de Node.js
docker logs vacation-nodejs -f

# Logs de .NET
docker logs vacation-dotnet -f
```

### Reiniciar Servicios

```bash
# Reiniciar piloto Node.js
docker restart vacation-nodejs

# Reiniciar piloto .NET
docker restart vacation-dotnet
```

---

## Procedimiento de Rollback

1. Detener versión actual: `docker stop <nombre-contenedor>`
2. Iniciar versión anterior: `docker start <nombre-contenedor-anterior>`
3. Verificar health check: `curl http://localhost:<puerto>/health`
4. Revisar logs para errores

---

Para más información, ver:
- [Guía de Testing](../guides/TESTING.md)
- [Visión General de Arquitectura](../architecture/OVERVIEW.md)
