# scripts/benchmark-simple.ps1
# Benchmark simplificado pero efectivo del piloto .NET

$ErrorActionPreference = "Stop"

# ========== Configuración ==========
$BASE_URL = "http://localhost:5000" # Puerto 5000 para la versión .NET
$PERIOD = "11111111111111111111111111111111"
$DEPT = "22222222222222222222222222222222"

# Configuración de pruebas
$TESTS = @(
    @{ Name="Single User"; Users=1; Duration=30 },
    @{ Name="Light Load"; Users=3; Duration=45 },
    @{ Name="Medium Load"; Users=8; Duration=60 },
    @{ Name="Heavy Load"; Users=15; Duration=60 },
    @{ Name="Stress Test"; Users=25; Duration=90 }
)

# ========== Funciones ==========
function Write-Section($title) {
    Write-Host "`n" ("=" * 60) -ForegroundColor Cyan
    Write-Host " $title " -ForegroundColor Yellow  
    Write-Host ("=" * 60) -ForegroundColor Cyan
}

function Get-ResourceStats {
    try {
        # API Stats (.NET container)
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

function Test-SingleRequest {
    $employeeId = [Guid]::NewGuid().ToString("N")
    $testDate = "2023-01-01"
    
    $body = @{
        periodIdHex = $PERIOD
        deptIdHex = $DEPT
        employeeIdHex = $employeeId
        day = $testDate
    } | ConvertTo-Json
    
    $stopwatch = [System.Diagnostics.Stopwatch]::StartNew()
    try {
        $response = Invoke-WebRequest -Uri "$BASE_URL/requests/day" -Method POST -Body $body -ContentType "application/json" -TimeoutSec 5 -ErrorAction Stop
        $stopwatch.Stop()
        return @{
            Success = $true
            StatusCode = $response.StatusCode
            ResponseTime = $stopwatch.ElapsedMilliseconds
        }
    } catch {
        $stopwatch.Stop()
        return @{
            Success = $false
            StatusCode = if ($_.Exception.Response) { [int]$_.Exception.Response.StatusCode } else { 0 }
            ResponseTime = $stopwatch.ElapsedMilliseconds
        }
    }
}

function Start-LoadTest($testConfig) {
    Write-Section $testConfig.Name
    Write-Host ("Ejecutando: {0} usuarios por {1} segundos" -f $testConfig.Users, $testConfig.Duration) -ForegroundColor Cyan
    
    # Reset datos para .NET
    Write-Host "`nReseteando datos..."
    try {
        docker exec piloto-net-mysql-1 mysql -uroot -proot vacations -e "
        UPDATE day_slots 
        SET status = 'AVAILABLE', employee_id = NULL, held_until = NULL;
        DELETE FROM idempotency_keys;
        DELETE FROM audit_events;
        "
        Write-Host "Datos reseteados correctamente" -ForegroundColor Green
    }
    catch {
        Write-Host "Error al resetear datos: $_" -ForegroundColor Red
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
    
    Write-Host "`nIniciando carga..." -ForegroundColor Green
    
    # Crear trabajos de carga
    $jobs = @()
    for ($i = 1; $i -le $testConfig.Users; $i++) {
        $datePool = @(
            "2023-01-01", "2023-01-02", "2023-01-03", "2023-01-04", "2023-01-05",
            "2023-01-06", "2023-01-07", "2023-01-08", "2023-01-09", "2023-01-10"
        )
        
        $jobs += Start-Job -ScriptBlock {
            param($baseUrl, $period, $dept, $duration, $userId, $dates)
            
            $endTime = (Get-Date).AddSeconds($duration)
            $requests = 0
            $successes = 0
            $conflicts = 0
            $errors = 0
            $responseTimeSum = 0
            
            while ((Get-Date) -lt $endTime) {
                try {
                    $employeeId = [Guid]::NewGuid().ToString("N")
                    $dateIndex = $requests % $dates.Count
                    $testDate = $dates[$dateIndex]
                    
                    $body = @{
                        periodIdHex = $period
                        deptIdHex = $dept
                        employeeIdHex = $employeeId
                        day = $testDate
                    } | ConvertTo-Json
                    
                    $sw = [System.Diagnostics.Stopwatch]::StartNew()
                    $response = Invoke-WebRequest -Uri "$baseUrl/requests/day" -Method POST -Body $body -ContentType "application/json" -TimeoutSec 5
                    $sw.Stop()
                    
                    $requests++
                    $responseTimeSum += $sw.ElapsedMilliseconds
                    
                    if ($response.StatusCode -eq 200) { $successes++ }
                    elseif ($response.StatusCode -eq 409) { $conflicts++ }
                    else { $errors++ }
                    
                } catch {
                    $requests++
                    $errors++
                    if ($sw) { $responseTimeSum += $sw.ElapsedMilliseconds }
                }
                
                # Pausa entre requests
                Start-Sleep -Milliseconds (Get-Random -Minimum 20 -Maximum 100)
            }
            
            return @{
                Requests = $requests
                Successes = $successes  
                Conflicts = $conflicts
                Errors = $errors
                TotalResponseTime = $responseTimeSum
            }
        } -ArgumentList $BASE_URL, $PERIOD, $DEPT, $testConfig.Duration, $i, $datePool
    }
    
    # Monitorear progreso y recursos
    $startTime = Get-Date
    $endTime = $startTime.AddSeconds($testConfig.Duration)
    
    while ((Get-Date) -lt $endTime) {
        Start-Sleep 10
        
        $elapsed = ((Get-Date) - $startTime).TotalSeconds
        $progress = [math]::Min(100, [math]::Round(($elapsed / $testConfig.Duration) * 100))
        Write-Host ("  Progreso: {0}% ({1}s)" -f $progress, [math]::Round($elapsed)) -ForegroundColor Gray
        
        # Obtener estadísticas de recursos
        $currentStats = Get-ResourceStats
        $maxApiCpu = [math]::Max($maxApiCpu, $currentStats.ApiCpu)
        $maxApiMem = [math]::Max($maxApiMem, $currentStats.ApiMem)
        $maxDbCpu = [math]::Max($maxDbCpu, $currentStats.DbCpu)
        $maxDbMem = [math]::Max($maxDbMem, $currentStats.DbMem)
        
        if ($progress % 50 -eq 0) {
            Show-Resources $currentStats "Current ($progress%)"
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
    $successRate = if ($totalRequests -gt 0) { [math]::Round(($successfulRequests / $totalRequests) * 100, 2) } else { 0 }
    $avgResponseTime = if ($totalRequests -gt 0) { [math]::Round($totalResponseTime / $totalRequests, 2) } else { 0 }
    
    # Recursos finales
    $finalStats = Get-ResourceStats
    
    # Mostrar resultados
    Write-Host "`n--- RESULTADOS ---" -ForegroundColor Yellow
    Write-Host ("Total Requests: {0}" -f $totalRequests) -ForegroundColor Green
    Write-Host ("HTTP 200 (Success): {0}" -f $successfulRequests) -ForegroundColor Green
    Write-Host ("HTTP 409 (Conflict): {0}" -f $conflictRequests) -ForegroundColor Green
    Write-Host ("HTTP Errors: {0}" -f $errorRequests) -ForegroundColor Green
    Write-Host ("Success Rate: {0}%" -f $successRate) -ForegroundColor Green
    Write-Host ("Requests/Second: {0}" -f $rps) -ForegroundColor Green
    Write-Host ("Avg Response Time: {0} ms" -f $avgResponseTime) -ForegroundColor Green
    
    Write-Host "`n--- PICOS DE RECURSOS ---" -ForegroundColor Yellow
    Write-Host ("Max API CPU: {0}%" -f [math]::Round($maxApiCpu, 1)) -ForegroundColor Cyan
    Write-Host ("Max API Memory: {0}%" -f [math]::Round($maxApiMem, 1)) -ForegroundColor Cyan
    Write-Host ("Max DB CPU: {0}%" -f [math]::Round($maxDbCpu, 1)) -ForegroundColor Cyan
    Write-Host ("Max DB Memory: {0}%" -f [math]::Round($maxDbMem, 1)) -ForegroundColor Cyan
    
    Show-Resources $finalStats "Final"
    
    # Determinar si pasó o falló
    $failed = ($successRate -lt 30) -or ($avgResponseTime -gt 2000) -or ($maxApiCpu -gt 85) -or ($maxDbCpu -gt 85)
    
    return @{
        TestName = $testConfig.Name
        Users = $testConfig.Users
        Duration = $testConfig.Duration
        TotalRequests = $totalRequests
        SuccessRequests = $successfulRequests
        ConflictRequests = $conflictRequests
        ErrorRequests = $errorRequests
        SuccessRate = $successRate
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
Write-Section "🚀 BENCHMARK DEL PILOTO .NET DE VACACIONES"

# Verificar sistema
Write-Host "Verificando sistema..."
try {
    $health = Invoke-WebRequest -Uri "$BASE_URL/health" -Method GET -TimeoutSec 5
    if ($health.StatusCode -ne 200) { throw "API no responde correctamente" }
    Write-Host "✅ Sistema OK" -ForegroundColor Green
} catch {
    Write-Host "❌ Error: $($_.Exception.Message)" -ForegroundColor Red
    exit 1
}

# Test individual
Write-Host "`nTest de respuesta individual..."
$singleTest = Test-SingleRequest
if ($singleTest.Success) {
    Write-Host ("✅ Respuesta individual: {0} ms (HTTP {1})" -f $singleTest.ResponseTime, $singleTest.StatusCode) -ForegroundColor Green
} else {
    Write-Host ("❌ Error en respuesta individual: HTTP {0}" -f $singleTest.StatusCode) -ForegroundColor Red
}

# Ejecutar tests de carga
$allResults = @()
foreach ($testConfig in $TESTS) {
    $result = Start-LoadTest $testConfig
    $allResults += $result
    
    # Si falló gravemente, detener
    if ($result.Failed -and $result.SuccessRate -lt 10) {
        Write-Host "`n⚠️ Sistema saturado - deteniendo tests" -ForegroundColor Red
        break
    }
    
    # Pausa entre tests
    Write-Host "`nPausa de recuperación..."
    Start-Sleep 15
}

# Resumen final
Write-Section "📊 RESUMEN FINAL"

Write-Host ("{0,-15} {1,-6} {2,-8} {3,-8} {4,-8} {5,-12} {6}" -f "Test", "Users", "RPS", "Success", "Conflicts", "AvgResp(ms)", "Status") -ForegroundColor Cyan
Write-Host ("-" * 70)

foreach ($result in $allResults) {
    $status = if ($result.Failed) { "FAIL" } else { "PASS" }
    $color = if ($result.Failed) { "Red" } else { "Green" }
    
    Write-Host ("{0,-15} {1,-6} {2,-8} {3,-8} {4,-8} {5,-12} {6}" -f 
        $result.TestName, 
        $result.Users, 
        $result.RPS, 
        $result.SuccessRequests, 
        $result.ConflictRequests, 
        $result.AvgResponseTime, 
        $status) -ForegroundColor $color
}

# Análisis de límites
$passedTests = $allResults | Where-Object { -not $_.Failed }
if ($passedTests) {
    $maxUsers = ($passedTests | Measure-Object -Property Users -Maximum).Maximum
    $maxRPS = ($passedTests | Measure-Object -Property RPS -Maximum).Maximum
    Write-Host "`n--- LÍMITES DEL SISTEMA ---" -ForegroundColor Yellow
    Write-Host ("Máximo usuarios concurrentes: {0}" -f $maxUsers) -ForegroundColor Green
    Write-Host ("Máximo RPS sostenido: {0}" -f $maxRPS) -ForegroundColor Green
}

$failedTests = $allResults | Where-Object { $_.Failed }
if ($failedTests) {
    $failPoint = ($failedTests | Measure-Object -Property Users -Minimum).Minimum
    Write-Host ("Punto de falla: {0} usuarios" -f $failPoint) -ForegroundColor Red
}

# Identificar cuellos de botella
$lastResult = $allResults[-1]
if ($lastResult) {
    Write-Host "`n--- ANÁLISIS DE CUELLOS DE BOTELLA ---" -ForegroundColor Yellow
    
    $bottlenecks = @()
    if ($lastResult.MaxApiCpu -gt 70) { $bottlenecks += "API CPU ($($lastResult.MaxApiCpu)%)" }
    if ($lastResult.MaxDbCpu -gt 70) { $bottlenecks += "Database CPU ($($lastResult.MaxDbCpu)%)" }
    if ($lastResult.MaxApiMem -gt 70) { $bottlenecks += "API Memory ($($lastResult.MaxApiMem)%)" }
    if ($lastResult.MaxDbMem -gt 70) { $bottlenecks += "Database Memory ($($lastResult.MaxDbMem)%)" }
    if ($lastResult.AvgResponseTime -gt 1000) { $bottlenecks += "Response Time ($($lastResult.AvgResponseTime)ms)" }
    
    if ($bottlenecks.Count -gt 0) {
        Write-Host ("Cuellos de botella detectados: {0}" -f ($bottlenecks -join ", ")) -ForegroundColor Red
    } else {
        Write-Host "No se detectaron cuellos de botella claros" -ForegroundColor Green
    }
}

Write-Host "`n🎯 Benchmark completado. Datos disponibles para análisis de optimización." -ForegroundColor Green