#!/usr/bin/env pwsh
<#
.SYNOPSIS
    Benchmark simple de Node.js usando PowerShell puro para evitar problemas con Artillery
.DESCRIPTION
    Ejecuta pruebas de rendimiento usando Invoke-RestMethod de PowerShell para medir el throughput real
#>

param(
    [int]$Duration = 60,           # Duración del test en segundos
    [int]$Concurrent = 32,         # Usuarios concurrentes
    [string]$Target = "http://localhost:3000"  # URL objetivo
)

Write-Host "🚀 BENCHMARK NODEJS OPTIMIZADO - POWERSHELL EDITION" -ForegroundColor Cyan
Write-Host "==================================================" -ForegroundColor Cyan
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
    exit 1
}

# Configuración
$endpoint = "$Target/requests/day"
$headers = @{
    "Content-Type" = "application/json"
    "Idempotency-Key" = "benchmark-test"
}
$body = @{
    periodIdHex = "507f1f77bcf86cd799439011507f1f77"
    deptIdHex = "507f191e810c19729de860ea507f191e"
    employeeIdHex = "2b97b7015a0bceabd0991088da8b1d06"
    day = "2024-03-15"
} | ConvertTo-Json

Write-Host ""
Write-Host "📊 Configuración del benchmark:" -ForegroundColor Cyan
Write-Host "   • Objetivo: $Target"
Write-Host "   • Duración: $Duration segundos"
Write-Host "   • Workers concurrentes: $Concurrent"
Write-Host "   • Sistema: $([Environment]::ProcessorCount) núcleos lógicos"
Write-Host ""

# Script de worker
$workerScript = {
    param($endpoint, $headers, $body, $duration)
    
    $results = @{
        Requests = 0
        Errors = 0
        TotalTime = 0
        ResponseTimes = @()
    }
    
    $endTime = (Get-Date).AddSeconds($duration)
    
    while ((Get-Date) -lt $endTime) {
        try {
            $start = Get-Date
            $response = Invoke-RestMethod -Uri $endpoint -Method Post -Headers $headers -Body $body -ErrorAction Stop
            $end = Get-Date
            
            $responseTime = ($end - $start).TotalMilliseconds
            $results.ResponseTimes += $responseTime
            $results.TotalTime += $responseTime
            $results.Requests++
            
        } catch {
            $results.Errors++
            Write-Verbose "Request failed: $($_.Exception.Message)"
        }
        
        # Pequeña pausa para evitar saturar completamente el sistema
        Start-Sleep -Milliseconds 1
    }
    
    return $results
}

Write-Host "🏃‍♂️ Iniciando benchmark con $Concurrent workers..." -ForegroundColor Yellow
$startTime = Get-Date

# Crear y ejecutar workers concurrentes
$jobs = @()
for ($i = 1; $i -le $Concurrent; $i++) {
    $job = Start-Job -ScriptBlock $workerScript -ArgumentList $endpoint, $headers, $body, $Duration
    $jobs += $job
}

# Esperar a que terminen todos los trabajos
Write-Host "   Esperando $Duration segundos..." -ForegroundColor Gray
$jobs | Wait-Job | Out-Null

# Recopilar resultados
$totalRequests = 0
$totalErrors = 0
$allResponseTimes = @()

foreach ($job in $jobs) {
    $result = Receive-Job $job
    $totalRequests += $result.Requests
    $totalErrors += $result.Errors
    $allResponseTimes += $result.ResponseTimes
    Remove-Job $job
}

$endTime = Get-Date
$actualDuration = ($endTime - $startTime).TotalSeconds

# Calcular estadísticas
$successfulRequests = $totalRequests - $totalErrors
$rps = [Math]::Round($successfulRequests / $actualDuration, 2)
$errorRate = if ($totalRequests -gt 0) { [Math]::Round(($totalErrors / $totalRequests) * 100, 2) } else { 0 }

if ($allResponseTimes.Count -gt 0) {
    $avgLatency = [Math]::Round(($allResponseTimes | Measure-Object -Average).Average, 2)
    $minLatency = [Math]::Round(($allResponseTimes | Measure-Object -Minimum).Minimum, 2)
    $maxLatency = [Math]::Round(($allResponseTimes | Measure-Object -Maximum).Maximum, 2)
    
    # Calcular percentiles
    $sortedTimes = $allResponseTimes | Sort-Object
    $count = $sortedTimes.Count
    $p50 = [Math]::Round($sortedTimes[[Math]::Floor($count * 0.5)], 2)
    $p95 = [Math]::Round($sortedTimes[[Math]::Floor($count * 0.95)], 2)
    $p99 = [Math]::Round($sortedTimes[[Math]::Floor($count * 0.99)], 2)
} else {
    $avgLatency = $minLatency = $maxLatency = $p50 = $p95 = $p99 = 0
}

Write-Host ""
Write-Host "✅ Benchmark completado en $([Math]::Round($actualDuration, 2)) segundos" -ForegroundColor Green
Write-Host ""
Write-Host "🎯 RESULTADOS DEL BENCHMARK NODEJS OPTIMIZADO:" -ForegroundColor Cyan
Write-Host "================================================================" -ForegroundColor Cyan
Write-Host "• Plataforma: Node.js 20 + TypeORM + Clustering" -ForegroundColor White
Write-Host ""
Write-Host "📈 MÉTRICAS DE RENDIMIENTO:" -ForegroundColor Yellow
Write-Host "   • Requests exitosos: $successfulRequests" -ForegroundColor White
Write-Host "   • Requests por segundo: $rps RPS" -ForegroundColor Green
Write-Host "   • Errores: $totalErrors ($errorRate%)" -ForegroundColor $(if ($totalErrors -eq 0) { "Green" } else { "Red" })
Write-Host "   • Duración real: $([Math]::Round($actualDuration, 2))s" -ForegroundColor White
Write-Host ""
Write-Host "⏱️  LATENCIAS (ms):" -ForegroundColor Yellow
Write-Host "   • Promedio: $avgLatency ms" -ForegroundColor White
Write-Host "   • Mínima: $minLatency ms" -ForegroundColor White
Write-Host "   • Máxima: $maxLatency ms" -ForegroundColor White
Write-Host "   • P50 (mediana): $p50 ms" -ForegroundColor White
Write-Host "   • P95: $p95 ms" -ForegroundColor White
Write-Host "   • P99: $p99 ms" -ForegroundColor White
Write-Host ""
Write-Host "🔧 OPTIMIZACIONES APLICADAS:" -ForegroundColor Cyan
Write-Host "   • Clustering para $([Environment]::ProcessorCount) núcleos CPU" -ForegroundColor Gray
Write-Host "   • Connection pooling (10-200 conexiones)" -ForegroundColor Gray
Write-Host "   • MySQL optimizado (buffer pool 2GB, 8 I/O threads)" -ForegroundColor Gray
Write-Host "   • Express.js con compresión y CORS optimizado" -ForegroundColor Gray
Write-Host "   • UV_THREADPOOL_SIZE=32 para I/O asíncrono" -ForegroundColor Gray
Write-Host "   • NODE_OPTIONS optimizado para memoria (2GB heap)" -ForegroundColor Gray
Write-Host ""
Write-Host "🔗 Comparar con .NET optimizado:" -ForegroundColor Yellow
Write-Host "   cd ../piloto-Net && ./benchmark-optimized.ps1" -ForegroundColor Gray
Write-Host ""