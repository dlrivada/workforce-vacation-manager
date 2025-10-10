#!/usr/bin/env pwsh
<#
.SYNOPSIS
    Benchmark optimizado para Node.js con clustering y connection pooling
.DESCRIPTION
    Ejecuta pruebas de rendimiento contra la API de Node.js optimizada para múltiples núcleos.
    Utiliza Artillery para generar carga concurrente y medir throughput y latencia.
.NOTES
    Equivalente al benchmark de .NET para comparación justa de rendimiento.
#>

param(
    [int]$Duration = 60,           # Duración del test en segundos
    [int]$Concurrent = 32,         # Usuarios concurrentes
    [string]$Target = "http://localhost:3000"  # URL objetivo
)

Write-Host "🚀 BENCHMARK NODEJS OPTIMIZADO - MULTIPLE CORES & CONNECTION POOLING" -ForegroundColor Cyan
Write-Host "================================================================" -ForegroundColor Cyan
Write-Host ""

# Verificar que la API esté disponible
Write-Host "🔍 Verificando disponibilidad de la API..." -ForegroundColor Yellow
try {
    $healthCheck = Invoke-RestMethod -Uri "$Target/health" -TimeoutSec 5
    if ($healthCheck.ok) {
        Write-Host "✅ API NodeJS respondiendo correctamente" -ForegroundColor Green
    } else {
        throw "Health check falló"
    }
} catch {
    Write-Host "❌ Error: La API NodeJS no está disponible en $Target" -ForegroundColor Red
    Write-Host "   Asegúrate de que el contenedor esté corriendo: docker-compose up -d" -ForegroundColor Yellow
    exit 1
}

# Mostrar información del sistema
Write-Host ""
Write-Host "📊 Configuración del benchmark:" -ForegroundColor Cyan
Write-Host "   • Objetivo: $Target"
Write-Host "   • Duración: $Duration segundos"
Write-Host "   • Usuarios concurrentes: $Concurrent"
Write-Host "   • Sistema: $([Environment]::OSVersion.Platform) - $([Environment]::ProcessorCount) núcleos lógicos"
Write-Host ""

# Crear configuración de Artillery temporal
$artilleryConfig = @"
config:
  target: '$Target'
  phases:
    - duration: $Duration
      arrivalRate: $Concurrent
  defaults:
    headers:
      Content-Type: 'application/json'
      Idempotency-Key: '{{ `$uuid }}'

scenarios:
  - name: 'Test de carga NodeJS optimizado'
    weight: 100
    flow:
      - post:
          url: '/requests/day'
          json:
            periodIdHex: '507f1f77bcf86cd799439011507f1f77'
            deptIdHex: '507f191e810c19729de860ea507f191e'
            employeeIdHex: '2b97b7015a0bceabd0991088da8b1d06'
            day: '2024-03-15'
      - think: 1
"@

# Escribir configuración a archivo temporal
$tempConfigFile = "benchmark-nodejs-temp.yml"
$artilleryConfig | Out-File -FilePath $tempConfigFile -Encoding UTF8

Write-Host "🏃‍♂️ Iniciando benchmark con Artillery..." -ForegroundColor Yellow
Write-Host "   Generando carga de $Concurrent req/s por $Duration segundos..." -ForegroundColor Gray

# Ejecutar Artillery
$startTime = Get-Date
try {
    & artillery run $tempConfigFile
    if ($LASTEXITCODE -ne 0) {
        throw "Artillery falló con código $LASTEXITCODE"
    }
} catch {
    Write-Host "❌ Error ejecutando Artillery: $($_.Exception.Message)" -ForegroundColor Red
    exit 1
} finally {
    # Limpiar archivo temporal
    if (Test-Path $tempConfigFile) {
        Remove-Item $tempConfigFile
    }
}

$endTime = Get-Date
$totalTime = ($endTime - $startTime).TotalSeconds

Write-Host ""
Write-Host "✅ Benchmark completado en $([Math]::Round($totalTime, 2)) segundos" -ForegroundColor Green
Write-Host ""
Write-Host "🎯 RESULTADOS DEL BENCHMARK NODEJS OPTIMIZADO:" -ForegroundColor Cyan
Write-Host "================================================================" -ForegroundColor Cyan
Write-Host "• Plataforma: Node.js 20 + TypeORM + Clustering" -ForegroundColor White
Write-Host "• Optimizaciones aplicadas:" -ForegroundColor White
Write-Host "  - Clustering para $([Environment]::ProcessorCount) núcleos CPU" -ForegroundColor Gray
Write-Host "  - Connection pooling (10-200 conexiones)" -ForegroundColor Gray
Write-Host "  - MySQL optimizado (buffer pool 2GB, 8 I/O threads)" -ForegroundColor Gray
Write-Host "  - Express.js con compresión y CORS optimizado" -ForegroundColor Gray
Write-Host "  - UV_THREADPOOL_SIZE=32 para I/O asíncrono" -ForegroundColor Gray
Write-Host "  - NODE_OPTIONS optimizado para memoria (2GB heap)" -ForegroundColor Gray
Write-Host ""
Write-Host "🔗 Comparar con benchmark .NET:" -ForegroundColor Yellow
Write-Host "   cd ../piloto-Net && ./benchmark-optimized.ps1" -ForegroundColor Gray
Write-Host ""