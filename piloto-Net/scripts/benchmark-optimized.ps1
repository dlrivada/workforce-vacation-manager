# Benchmark Optimizado para .NET con Múltiples Núcleos
# Diseñado para aprovechar las optimizaciones de hardware y configuración

$ErrorActionPreference = "Stop"

# ========== Configuración Optimizada ==========
$BASE_URL = "http://localhost:5000"
$PERIOD = "11111111111111111111111111111111"
$DEPT = "22222222222222222222222222222222"

# Tests escalados para múltiples núcleos
$TESTS = @(
    @{ Name="Warm Up"; Users=2; Duration=15 },
    @{ Name="Single User Optimized"; Users=1; Duration=30 },
    @{ Name="Multi Core Test"; Users=8; Duration=30 },
    @{ Name="High Concurrency"; Users=16; Duration=30 },
    @{ Name="Stress Test"; Users=32; Duration=45 }
)

function Write-Section($title) {
    Write-Host "`n" ("=" * 60) -ForegroundColor Cyan
    Write-Host " $title " -ForegroundColor Yellow  
    Write-Host ("=" * 60) -ForegroundColor Cyan
}

function Reset-AllSlots {
    Write-Host "Reseteando TODOS los slots disponibles..." -ForegroundColor Yellow
    try {
        docker exec piloto-net-mysql-1 mysql -uroot -proot vacations -e "
        UPDATE day_slots SET status = 'AVAILABLE', employee_id = NULL, held_until = NULL;
        DELETE FROM idempotency_keys;
        DELETE FROM audit_events;
        "
        
        # Verificar cuántos slots están disponibles
        $available = docker exec piloto-net-mysql-1 mysql -uroot -proot vacations -e "SELECT COUNT(*) FROM day_slots WHERE status='AVAILABLE';" 2>$null | Select-String -Pattern '\d+' | ForEach-Object { $_.Matches[0].Value }
        Write-Host "✅ $available slots disponibles" -ForegroundColor Green
        return $available
    }
    catch {
        Write-Host "❌ Error al resetear: $_" -ForegroundColor Red
        return 0
    }
}

function Get-ResourceStats {
    try {
        $apiStats = docker stats piloto-net-api-1 --no-stream --format "{{.CPUPerc}} {{.MemPerc}}" 2>$null
        $dbStats = docker stats piloto-net-mysql-1 --no-stream --format "{{.CPUPerc}} {{.MemPerc}}" 2>$null
        
        if ($apiStats -and $dbStats) {
            $api = $apiStats -split ' '
            $db = $dbStats -split ' '
            
            return @{
                ApiCpu = [double]($api[0] -replace '%', '')
                ApiMem = [double]($api[1] -replace '%', '')
                DbCpu = [double]($db[0] -replace '%', '')
                DbMem = [double]($db[1] -replace '%', '')
            }
        }
    } catch {
        Write-Verbose "Could not retrieve container stats: $($_.Exception.Message)"
    }
    return @{ ApiCpu=0; ApiMem=0; DbCpu=0; DbMem=0 }
}

function Show-Resources($stats, $title) {
    Write-Host "`n--- $title ---" -ForegroundColor Yellow
    Write-Host ("API: CPU {0}% | Memory {1}%" -f $stats.ApiCpu, $stats.ApiMem) -ForegroundColor Green
    Write-Host ("DB:  CPU {0}% | Memory {1}%" -f $stats.DbCpu, $stats.DbMem) -ForegroundColor Green
}

function Start-LoadTest($testConfig) {
    Write-Section $testConfig.Name
    Write-Host ("Ejecutando: {0} usuarios por {1} segundos" -f $testConfig.Users, $testConfig.Duration) -ForegroundColor Cyan
    
    # Reset datos y verificar disponibilidad
    $availableSlots = Reset-AllSlots
    if ($availableSlots -lt 10) {
        Write-Host "❌ No hay suficientes slots disponibles ($availableSlots)" -ForegroundColor Red
        return $null
    }
    
    Start-Sleep 2
    $baselineStats = Get-ResourceStats
    Show-Resources $baselineStats "Baseline"
    
    # Variables para estadísticas
    $totalRequests = 0
    $successfulRequests = 0
    $conflictRequests = 0
    $errorRequests = 0
    $totalResponseTime = 0
    
    # Recursos máximos durante la prueba
    $maxApiCpu = 0
    $maxApiMem = 0
    $maxDbCpu = 0
    $maxDbMem = 0
    
    Write-Host "`nIniciando carga optimizada..." -ForegroundColor Green
    
    # Crear trabajos de carga con fechas diversas para evitar contención
    $jobs = @()
    $datePool = @(
        "2023-01-01", "2023-01-02", "2023-01-03", "2023-01-04", "2023-01-05",
        "2023-01-06", "2023-01-07", "2023-01-08", "2023-01-09", "2023-01-10"
    )
    
    for ($i = 1; $i -le $testConfig.Users; $i++) {
        $jobs += Start-Job -ScriptBlock {
            param($baseUrl, $period, $dept, $duration, $userId, $dates, $userOffset)
            
            $endTime = (Get-Date).AddSeconds($duration)
            $requests = 0
            $successes = 0
            $conflicts = 0
            $errors = 0
            $responseTimeSum = 0
            
            # Pequeña pausa escalonada para evitar thundering herd
            Start-Sleep -Milliseconds ($userOffset * 50)
            
            while ((Get-Date) -lt $endTime) {
                try {
                    $employeeId = [Guid]::NewGuid().ToString("N")
                    # Rotar fechas basado en el usuario para distribuir carga
                    $dateIndex = ($requests + $userOffset) % $dates.Count
                    $testDate = $dates[$dateIndex]
                    
                    $body = @{
                        periodIdHex = $period
                        deptIdHex = $dept
                        employeeIdHex = $employeeId
                        day = $testDate
                    } | ConvertTo-Json -Compress
                    
                    $sw = [System.Diagnostics.Stopwatch]::StartNew()
                    
                    $response = Invoke-WebRequest -Uri "$baseUrl/requests/day" -Method POST `
                                -Body $body -ContentType "application/json" -TimeoutSec 10 `
                                -MaximumRedirection 0 -ErrorAction Stop
                    
                    $sw.Stop()
                    
                    $requests++
                    $responseTimeSum += $sw.ElapsedMilliseconds
                    
                    if ($response.StatusCode -eq 200) { 
                        $successes++ 
                    }
                    elseif ($response.StatusCode -eq 409) { 
                        $conflicts++  # 409 no es error, es respuesta válida
                    }
                    else { 
                        $errors++ 
                    }
                    
                } catch {
                    $requests++
                    # Verificar si es un 409 (respuesta válida)
                    if ($_.Exception.Response -and $_.Exception.Response.StatusCode -eq 409) {
                        $conflicts++
                        if ($sw) { $responseTimeSum += $sw.ElapsedMilliseconds }
                    } else {
                        $errors++
                    }
                }
                
                # Pausa variable entre requests para simular comportamiento real
                Start-Sleep -Milliseconds (Get-Random -Minimum 10 -Maximum 50)
            }
            
            return @{
                Requests = $requests
                Successes = $successes  
                Conflicts = $conflicts
                Errors = $errors
                TotalResponseTime = $responseTimeSum
            }
        } -ArgumentList $BASE_URL, $PERIOD, $DEPT, $testConfig.Duration, $i, $datePool, $i
    }
    
    # Monitorear progreso y recursos
    $startTime = Get-Date
    $endTime = $startTime.AddSeconds($testConfig.Duration)
    
    while ((Get-Date) -lt $endTime) {
        Start-Sleep 5
        
        $elapsed = ((Get-Date) - $startTime).TotalSeconds
        $progress = [math]::Min(100, [math]::Round(($elapsed / $testConfig.Duration) * 100))
        Write-Host ("  Progreso: {0}% ({1}s)" -f $progress, [math]::Round($elapsed)) -ForegroundColor Gray
        
        # Obtener estadísticas de recursos
        $currentStats = Get-ResourceStats
        $maxApiCpu = [math]::Max($maxApiCpu, $currentStats.ApiCpu)
        $maxApiMem = [math]::Max($maxApiMem, $currentStats.ApiMem)
        $maxDbCpu = [math]::Max($maxDbCpu, $currentStats.DbCpu)
        $maxDbMem = [math]::Max($maxDbMem, $currentStats.DbMem)
        
        if ($progress -eq 50) {
            Show-Resources $currentStats "Mid-Test (50%)"
        }
    }
    
    Write-Host "`nFinalizando..." -ForegroundColor Yellow
    
    # Recopilar resultados
    Wait-Job $jobs | Out-Null
    $results = $jobs | Receive-Job
    $jobs | Remove-Job | Out-Null
    
    # Calcular estadísticas totales
    $totalRequests = ($results | Measure-Object -Property Requests -Sum).Sum
    $successfulRequests = ($results | Measure-Object -Property Successes -Sum).Sum
    $conflictRequests = ($results | Measure-Object -Property Conflicts -Sum).Sum
    $errorRequests = ($results | Measure-Object -Property Errors -Sum).Sum
    $totalResponseTime = ($results | Measure-Object -Property TotalResponseTime -Sum).Sum
    
    $rps = [math]::Round($totalRequests / $testConfig.Duration, 2)
    $validResponses = $successfulRequests + $conflictRequests
    $successRate = if ($totalRequests -gt 0) { [math]::Round(($validResponses / $totalRequests) * 100, 2) } else { 0 }
    $avgResponseTime = if ($totalRequests -gt 0) { [math]::Round($totalResponseTime / $totalRequests, 2) } else { 0 }
    
    # Recursos finales
    $finalStats = Get-ResourceStats
    
    # Mostrar resultados
    Write-Host "`n--- RESULTADOS OPTIMIZADOS ---" -ForegroundColor Yellow
    Write-Host ("Total Requests: {0}" -f $totalRequests) -ForegroundColor Green
    Write-Host ("HTTP 200 (Success): {0}" -f $successfulRequests) -ForegroundColor Green
    Write-Host ("HTTP 409 (Valid Conflict): {0}" -f $conflictRequests) -ForegroundColor Green
    Write-Host ("HTTP Errors: {0}" -f $errorRequests) -ForegroundColor Green
    Write-Host ("Valid Response Rate: {0}%" -f $successRate) -ForegroundColor Green
    Write-Host ("Requests/Second: {0}" -f $rps) -ForegroundColor Green
    Write-Host ("Avg Response Time: {0} ms" -f $avgResponseTime) -ForegroundColor Green
    
    Write-Host "`n--- UTILIZACIÓN DE RECURSOS ---" -ForegroundColor Yellow
    Write-Host ("Max API CPU: {0}%" -f [math]::Round($maxApiCpu, 1)) -ForegroundColor Cyan
    Write-Host ("Max API Memory: {0}%" -f [math]::Round($maxApiMem, 1)) -ForegroundColor Cyan
    Write-Host ("Max DB CPU: {0}%" -f [math]::Round($maxDbCpu, 1)) -ForegroundColor Cyan
    Write-Host ("Max DB Memory: {0}%" -f [math]::Round($maxDbMem, 1)) -ForegroundColor Cyan
    
    Show-Resources $finalStats "Final"
    
    # Los criterios de éxito son más realistas
    $failed = ($successRate -lt 80) -or ($avgResponseTime -gt 1000) -or ($errorRequests -gt ($totalRequests * 0.1))
    
    return @{
        TestName = $testConfig.Name
        Users = $testConfig.Users
        Duration = $testConfig.Duration
        TotalRequests = $totalRequests
        SuccessRequests = $successfulRequests
        ConflictRequests = $conflictRequests
        ErrorRequests = $errorRequests
        ValidResponseRate = $successRate
        RPS = $rps
        AvgResponseTime = $avgResponseTime
        MaxApiCpu = $maxApiCpu
        MaxApiMem = $maxApiMem
        MaxDbCpu = $maxDbCpu
        MaxDbMem = $maxDbMem
        Failed = $failed
    }
}

# ========== EJECUCIÓN PRINCIPAL ==========
Write-Section "🚀 BENCHMARK .NET OPTIMIZADO PARA MÚLTIPLES NÚCLEOS"

# Verificar sistema
Write-Host "Verificando sistema optimizado..."
try {
    $health = Invoke-WebRequest -Uri "$BASE_URL/health" -Method GET -TimeoutSec 5
    if ($health.StatusCode -ne 200) { throw "API no responde correctamente" }
    Write-Host "✅ API .NET optimizada funcionando" -ForegroundColor Green
} catch {
    Write-Host "❌ Error: $($_.Exception.Message)" -ForegroundColor Red
    exit 1
}

# Verificar configuración de hardware
Write-Host "`nVerificando configuración de hardware..." -ForegroundColor Cyan
$cpuInfo = Get-ComputerInfo | Select-Object CsNumberOfLogicalProcessors, TotalPhysicalMemory
$cores = $cpuInfo.CsNumberOfLogicalProcessors
$memoryGB = [math]::Round($cpuInfo.TotalPhysicalMemory / 1GB, 1)

Write-Host ("💻 Núcleos lógicos disponibles: {0}" -f $cores) -ForegroundColor Green
Write-Host ("💾 Memoria total: {0} GB" -f $memoryGB) -ForegroundColor Green

if ($cores -ge 16) {
    Write-Host "🚀 Sistema de alto rendimiento detectado" -ForegroundColor Green
} elseif ($cores -ge 8) {
    Write-Host "⚡ Sistema multi-núcleo detectado" -ForegroundColor Green
} else {
    Write-Host "⚠️ Sistema con núcleos limitados" -ForegroundColor Yellow
}

# Ejecutar tests de carga
$allResults = @()
foreach ($testConfig in $TESTS) {
    $result = Start-LoadTest $testConfig
    if ($result) {
        $allResults += $result
        
        # Análisis dinámico: si el sistema maneja bien la carga, continuar
        if ($result.ValidResponseRate -lt 50 -and $result.ErrorRequests -gt ($result.TotalRequests * 0.3)) {
            Write-Host "`n⚠️ Sistema saturado - evaluando si continuar..." -ForegroundColor Red
            if ($testConfig.Users -ge 16) {
                Write-Host "🛑 Deteniendo en carga alta debido a errores excesivos" -ForegroundColor Red
                break
            }
        }
        
        # Pausa entre tests
        Write-Host "`nPausa de recuperación..." -ForegroundColor Gray
        Start-Sleep 5
    }
}

# Resumen final optimizado
Write-Section "📊 RESUMEN FINAL OPTIMIZADO"

Write-Host ("{0,-20} {1,-6} {2,-8} {3,-8} {4,-10} {5,-12} {6,-10} {7}" -f "Test", "Users", "RPS", "Success", "Conflicts", "Valid%", "AvgResp(ms)", "Status") -ForegroundColor Cyan
Write-Host ("-" * 90)

foreach ($result in $allResults) {
    $status = if ($result.Failed) { "FAIL" } else { "PASS" }
    $color = if ($result.Failed) { "Red" } else { "Green" }
    
    Write-Host ("{0,-20} {1,-6} {2,-8} {3,-8} {4,-10} {5,-12} {6,-10} {7}" -f 
        $result.TestName, 
        $result.Users, 
        $result.RPS, 
        $result.SuccessRequests, 
        $result.ConflictRequests,
        ("{0}%" -f $result.ValidResponseRate),
        $result.AvgResponseTime, 
        $status) -ForegroundColor $color
}

# Análisis de rendimiento optimizado
$bestResults = $allResults | Where-Object { $_.ValidResponseRate -gt 80 }
if ($bestResults) {
    $maxRPS = ($bestResults | Measure-Object -Property RPS -Maximum).Maximum
    $maxUsers = ($bestResults | Measure-Object -Property Users -Maximum).Maximum
    $avgResponseTime = ($bestResults | Measure-Object -Property AvgResponseTime -Average).Average
    
    Write-Host "`n--- RENDIMIENTO ÓPTIMO ALCANZADO ---" -ForegroundColor Yellow
    Write-Host ("💫 Máximo RPS sostenido: {0}" -f $maxRPS) -ForegroundColor Green
    Write-Host ("👥 Máximo usuarios concurrentes: {0}" -f $maxUsers) -ForegroundColor Green
    Write-Host ("⚡ Tiempo de respuesta promedio: {0} ms" -f [math]::Round($avgResponseTime, 2)) -ForegroundColor Green
    
    # Calcular eficiencia de núcleos
    $coreEfficiency = [math]::Round($maxRPS / $cores, 2)
    Write-Host ("🔥 Eficiencia por núcleo: {0} RPS/núcleo" -f $coreEfficiency) -ForegroundColor Green
}

# Análisis de recursos
$maxCpuUsage = ($allResults | Measure-Object -Property MaxApiCpu -Maximum).Maximum
$maxMemUsage = ($allResults | Measure-Object -Property MaxApiMem -Maximum).Maximum

Write-Host "`n--- UTILIZACIÓN DE HARDWARE ---" -ForegroundColor Yellow
Write-Host ("🖥️ Pico de CPU API: {0}%" -f [math]::Round($maxCpuUsage, 1)) -ForegroundColor Cyan
Write-Host ("💾 Pico de Memoria API: {0}%" -f [math]::Round($maxMemUsage, 1)) -ForegroundColor Cyan

if ($maxCpuUsage -lt 50) {
    Write-Host "💡 CPU subutilizada - hay margen para mayor concurrencia" -ForegroundColor Yellow
} elseif ($maxCpuUsage -gt 300) {
    Write-Host "🚀 Excelente paralelización - aprovechando múltiples núcleos" -ForegroundColor Green
} else {
    Write-Host "⚡ Utilización CPU eficiente" -ForegroundColor Green
}

Write-Host "`n🎯 Benchmark optimizado completado con configuraciones de alto rendimiento!" -ForegroundColor Green
Write-Host "📈 Configuraciones aplicadas:" -ForegroundColor Cyan
Write-Host "   • Connection pooling: Max 200 conexiones" -ForegroundColor Gray
Write-Host "   • Kestrel: Hasta 1000 conexiones concurrentes" -ForegroundColor Gray
Write-Host "   • ThreadPool optimizado para $cores núcleos" -ForegroundColor Gray
Write-Host "   • MySQL InnoDB optimizado para I/O paralelo" -ForegroundColor Gray