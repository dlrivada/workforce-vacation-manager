#!/usr/bin/env pwsh
<#
.SYNOPSIS
    Benchmark simple y directo para Node.js
#>

param(
    [int]$Requests = 1000,         # Número total de requests
    [int]$Concurrent = 32,         # Workers concurrentes
    [string]$Target = "http://localhost:3000"
)

Write-Host "🚀 BENCHMARK NODEJS OPTIMIZADO - SIMPLE VERSION" -ForegroundColor Cyan
Write-Host "===============================================" -ForegroundColor Cyan

# Verificar API
try {
    $healthCheck = Invoke-RestMethod -Uri "$Target/health" -TimeoutSec 5
    Write-Host "✅ API NodeJS disponible" -ForegroundColor Green
} catch {
    Write-Host "❌ API no disponible" -ForegroundColor Red
    exit 1
}

# Configuración
$endpoint = "$Target/requests/day"
$headers = @{ "Content-Type" = "application/json" }
$body = @{
    periodIdHex = "507f1f77bcf86cd799439011507f1f77"
    deptIdHex = "507f191e810c19729de860ea507f191e"
    employeeIdHex = "2b97b7015a0bceabd0991088da8b1d06"
    day = "2024-03-15"
} | ConvertTo-Json

Write-Host ""
Write-Host "📊 Ejecutando $Requests requests con $Concurrent workers concurrentes..." -ForegroundColor Yellow

$startTime = Get-Date
$requestsPerWorker = [Math]::Floor($Requests / $Concurrent)
$completed = 0
$errors = 0
$responseTimes = @()

# Función de worker sincronizada
$workerFunction = {
    param($endpoint, $headers, $body, $count)
    
    $localCompleted = 0
    $localErrors = 0
    $localTimes = @()
    
    for ($i = 0; $i -lt $count; $i++) {
        try {
            $start = Get-Date
            $null = Invoke-RestMethod -Uri $endpoint -Method Post -Headers $headers -Body $body -ErrorAction Stop
            $end = Get-Date
            
            $responseTime = ($end - $start).TotalMilliseconds
            $localTimes += $responseTime
            $localCompleted++
        } catch {
            $localErrors++
            Write-Verbose "Request failed: $($_.Exception.Message)"
        }
    }
    
    return @{
        Completed = $localCompleted
        Errors = $localErrors
        Times = $localTimes
    }
}

# Ejecutar workers
$jobs = @()
for ($i = 0; $i -lt $Concurrent; $i++) {
    $job = Start-Job -ScriptBlock $workerFunction -ArgumentList $endpoint, $headers, $body, $requestsPerWorker
    $jobs += $job
}

# Recopilar resultados
$jobs | Wait-Job | Out-Null

foreach ($job in $jobs) {
    $result = Receive-Job $job
    $completed += $result.Completed
    $errors += $result.Errors
    $responseTimes += $result.Times
    Remove-Job $job
}

$endTime = Get-Date
$duration = ($endTime - $startTime).TotalSeconds
$rps = [Math]::Round($completed / $duration, 2)

# Calcular estadísticas de latencia
if ($responseTimes.Count -gt 0) {
    $avgLatency = [Math]::Round(($responseTimes | Measure-Object -Average).Average, 2)
    $minLatency = [Math]::Round(($responseTimes | Measure-Object -Minimum).Minimum, 2)
    $maxLatency = [Math]::Round(($responseTimes | Measure-Object -Maximum).Maximum, 2)
    
    $sorted = $responseTimes | Sort-Object
    $count = $sorted.Count
    $p95 = [Math]::Round($sorted[[Math]::Floor($count * 0.95)], 2)
} else {
    $avgLatency = $minLatency = $maxLatency = $p95 = 0
}

Write-Host ""
Write-Host "✅ RESULTADOS - NODE.JS OPTIMIZADO:" -ForegroundColor Green
Write-Host "=================================" -ForegroundColor Green
Write-Host "• Requests completados: $completed" -ForegroundColor White
Write-Host "• Requests por segundo: $rps RPS" -ForegroundColor Yellow
Write-Host "• Errores: $errors" -ForegroundColor $(if ($errors -eq 0) { "Green" } else { "Red" })
Write-Host "• Duración: $([Math]::Round($duration, 2)) segundos" -ForegroundColor White
Write-Host ""
Write-Host "• Latencia promedio: $avgLatency ms" -ForegroundColor White
Write-Host "• Latencia mínima: $minLatency ms" -ForegroundColor White
Write-Host "• Latencia máxima: $maxLatency ms" -ForegroundColor White
Write-Host "• Latencia P95: $p95 ms" -ForegroundColor White
Write-Host ""
Write-Host "🔧 Optimizaciones: Clustering + Connection Pooling + MySQL tuning" -ForegroundColor Cyan
Write-Host ""