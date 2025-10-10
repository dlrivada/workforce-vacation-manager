# scripts/benchmark-performance.ps1
# Benchmark completo del piloto de vacaciones
# Mide rendimiento, consumos y límites del sistema

$ErrorActionPreference = "Stop"

# ========== Configuración ==========
$BASE_URL = "http://localhost:3000"
$PERIOD = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"
$DEPT = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb"
$TEST_DATE = "2025-10-15"  # Día para pruebas de carga

# Configuración de pruebas de carga progresiva
$LOAD_TESTS = @(
    @{ Name="Baseline"; Users=1; Duration=30; },
    @{ Name="Light Load"; Users=5; Duration=60; },
    @{ Name="Medium Load"; Users=10; Duration=90; },
    @{ Name="Heavy Load"; Users=25; Duration=120; },
    @{ Name="Stress Test"; Users=50; Duration=180; },
    @{ Name="Breaking Point"; Users=100; Duration=240; }
)

# ========== Utilidades ==========
function Write-Section($title) {
    Write-Host "`n" ("=" * 80) -ForegroundColor Cyan
    Write-Host " $title " -ForegroundColor Yellow
    Write-Host ("=" * 80) -ForegroundColor Cyan
}

function Write-Metric($name, $value, $unit = "") {
    Write-Host ("{0,-40}: {1} {2}" -f $name, $value, $unit) -ForegroundColor Green
}

function Get-ContainerStats($containerName) {
    try {
        $stats = docker stats $containerName --no-stream --format "table {{.Name}}\t{{.CPUPerc}}\t{{.MemUsage}}\t{{.MemPerc}}\t{{.NetIO}}\t{{.BlockIO}}" 2>$null
        if ($stats -and $stats.Count -gt 1) {
            $data = $stats[1] -split '\s+'
            return @{
                Name = $data[0]
                CPU = $data[1] -replace '%', ''
                MemUsage = $data[2]
                MemPerc = $data[3] -replace '%', ''
                NetIO = $data[4]
                BlockIO = $data[5]
            }
        }
    } catch {
        Write-Host "      Error obteniendo stats de $containerName" -ForegroundColor Red
    }
    return $null
}

function Get-SystemResources {
    $containers = @("vacations-pilot-api-1", "vacations-pilot-mysql-1", "vacations-pilot-front-1")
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
        Write-Host "  $($stats.Name):" -ForegroundColor Cyan
        Write-Host "    CPU: $($stats.CPU)% | Memory: $($stats.MemUsage) ($($stats.MemPerc)%)" -ForegroundColor White
        Write-Host "    Network I/O: $($stats.NetIO) | Disk I/O: $($stats.BlockIO)" -ForegroundColor Gray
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

function Measure-APIResponse {
    $employeeId = [Guid]::NewGuid().ToString("N")
    $body = @{
        periodIdHex = $PERIOD
        deptIdHex = $DEPT
        employeeIdHex = $employeeId
        day = $TEST_DATE
    } | ConvertTo-Json

    $stopwatch = [System.Diagnostics.Stopwatch]::StartNew()
    try {
        $response = Invoke-WebRequest -Uri "$BASE_URL/requests/day" -Method POST -Body $body -ContentType "application/json" -TimeoutSec 10 -ErrorAction Stop
        $stopwatch.Stop()
        return @{
            Success = $true
            StatusCode = $response.StatusCode
            ResponseTime = $stopwatch.ElapsedMilliseconds
            Error = $null
        }
    } catch {
        $stopwatch.Stop()
        return @{
            Success = $false
            StatusCode = if ($_.Exception.Response) { [int]$_.Exception.Response.StatusCode } else { 0 }
            ResponseTime = $stopwatch.ElapsedMilliseconds
            Error = $_.Exception.Message
        }
    }
}

function Get-DatabaseMetrics {
    try {
        $queries = @(
            "SELECT COUNT(*) as total_slots FROM day_slots;",
            "SELECT COUNT(*) as allocated_slots FROM day_slots WHERE status='ALLOCATED';",
            "SELECT COUNT(*) as available_slots FROM day_slots WHERE status='AVAILABLE';",
            "SELECT COUNT(*) as audit_events FROM audit_events;",
            "SELECT COUNT(*) as idempotency_keys FROM idempotency_keys;",
            "SELECT table_name, ROUND(((data_length + index_length) / 1024 / 1024), 2) AS size_mb FROM information_schema.TABLES WHERE table_schema = 'vacations' ORDER BY size_mb DESC;"
        )
        
        $results = @{}
        foreach ($query in $queries[0..4]) {
            $result = docker exec vacations-pilot-mysql-1 mysql -u root -proot vacations -N -e "$query" 2>$null
            if ($result) {
                $key = ($query -replace "SELECT COUNT\(\*\) as ", "" -replace " FROM.*", "")
                $results[$key] = [int]$result.Trim()
            }
        }
        
        # Tamaños de tablas
        $sizeQuery = $queries[5]
        $sizeResult = docker exec vacations-pilot-mysql-1 mysql -u root -proot vacations -e "$sizeQuery" 2>$null
        $results["table_sizes"] = $sizeResult
        
        return $results
    } catch {
        Write-Host "Error obteniendo métricas de BD: $($_.Exception.Message)" -ForegroundColor Red
        return @{}
    }
}

function Start-LoadTest($testConfig) {
    Write-Section "Load Test: $($testConfig.Name)"
    Write-Host "Configuración: $($testConfig.Users) usuarios concurrentes por $($testConfig.Duration) segundos" -ForegroundColor Cyan
    
    # Reset datos antes del test
    Write-Host "`nReseteando datos..." -ForegroundColor Yellow
    & ".\scripts\reset-test-data.ps1" | Out-Null
    
    # Métricas baseline antes del test
    Start-Sleep 2
    $baselineResources = Get-SystemResources
    Show-ResourceUsage $baselineResources "Baseline Before Test"
    
    # Preparar jobs de carga
    $jobs = @()
    $startTime = Get-Date
    $endTime = $startTime.AddSeconds($testConfig.Duration)
    
    Write-Host "`nIniciando carga de $($testConfig.Users) usuarios..." -ForegroundColor Green
    
    for ($i = 1; $i -le $testConfig.Users; $i++) {
        $jobs += Start-Job -ScriptBlock {
            param($baseUrl, $period, $dept, $testDate, $duration, $userId)
            
            $endTime = (Get-Date).AddSeconds($duration)
            $requests = 0
            $successes = 0
            $errors = 0
            $totalResponseTime = 0
            
            while ((Get-Date) -lt $endTime) {
                try {
                    $employeeId = [Guid]::NewGuid().ToString("N")
                    $body = @{
                        periodIdHex = $period
                        deptIdHex = $dept
                        employeeIdHex = $employeeId
                        day = $testDate
                    } | ConvertTo-Json
                    
                    $stopwatch = [System.Diagnostics.Stopwatch]::StartNew()
                    $response = Invoke-WebRequest -Uri "$baseUrl/requests/day" -Method POST -Body $body -ContentType "application/json" -TimeoutSec 5 -ErrorAction Stop
                    $stopwatch.Stop()
                    
                    $requests++
                    $totalResponseTime += $stopwatch.ElapsedMilliseconds
                    
                    if ($response.StatusCode -eq 200 -or $response.StatusCode -eq 409) {
                        $successes++
                    } else {
                        $errors++
                    }
                } catch {
                    $requests++
                    $errors++
                    if ($stopwatch) { $stopwatch.Stop(); $totalResponseTime += $stopwatch.ElapsedMilliseconds }
                }
                
                # Pausa pequeña para evitar saturar completamente
                Start-Sleep -Milliseconds (Get-Random -Minimum 10 -Maximum 100)
            }
            
            return @{
                UserId = $userId
                Requests = $requests
                Successes = $successes
                Errors = $errors
                AvgResponseTime = if ($requests -gt 0) { [math]::Round($totalResponseTime / $requests, 2) } else { 0 }
            }
        } -ArgumentList $BASE_URL, $PERIOD, $DEPT, $TEST_DATE, $testConfig.Duration, $i
    }
    
    # Monitorear recursos durante el test
    $resourceHistory = @()
    
    # Job de monitoreo de recursos
    $monitorJob = Start-Job -ScriptBlock {
        param($duration, $containerNames)
        
        $endTime = (Get-Date).AddSeconds($duration)
        $measurements = @()
        
        while ((Get-Date) -lt $endTime) {
            $timestamp = Get-Date
            $resources = @{}
            
            foreach ($container in $containerNames) {
                try {
                    $stats = docker stats $container --no-stream --format "table {{.Name}}\t{{.CPUPerc}}\t{{.MemUsage}}\t{{.MemPerc}}" 2>$null
                    if ($stats -and $stats.Count -gt 1) {
                        $data = $stats[1] -split '\s+'
                        $resources[$container] = @{
                            CPU = [double]($data[1] -replace '%', '')
                            MemPerc = [double]($data[3] -replace '%', '')
                        }
                    }
                } catch {
                    Write-Host "Warning: Could not collect resource metrics" -ForegroundColor Yellow
                }
            }
            
            $measurements += @{
                Timestamp = $timestamp
                Resources = $resources
            }
            
            Start-Sleep 5
        }
        
        return $measurements
    } -ArgumentList $testConfig.Duration, @("vacations-pilot-api-1", "vacations-pilot-mysql-1")
    
    # Mostrar progreso
    $progressSeconds = 0
    while ($progressSeconds -lt $testConfig.Duration) {
        Start-Sleep 10
        $progressSeconds += 10
        $percent = [math]::Round(($progressSeconds / $testConfig.Duration) * 100, 1)
        Write-Host "  Progreso: $percent% ($progressSeconds/$($testConfig.Duration)s)" -ForegroundColor Gray
        
        # Mostrar recursos cada 30 segundos
        if ($progressSeconds % 30 -eq 0) {
            $currentResources = Get-SystemResources
            Show-ResourceUsage $currentResources "Current Resources"
        }
    }
    
    Write-Host "`nFinalizando test..." -ForegroundColor Yellow
    
    # Recoger resultados de carga
    Wait-Job -Job $jobs | Out-Null
    $loadResults = $jobs | Receive-Job
    $jobs | Remove-Job | Out-Null
    
    # Recoger resultados de monitoreo
    Wait-Job -Job $monitorJob | Out-Null
    $resourceHistory = Receive-Job -Job $monitorJob
    Remove-Job -Job $monitorJob | Out-Null
    
    # Recursos finales
    Start-Sleep 2
    $finalResources = Get-SystemResources
    
    # Análisis de resultados
    $totalRequests = ($loadResults | Measure-Object -Property Requests -Sum).Sum
    $totalSuccesses = ($loadResults | Measure-Object -Property Successes -Sum).Sum
    $totalErrors = ($loadResults | Measure-Object -Property Errors -Sum).Sum
    $avgResponseTime = ($loadResults | Measure-Object -Property AvgResponseTime -Average).Average
    $rps = [math]::Round($totalRequests / $testConfig.Duration, 2)
    $successRate = if ($totalRequests -gt 0) { [math]::Round(($totalSuccesses / $totalRequests) * 100, 2) } else { 0 }
    
    # Análisis de recursos
    $maxCpuApi = 0; $maxCpuDb = 0; $maxMemApi = 0; $maxMemDb = 0
    foreach ($measurement in $resourceHistory) {
        if ($measurement.Resources["vacations-pilot-api-1"]) {
            $maxCpuApi = [math]::Max($maxCpuApi, $measurement.Resources["vacations-pilot-api-1"].CPU)
            $maxMemApi = [math]::Max($maxMemApi, $measurement.Resources["vacations-pilot-api-1"].MemPerc)
        }
        if ($measurement.Resources["vacations-pilot-mysql-1"]) {
            $maxCpuDb = [math]::Max($maxCpuDb, $measurement.Resources["vacations-pilot-mysql-1"].CPU)
            $maxMemDb = [math]::Max($maxMemDb, $measurement.Resources["vacations-pilot-mysql-1"].MemPerc)
        }
    }
    
    # Métricas de BD
    $dbMetrics = Get-DatabaseMetrics
    
    Write-Section "Resultados del Test: $($testConfig.Name)"
    
    Write-Host "`n--- Métricas de Rendimiento ---" -ForegroundColor Yellow
    Write-Metric "Total Requests" $totalRequests
    Write-Metric "Successful Requests" $totalSuccesses
    Write-Metric "Failed Requests" $totalErrors
    Write-Metric "Success Rate" "$successRate%"
    Write-Metric "Requests per Second" "$rps req/s"
    Write-Metric "Average Response Time" "$([math]::Round($avgResponseTime, 2)) ms"
    
    Write-Host "`n--- Picos de Recursos ---" -ForegroundColor Yellow
    Write-Metric "Max CPU API" "$([math]::Round($maxCpuApi, 1))%"
    Write-Metric "Max Memory API" "$([math]::Round($maxMemApi, 1))%"
    Write-Metric "Max CPU Database" "$([math]::Round($maxCpuDb, 1))%"
    Write-Metric "Max Memory Database" "$([math]::Round($maxMemDb, 1))%"
    
    Show-ResourceUsage $finalResources "Final Resources"
    
    if ($dbMetrics.Count -gt 0) {
        Write-Host "`n--- Métricas de Base de Datos ---" -ForegroundColor Yellow
        foreach ($key in $dbMetrics.Keys) {
            if ($key -ne "table_sizes") {
                Write-Metric $key $dbMetrics[$key]
            }
        }
    }
    
    # Determinar si el sistema falló
    $systemFailed = ($successRate -lt 95) -or ($avgResponseTime -gt 5000) -or ($maxCpuApi -gt 90) -or ($maxCpuDb -gt 90)
    
    return @{
        TestName = $testConfig.Name
        Users = $testConfig.Users
        Duration = $testConfig.Duration
        TotalRequests = $totalRequests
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
Write-Section "🚀 BENCHMARK DEL PILOTO DE VACACIONES"
Write-Host "Iniciando análisis completo de rendimiento y recursos..." -ForegroundColor Cyan

# Verificar que el sistema esté funcionando
Write-Host "`nVerificando sistema..." -ForegroundColor Yellow
if (-not (Test-APIHealth)) {
    Write-Host "❌ ERROR: La API no está respondiendo. Verifica que los contenedores estén ejecutándose." -ForegroundColor Red
    exit 1
}
Write-Host "✅ Sistema operativo" -ForegroundColor Green

# Test de respuesta individual
Write-Section "Test de Respuesta Individual"
$singleResponse = Measure-APIResponse
if ($singleResponse.Success) {
    Write-Metric "Response Time" "$($singleResponse.ResponseTime) ms"
    Write-Metric "Status Code" $singleResponse.StatusCode
} else {
    Write-Host "❌ Error en test individual: $($singleResponse.Error)" -ForegroundColor Red
}

# Ejecutar tests de carga progresiva
$allResults = @()
foreach ($testConfig in $LOAD_TESTS) {
    $result = Start-LoadTest $testConfig
    $allResults += $result
    
    # Si el sistema falló, detenemos los tests más pesados
    if ($result.SystemFailed -and $testConfig.Users -ge 25) {
        Write-Host "`n⚠️  SISTEMA SOBRECARGADO - Deteniendo tests adicionales" -ForegroundColor Red
        break
    }
    
    # Pausa entre tests para que el sistema se recupere
    if ($testConfig.Users -lt 100) {
        Write-Host "`nPausa de recuperación..." -ForegroundColor Gray
        Start-Sleep 30
    }
}

# Resumen final
Write-Section "📊 RESUMEN DE BENCHMARK"

Write-Host "`n--- Performance Summary ---" -ForegroundColor Yellow
Write-Host ("{0,-15} {1,-6} {2,-8} {3,-8} {4,-12} {5,-8}" -f "Test Name", "Users", "RPS", "Success%", "AvgResp(ms)", "Status") -ForegroundColor Cyan
Write-Host ("-" * 70) -ForegroundColor Gray

foreach ($result in $allResults) {
    $status = if ($result.SystemFailed) { "FAILED" } else { "OK" }
    $color = if ($result.SystemFailed) { "Red" } else { "Green" }
    $line = ("{0,-15} {1,-6} {2,-8} {3,-8} {4,-12} {5,-8}" -f 
        $result.TestName, $result.Users, $result.RPS, 
        "$($result.SuccessRate)%", $result.AvgResponseTime, $status)
    Write-Host $line -ForegroundColor $color
}

# Encontrar límites del sistema
$maxSuccessfulUsers = ($allResults | Where-Object { -not $_.SystemFailed } | Measure-Object -Property Users -Maximum).Maximum
$breakingPoint = ($allResults | Where-Object { $_.SystemFailed } | Measure-Object -Property Users -Minimum).Minimum

Write-Host "`n--- Límites del Sistema ---" -ForegroundColor Yellow
if ($maxSuccessfulUsers) {
    Write-Metric "Máximo usuarios soportados" $maxSuccessfulUsers
}
if ($breakingPoint) {
    Write-Metric "Punto de falla" "$breakingPoint usuarios concurrentes"
}

# Identificar cuello de botella
$lastResult = $allResults[-1]
$bottleneck = "Unknown"
if ($lastResult.MaxCpuApi -gt 80) { $bottleneck = "API CPU" }
elseif ($lastResult.MaxCpuDb -gt 80) { $bottleneck = "Database CPU" }
elseif ($lastResult.MaxMemApi -gt 80) { $bottleneck = "API Memory" }
elseif ($lastResult.MaxMemDb -gt 80) { $bottleneck = "Database Memory" }
elseif ($lastResult.AvgResponseTime -gt 2000) { $bottleneck = "Response Time" }

Write-Metric "Cuello de botella identificado" $bottleneck

Write-Host "`n--- Recomendaciones ---" -ForegroundColor Yellow
if ($bottleneck -eq "API CPU") {
    Write-Host "• Optimizar algoritmos de asignación de slots" -ForegroundColor Cyan
    Write-Host "• Considerar caché de consultas frecuentes" -ForegroundColor Cyan
    Write-Host "• Escalar horizontalmente la API" -ForegroundColor Cyan
}
elseif ($bottleneck -eq "Database CPU") {
    Write-Host "• Optimizar índices de base de datos" -ForegroundColor Cyan
    Write-Host "• Considerar particionado de tablas" -ForegroundColor Cyan
    Write-Host "• Implementar connection pooling" -ForegroundColor Cyan
}
elseif ($bottleneck -eq "Response Time") {
    Write-Host "• Implementar caché de respuestas" -ForegroundColor Cyan
    Write-Host "• Optimizar queries de base de datos" -ForegroundColor Cyan
    Write-Host "• Considerar procesamiento asíncrono" -ForegroundColor Cyan
}

Write-Host "`n🎯 Benchmark completado. Usa estos datos para comparar con futuras optimizaciones." -ForegroundColor Green