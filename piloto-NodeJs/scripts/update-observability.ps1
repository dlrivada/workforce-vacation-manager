# scripts/update-observability.ps1
# Script para actualizar servicios de observabilidad con nuevas configuraciones

param(
    [switch]$RestartAll,        # Reiniciar todos los servicios
    [switch]$SkipBuild         # Saltar rebuild del API
)

$ErrorActionPreference = "Stop"

Write-Host "🔧 ACTUALIZANDO CONFIGURACIÓN DE OBSERVABILIDAD" -ForegroundColor Cyan
Write-Host "=================================================" -ForegroundColor Cyan

# Parar servicios de observabilidad
Write-Host "⏹️  Deteniendo servicios de observabilidad..." -ForegroundColor Yellow
docker-compose stop grafana prometheus mysql-exporter

if ($RestartAll) {
    Write-Host "⏹️  Deteniendo todos los servicios..." -ForegroundColor Yellow
    docker-compose down
}

# Rebuild API si es necesario
if (-not $SkipBuild) {
    Write-Host "🔨 Instalando dependencias del API..." -ForegroundColor Yellow
    Push-Location api
    try {
        npm install
        Write-Host "✅ Dependencias instaladas" -ForegroundColor Green
    } catch {
        Write-Host "⚠️  Error instalando dependencias: $_" -ForegroundColor Red
    }
    Pop-Location
    
    Write-Host "🔨 Rebuilding API container..." -ForegroundColor Yellow
    docker-compose build --no-cache api
}

# Levantar servicios de observabilidad
Write-Host "🚀 Iniciando servicios de observabilidad..." -ForegroundColor Green

if ($RestartAll) {
    docker-compose up -d
} else {
    docker-compose up -d grafana prometheus mysql-exporter
}

# Esperar que los servicios estén listos
Write-Host "⏳ Esperando que los servicios estén listos..." -ForegroundColor Yellow
Start-Sleep 10

# Verificar que los servicios están funcionando
Write-Host "🔍 Verificando servicios..." -ForegroundColor Cyan

$services = @{
    "Grafana" = "http://localhost:3001/api/health"
    "Prometheus" = "http://localhost:9090/-/healthy" 
    "API" = "http://localhost:3000/health"
}

foreach ($service in $services.GetEnumerator()) {
    try {
        $response = Invoke-RestMethod $service.Value -TimeoutSec 10 -ErrorAction Stop
        Write-Host "  ✅ $($service.Key): OK" -ForegroundColor Green
    } catch {
        Write-Host "  ❌ $($service.Key): ERROR - $($service.Value)" -ForegroundColor Red
    }
}

Write-Host ""
Write-Host "🎉 OBSERVABILIDAD ACTUALIZADA" -ForegroundColor Green
Write-Host ""
Write-Host "🔗 Enlaces disponibles:" -ForegroundColor Cyan
Write-Host "   📊 Grafana:       http://localhost:3001 (admin/admin)" -ForegroundColor Gray
Write-Host "   📈 Prometheus:    http://localhost:9090" -ForegroundColor Gray
Write-Host "   🔍 Jaeger:        http://localhost:16686" -ForegroundColor Gray
Write-Host "   🚀 API:           http://localhost:3000" -ForegroundColor Gray
Write-Host ""
Write-Host "📋 Dashboards disponibles en Grafana:" -ForegroundColor Yellow
Write-Host "   • Vacation System - Benchmark Monitor" -ForegroundColor Gray
Write-Host "   • Vacation API - Performance & Artillery Metrics" -ForegroundColor Gray
Write-Host ""
Write-Host "💡 Para benchmarks con observabilidad:" -ForegroundColor Cyan
Write-Host "   pwsh .\scripts\benchmark-with-observability.ps1 -CollectObservability" -ForegroundColor Gray