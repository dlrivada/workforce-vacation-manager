# Deployment Guide

This guide covers deployment procedures for both Node.js and .NET vacation allocation pilots.

---

## Table of Contents

- [Prerequisites](#prerequisites)
- [Node.js Pilot Deployment](#nodejs-pilot-deployment)
- [.NET Pilot Deployment](#net-pilot-deployment)
- [Docker Deployment](#docker-deployment)
- [Docker Compose Deployment](#docker-compose-deployment)
- [Environment Variables](#environment-variables)
- [Health Checks](#health-checks)
- [Production Considerations](#production-considerations)
- [Troubleshooting](#troubleshooting)
- [Rollback Procedure](#rollback-procedure)

---

## Prerequisites

Before deploying either pilot, ensure you have:

- Docker and Docker Compose installed
- PostgreSQL database accessible (for .NET pilot)
- MySQL database accessible (for Node.js pilot)
- Network access to target deployment environment
- Appropriate environment variables configured

---

## Node.js Pilot Deployment

### Local Development

```bash
# Navigate to Node.js pilot directory
cd piloto-NodeJs/api

# Install dependencies
npm install

# Set environment variables
export DB_HOST=localhost
export DB_PORT=3306
export DB_USER=app
export DB_PASSWORD=app
export DB_NAME=vacations
export PORT=3000

# Run database migrations if needed
npm run migrate

# Start application
npm start
```

### Docker Deployment

```bash
# Build Docker image
docker build -t vacation-api-nodejs:latest -f piloto-NodeJs/api/Dockerfile piloto-NodeJs/api

# Run container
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

## .NET Pilot Deployment

### Local Development

```bash
# Navigate to .NET pilot directory
cd piloto-Net/src/Api

# Restore dependencies
dotnet restore

# Set environment variables
export CONNECTIONSTRINGS__DEFAULTCONNECTION="Host=localhost;Database=vacations;Username=app;Password=app"
export ASPNETCORE_URLS="http://+:5000"

# Run application
dotnet run
```

### Docker Deployment

```bash
# Build Docker image
docker build -t vacation-api-dotnet:latest -f piloto-Net/Dockerfile piloto-Net

# Run container
docker run -d \
  --name vacation-dotnet \
  -p 5000:5000 \
  -e CONNECTIONSTRINGS__DEFAULTCONNECTION="Host=postgres;Database=vacations;Username=app;Password=app" \
  vacation-api-dotnet:latest
```

---

## Docker Compose Deployment

Using docker-compose simplifies multi-container deployment.

```bash
# Start all services (databases + APIs)
docker-compose up -d

# View logs
docker-compose logs -f

# Stop all services
docker-compose down

# Stop and remove volumes (clean restart)
docker-compose down -v
```

---

## Environment Variables

### Node.js Pilot

| Variable | Description | Default |
|----------|-------------|---------|
| `DB_HOST` | MySQL host address | `localhost` |
| `DB_PORT` | MySQL port | `3306` |
| `DB_USER` | Database username | `app` |
| `DB_PASSWORD` | Database password | `app` |
| `DB_NAME` | Database name | `vacations` |
| `PORT` | HTTP server port | `3000` |
| `NODE_ENV` | Environment (development/production) | `development` |
| `DB_SYNC` | Auto-sync schema (1=enabled) | `0` |

### .NET Pilot

| Variable | Description | Default |
|----------|-------------|---------|
| `CONNECTIONSTRINGS__DEFAULTCONNECTION` | PostgreSQL connection string | - |
| `ASPNETCORE_URLS` | HTTP listener URLs | `http://+:5000` |
| `ASPNETCORE_ENVIRONMENT` | Environment (Development/Production) | `Production` |

---

## Health Checks

Both pilots expose health check endpoints for monitoring.

### Node.js Health Check

```bash
curl http://localhost:3000/health

# Response:
# {"ok":true,"service":"vacation-api","uptime":"125 seconds"}
```

### .NET Health Check

```bash
curl http://localhost:5000/health

# Response:
# {"ok":true,"timestamp":"2025-10-01T12:00:00Z"}
```

---

## Production Considerations

- Use environment-specific configuration files
- Enable HTTPS/TLS in production
- Configure appropriate logging levels
- Set up monitoring and alerting
- Implement database backup strategy
- Use secrets management for credentials
- Configure reverse proxy (nginx, etc.)
- Enable rate limiting

---

## Troubleshooting

### Connection Issues

```bash
# Test database connectivity
docker exec -it <container-name> /bin/sh
# From inside container, test DB connection
```

### View Logs

```bash
# Node.js logs
docker logs vacation-nodejs -f

# .NET logs
docker logs vacation-dotnet -f
```

### Restart Services

```bash
# Restart Node.js pilot
docker restart vacation-nodejs

# Restart .NET pilot
docker restart vacation-dotnet
```

---

## Rollback Procedure

1. Stop current version: `docker stop <container-name>`
2. Start previous version: `docker start <previous-container-name>`
3. Verify health check: `curl http://localhost:<port>/health`
4. Check logs for errors

---

For more information, see:
- [Testing Guide](./TESTING.md)
- [Architecture Overview](../architecture/OVERVIEW.md)
