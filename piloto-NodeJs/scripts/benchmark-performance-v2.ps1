# scripts/benchmark-performance-v2.ps1
# Benchmark mejorado del piloto de vacaciones
# Usa fechas rotativas para evitar conflictos de slots

$ErrorActionPreference = "Stop"

# ========== Configuración ==========
$BASE_URL = "http://localhost:3000"
$PERIOD = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"
$DEPT = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb"

# Pool de fechas para rotar y evitar conflictos (octubre 2025)
$DATE_POOL = @(
    "2025-10-15", "2025-10-16", "2025-10-17", "2025-10-18", "2025-10-19",
    "2025-10-20", "2025-10-21", "2025-10-22", "2025-10-23", "2025-10-24",
    "2025-10-25", "2025-10-26", "2025-10-27", "2025-10-28", "2025-10-29"
)

# Configuración de pruebas de carga progresiva
$LOAD_TESTS = @(
    @{ Name="Baseline"; Users=1; Duration=30; },
    @{ Name="Light Load"; Users=5; Duration=45; },
    @{ Name="Medium Load"; Users=10; Duration=60; },
    @{ Name="Heavy Load"; Users=20; Duration=90; },
    @{ Name="Stress Test"; Users=35; Duration=120; }
)

# ========== Utilidades ==========
function Write-Section($title) {
    Write-Host "`n" ("=" * 70) -ForegroundColor Cyan
    Write-Host " $title " -ForegroundColor Yellow
    Write-Host ("=" * 70) -ForegroundColor Cyan
}

function Write-Metric($name, $value, $unit = "") {
    Write-Host ("{0,-35}: {1} {2}" -f $name, $value, $unit) -ForegroundColor Green
}

function Get-ContainerStats($containerName) {
    try {
        $stats = docker stats $containerName --no-stream --format "{{.CPUPerc}}\t{{.MemUsage}}\t{{.MemPerc}}" 2>$null
        if ($stats) {
            $data = $stats -split '\t'
            return @{
                CPU = [double]($data[0] -replace '%', '')
                MemUsage = $data[1]
                MemPerc = [double]($data[2] -replace '%', '')
            }
        }
    } catch {
        Write-Verbose "Could not retrieve container stats: $($_.Exception.Message)"
    }
    return $null
}

function Get-SystemResources {
    $containers = @("vacations-pilot-api-1", "vacations-pilot-mysql-1")
    $resources = @{}
    
    foreach ($container in $containers) {
        $stats = Get-ContainerStats $container
        if ($stats) {
            $resources[$container] = $stats
        }
    }
    return $resources
}

function Show-ResourceUsage($resources, $title = "Resource Usage") {
    Write-Host "`n--- $title ---" -ForegroundColor Yellow
    foreach ($container in $resources.Keys) {
        $stats = $resources[$container]
        $name = $container -replace 'vacations-pilot-', '' -replace '-1', ''
        Write-Host ("  {0}: CPU {1}% | Memory {2} ({3}%)" -f $name.ToUpper(), $stats.CPU, $stats.MemUsage, $stats.MemPerc) -ForegroundColor White
    }
}

function Test-APIHealth {
    try {
        $response = Invoke-WebRequest -Uri "$BASE_URL/health" -Method GET -TimeoutSec 5 -ErrorAction Stop
        return ($response.StatusCode -eq 200)
    } catch {
        return $false
    }
}

function Get-DatabaseMetrics {
    try {
        $queries = @{
            "total_slots" = "SELECT COUNT(*) FROM day_slots;"
            "allocated_slots" = "SELECT COUNT(*) FROM day_slots WHERE status='ALLOCATED';"
            "available_slots" = "SELECT COUNT(*) FROM day_slots WHERE status='AVAILABLE';"
            "audit_events" = "SELECT COUNT(*) FROM audit_events;"
        }
        
        $results = @{}
        foreach ($key in $queries.Keys) {
            $query = $queries[$key]
            $result = docker exec vacations-pilot-mysql-1 mysql -u root -proot vacations -N -e "$query" 2>$null
            if ($result) {
                $results[$key] = [int]$result.Trim()
            }
        }
        
        return $results
    } catch {
        return @{}
    }
}

function Start-LoadTest($testConfig) {
    Write-Section "Load Test: $($testConfig.Name)"
    Write-Host "Configuración: $($testConfig.Users) usuarios concurrentes por $($testConfig.Duration) segundos" -ForegroundColor Cyan
    
    # Reset datos antes del test
    Write-Host "`nReseteando datos..." -ForegroundColor Yellow
    & ".\scripts\reset-test-data.ps1" | Out-Null
    
    # Recursos baseline
    Start-Sleep 2
    $baselineResources = Get-SystemResources
    Show-ResourceUsage $baselineResources "Baseline"
    
    # Preparar jobs de carga
    $jobs = @()
    
    Write-Host "`nIniciando carga de $($testConfig.Users) usuarios..." -ForegroundColor Green
    
    for ($i = 1; $i -le $testConfig.Users; $i++) {
        $jobs += Start-Job -ScriptBlock {
            param($baseUrl, $period, $dept, $datePool, $duration, $userId)
            
            $endTime = (Get-Date).AddSeconds($duration)
            $requests = 0
            $successes = 0
            $errors = 0
            $totalResponseTime = 0
            $status200 = 0
            $status409 = 0
            $statusOther = 0
            
            while ((Get-Date) -lt $endTime) {
                try {
                    $employeeId = [Guid]::NewGuid().ToString("N")
                    
                    # Rotar fechas para evitar conflictos constantes
                    $dateIndex = $requests % $datePool.Count
                    $testDate = $datePool[$dateIndex]
                    
                    $body = @{
                        periodIdHex = $period
                        deptIdHex = $dept
                        employeeIdHex = $employeeId
                        day = $testDate
                    } | ConvertTo-Json
                    
                    $stopwatch = [System.Diagnostics.Stopwatch]::StartNew()
                    $response = Invoke-WebRequest -Uri "$baseUrl/requests/day" -Method POST -Body $body -ContentType "application/json" -TimeoutSec 10 -ErrorAction Stop
                    $stopwatch.Stop()
                    
                    $requests++
                    $totalResponseTime += $stopwatch.ElapsedMilliseconds
                    
                    if ($response.StatusCode -eq 200) {
                        $successes++
                        $status200++
                    } elseif ($response.StatusCode -eq 409) {
                        $status409++
                    } else {
                        $statusOther++
                    }
                } catch {
                    $requests++
                    $errors++
                    if ($stopwatch) { 
                        $stopwatch.Stop()
                        $totalResponseTime += $stopwatch.ElapsedMilliseconds 
                    }
                }
                
                # Pausa variable según carga
                $pauseMs = switch ($testConfig.Users) {
                    {$_ -le 5} { Get-Random -Minimum 50 -Maximum 200 }
                    {$_ -le 10} { Get-Random -Minimum 20 -Maximum 100 }
                    {$_ -le 20} { Get-Random -Minimum 10 -Maximum 50 }
                    default { Get-Random -Minimum 5 -Maximum 25 }
                }
                Start-Sleep -Milliseconds ([int]$pauseMs)
            }
            
            return @{
                UserId = $userId
                Requests = $requests
                Successes = $successes
                Errors = $errors
                Status200 = $status200
                Status409 = $status409
                StatusOther = $statusOther
                AvgResponseTime = if ($requests -gt 0) { [math]::Round($totalResponseTime / $requests, 2) } else { 0 }
            }
        } -ArgumentList $BASE_URL, $PERIOD, $DEPT, $DATE_POOL, $testConfig.Duration, $i
    }
    
    # Monitoreo de recursos durante el test
    $resourceHistory = @()
    $monitorJob = Start-Job -ScriptBlock {
        param($duration)
        
        $endTime = (Get-Date).AddSeconds($duration)
        $measurements = @()
        
        while ((Get-Date) -lt $endTime) {
            try {
                # API Stats
                $apiStats = docker stats vacations-pilot-api-1 --no-stream --format "{{.CPUPerc}}\t{{.MemPerc}}" 2>$null
                $dbStats = docker stats vacations-pilot-mysql-1 --no-stream --format "{{.CPUPerc}}\t{{.MemPerc}}" 2>$null
                
                if ($apiStats -and $dbStats) {
                    $apiData = $apiStats -split '\t'
                    $dbData = $dbStats -split '\t'
                    
                    $measurements += @{
                        Timestamp = Get-Date
                        ApiCpu = [double]($apiData[0] -replace '%', '')
                        ApiMem = [double]($apiData[1] -replace '%', '')
                        DbCpu = [double]($dbData[0] -replace '%', '')
                        DbMem = [double]($dbData[1] -replace '%', '')
                    }
                }
            } catch {
                Write-Host "Warning: Could not collect monitoring metrics - $($_.Exception.Message)" -ForegroundColor Yellow
            }
            
            Start-Sleep 3
        }
        
        return $measurements
    } -ArgumentList $testConfig.Duration
    
    # Mostrar progreso
    $progressSeconds = 0
    while ($progressSeconds -lt $testConfig.Duration) {
        Start-Sleep 15
        $progressSeconds += 15
        $percent = [math]::Min(100, [math]::Round(($progressSeconds / $testConfig.Duration) * 100, 1))
        Write-Host ("  Progreso: {0}% ({1}/{2}s)" -f $percent, $progressSeconds, $testConfig.Duration) -ForegroundColor Gray
        
        # Mostrar recursos cada 30 segundos
        if ($progressSeconds % 30 -eq 0) {
            $currentResources = Get-SystemResources
            Show-ResourceUsage $currentResources "Current"
        }
    }
    
    Write-Host "`nFinalizando test..." -ForegroundColor Yellow
    
    # Recoger resultados
    Wait-Job -Job $jobs | Out-Null
    $loadResults = $jobs | Receive-Job
    $jobs | Remove-Job | Out-Null
    
    Wait-Job -Job $monitorJob | Out-Null
    $resourceHistory = Receive-Job -Job $monitorJob
    Remove-Job -Job $monitorJob | Out-Null
    
    # Recursos finales
    Start-Sleep 2
    $finalResources = Get-SystemResources
    
    # Análisis de resultados
    $totalRequests = ($loadResults | Measure-Object -Property Requests -Sum).Sum
    $totalErrors = ($loadResults | Measure-Object -Property Errors -Sum).Sum
    $total200 = ($loadResults | Measure-Object -Property Status200 -Sum).Sum
    $total409 = ($loadResults | Measure-Object -Property Status409 -Sum).Sum
    $totalOther = ($loadResults | Measure-Object -Property StatusOther -Sum).Sum
    
    $avgResponseTime = ($loadResults | Measure-Object -Property AvgResponseTime -Average).Average
    $rps = if ($testConfig.Duration -gt 0) { [math]::Round($totalRequests / $testConfig.Duration, 2) } else { 0 }
    $successRate = if ($totalRequests -gt 0) { [math]::Round(($total200 / $totalRequests) * 100, 2) } else { 0 }
    
    # Análisis de recursos
    $maxCpuApi = 0; $maxCpuDb = 0; $maxMemApi = 0; $maxMemDb = 0
    foreach ($measurement in $resourceHistory) {
        $maxCpuApi = [math]::Max($maxCpuApi, $measurement.ApiCpu)
        $maxMemApi = [math]::Max($maxMemApi, $measurement.ApiMem)
        $maxCpuDb = [math]::Max($maxCpuDb, $measurement.DbCpu)
        $maxMemDb = [math]::Max($maxMemDb, $measurement.DbMem)
    }
    
    # Métricas de BD
    $dbMetrics = Get-DatabaseMetrics
    
    Write-Section "Resultados: $($testConfig.Name)"
    
    Write-Host "`n--- Rendimiento ---" -ForegroundColor Yellow
    Write-Metric "Total Requests" $totalRequests
    Write-Metric "HTTP 200 (Success)" $total200
    Write-Metric "HTTP 409 (Conflict)" $total409  
    Write-Metric "HTTP Errors" ($totalErrors + $totalOther)
    Write-Metric "Success Rate" "$successRate%"
    Write-Metric "Requests per Second" "$rps req/s"
    Write-Metric "Avg Response Time" "$([math]::Round($avgResponseTime, 2)) ms"
    
    Write-Host "`n--- Picos de Recursos ---" -ForegroundColor Yellow
    Write-Metric "Max CPU API" "$([math]::Round($maxCpuApi, 1))%"
    Write-Metric "Max Memory API" "$([math]::Round($maxMemApi, 1))%"
    Write-Metric "Max CPU Database" "$([math]::Round($maxCpuDb, 1))%"
    Write-Metric "Max Memory Database" "$([math]::Round($maxMemDb, 1))%"
    
    Show-ResourceUsage $finalResources "Final"
    
    if ($dbMetrics.Count -gt 0) {
        Write-Host "`n--- Base de Datos ---" -ForegroundColor Yellow
        Write-Metric "Slots Asignados" $dbMetrics.allocated_slots
        Write-Metric "Eventos de Auditoría" $dbMetrics.audit_events
    }
    
    # Determinar si el sistema falló
    $systemFailed = ($successRate -lt 50) -or ($avgResponseTime -gt 3000) -or ($maxCpuApi -gt 85) -or ($maxCpuDb -gt 85)
    
    return @{
        TestName = $testConfig.Name
        Users = $testConfig.Users
        Duration = $testConfig.Duration
        TotalRequests = $totalRequests
        HTTP200 = $total200
        HTTP409 = $total409
        HTTPErrors = ($totalErrors + $totalOther)
        SuccessRate = $successRate
        RPS = $rps
        AvgResponseTime = $avgResponseTime
        MaxCpuApi = $maxCpuApi
        MaxMemApi = $maxMemApi
        MaxCpuDb = $maxCpuDb
        MaxMemDb = $maxMemDb
        SystemFailed = $systemFailed
        DbMetrics = $dbMetrics
    }
}

# ========== MAIN EXECUTION ==========
Write-Section "🚀 BENCHMARK MEJORADO - PILOTO VACACIONES"
Write-Host "Análisis de rendimiento con fechas rotativas..." -ForegroundColor Cyan

# Verificar sistema
Write-Host "`nVerificando sistema..." -ForegroundColor Yellow
if (-not (Test-APIHealth)) {
    Write-Host "❌ ERROR: La API no está respondiendo." -ForegroundColor Red
    exit 1
}
Write-Host "✅ Sistema operativo" -ForegroundColor Green

# Test de respuesta individual
Write-Host "`nTest de respuesta individual..." -ForegroundColor Yellow
$employeeId = [Guid]::NewGuid().ToString("N")
$body = @{
    periodIdHex = $PERIOD
    deptIdHex = $DEPT
    employeeIdHex = $employeeId
    day = $DATE_POOL[0]
} | ConvertTo-Json

$stopwatch = [System.Diagnostics.Stopwatch]::StartNew()
try {
    $response = Invoke-WebRequest -Uri "$BASE_URL/requests/day" -Method POST -Body $body -ContentType "application/json" -TimeoutSec 10 -ErrorAction Stop
    $stopwatch.Stop()
    Write-Metric "Response Time" "$($stopwatch.ElapsedMilliseconds) ms"
    Write-Metric "Status Code" $response.StatusCode
} catch {
    $stopwatch.Stop()
    Write-Host "❌ Error en test individual" -ForegroundColor Red
}

# Ejecutar tests de carga
$allResults = @()
foreach ($testConfig in $LOAD_TESTS) {
    $result = Start-LoadTest $testConfig
    $allResults += $result
    
    # Si el sistema falló gravemente, detenemos
    if ($result.SystemFailed -and $result.SuccessRate -lt 10) {
        Write-Host "`n⚠️  SISTEMA SEVERAMENTE SOBRECARGADO - Deteniendo tests" -ForegroundColor Red
        break
    }
    
    # Pausa entre tests
    if ($testConfig.Users -lt 35) {
        Write-Host "`nPausa de recuperación (20s)..." -ForegroundColor Gray
        Start-Sleep 20
    }
}

# Resumen final
Write-Section "📊 RESUMEN DE BENCHMARK"

Write-Host "`n--- Performance Summary ---" -ForegroundColor Yellow
Write-Host ("{0,-15} {1,-6} {2,-8} {3,-8} {4,-8} {5,-12} {6,-8}" -f "Test", "Users", "RPS", "200s", "409s", "AvgResp(ms)", "Status") -ForegroundColor Cyan
Write-Host ("-" * 75) -ForegroundColor Gray

foreach ($result in $allResults) {
    $status = if ($result.SystemFailed) { "FAILED" } else { "OK" }
    $color = if ($result.SystemFailed) { "Red" } else { "Green" }
    $line = ("{0,-15} {1,-6} {2,-8} {3,-8} {4,-8} {5,-12} {6,-8}" -f 
        $result.TestName, $result.Users, $result.RPS, 
        $result.HTTP200, $result.HTTP409, $result.AvgResponseTime, $status)
    Write-Host $line -ForegroundColor $color
}

# Análisis de límites
$successfulTests = $allResults | Where-Object { -not $_.SystemFailed }
$failedTests = $allResults | Where-Object { $_.SystemFailed }

Write-Host "`n--- Límites del Sistema ---" -ForegroundColor Yellow
if ($successfulTests) {
    $maxUsers = ($successfulTests | Measure-Object -Property Users -Maximum).Maximum
    $maxRPS = ($successfulTests | Measure-Object -Property RPS -Maximum).Maximum
    Write-Metric "Máximo usuarios soportados" $maxUsers
    Write-Metric "Máximo RPS alcanzado" "$maxRPS req/s"
}

if ($failedTests) {
    $failPoint = ($failedTests | Measure-Object -Property Users -Minimum).Minimum
    Write-Metric "Punto de falla" "$failPoint usuarios"
}

# Identificar cuello de botella
$lastResult = $allResults[-1]
$bottlenecks = @()
if ($lastResult.MaxCpuApi -gt 70) { $bottlenecks += "API CPU ($($lastResult.MaxCpuApi)%)" }
if ($lastResult.MaxCpuDb -gt 70) { $bottlenecks += "Database CPU ($($lastResult.MaxCpuDb)%)" }
if ($lastResult.MaxMemApi -gt 70) { $bottlenecks += "API Memory ($($lastResult.MaxMemApi)%)" }
if ($lastResult.MaxMemDb -gt 70) { $bottlenecks += "Database Memory ($($lastResult.MaxMemDb)%)" }
if ($lastResult.AvgResponseTime -gt 1000) { $bottlenecks += "Response Time ($($lastResult.AvgResponseTime)ms)" }

if ($bottlenecks.Count -gt 0) {
    Write-Metric "Cuellos de botella" ($bottlenecks -join ", ")
} else {
    Write-Metric "Cuello de botella" "No identificado claramente"
}

Write-Host "`n🎯 Benchmark completado. Datos listos para comparación con optimizaciones futuras." -ForegroundColor Green