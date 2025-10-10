# scripts/benchmark-nodejs.ps1
# Benchmark para la API Node.js

$ErrorActionPreference = "Stop"

# ========== Configuración ==========
$NODE_URL = "http://localhost:3000"   # API Node.js
$PERIOD = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"
$DEPT = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb"

# Configuración de pruebas
$TESTS = @(
    @{ Name="Single User"; Users=1; Duration=30 },
    @{ Name="Light Load"; Users=3; Duration=30 },
    @{ Name="Medium Load"; Users=8; Duration=30 }
)

# ========== Funciones ==========
function Write-Header($title) {
    Write-Host "`n`n"
    Write-Host ("=" * 80) -ForegroundColor Cyan
    Write-Host (" " + $title.ToUpper() + " ") -ForegroundColor Yellow -BackgroundColor DarkBlue
    Write-Host ("=" * 80) -ForegroundColor Cyan
}

function Test-Endpoint($url) {
    Write-Host "Verificando disponibilidad de API Node.js... " -NoNewline
    
    try {
        $response = Invoke-WebRequest -Uri "$url/health" -Method GET -TimeoutSec 3
        if ($response.StatusCode -eq 200) {
            Write-Host "OK" -ForegroundColor Green
            return $true
        } else {
            Write-Host "Error (HTTP $($response.StatusCode))" -ForegroundColor Red
            return $false
        }
    }
    catch {
        Write-Host "Error de conexión" -ForegroundColor Red
        return $false
    }
}

function Get-ResourceStats {
    try {
        # API Stats (Node.js container)
        $apiStats = docker stats piloto-nodejs-api-1 --no-stream --format "{{.CPUPerc}} {{.MemPerc}}" 2>$null
        $dbStats = docker stats piloto-nodejs-mysql-1 --no-stream --format "{{.CPUPerc}} {{.MemPerc}}" 2>$null
        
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

function Reset-NodeJSData {
    Write-Host "`nReseteando datos de prueba para Node.js..." -ForegroundColor Yellow
    
    try {
        docker exec piloto-nodejs-mysql-1 mysql -uroot -proot vacations -e "
        UPDATE day_slots 
        SET status = 'AVAILABLE', employee_id = NULL
        WHERE id IS NOT NULL;
        DELETE FROM idempotency_keys;
        DELETE FROM audit_events;
        "
        Write-Host "Datos reseteados correctamente" -ForegroundColor Green
        return $true
    }
    catch {
        Write-Host "Error al resetear datos: $_" -ForegroundColor Red
        return $false
    }
}

function Start-LoadTest($testConfig) {
    Write-Section $testConfig.Name
    Write-Host ("Ejecutando: {0} usuarios por {1} segundos" -f $testConfig.Users, $testConfig.Duration) -ForegroundColor Cyan
    
    # Reset datos
    Reset-NodeJSData
    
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
            "2025-10-15", "2025-10-16", "2025-10-17", "2025-10-18", "2025-10-19",
            "2025-10-20", "2025-10-21", "2025-10-22", "2025-10-23", "2025-10-24"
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
                    $response = Invoke-WebRequest -Uri "$baseUrl/requests/day" -Method POST `
                                -Body $body -ContentType "application/json" -TimeoutSec 5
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
                    Write-Verbose "Request failed: $($_.Exception.Message)"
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
        } -ArgumentList $NODE_URL, $PERIOD, $DEPT, $testConfig.Duration, $i, $datePool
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

function Write-Section($title) {
    Write-Host "`n" ("=" * 60) -ForegroundColor Cyan
    Write-Host " $title " -ForegroundColor Yellow  
    Write-Host ("=" * 60) -ForegroundColor Cyan
}

function Initialize-NodeJSSlots {
    Write-Host "`nInicializando datos de prueba para Node.js..." -ForegroundColor Yellow
    
    # Primero, creamos periodos y departamentos de prueba si no existen
    try {
        # Crear periodo de prueba
        docker exec piloto-nodejs-mysql-1 mysql -uroot -proot vacations -e "
        -- Insertar un periodo de prueba si no existe
        INSERT IGNORE INTO competition_day (id, periodId, deptId, day, algorithmVersion, seedHash, candidates)
        VALUES 
            (1, UNHEX('aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa'), UNHEX('bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb'), '2025-10-15', 'v1', UNHEX('1234'), '[]'),
            (2, UNHEX('aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa'), UNHEX('bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb'), '2025-10-16', 'v1', UNHEX('1234'), '[]'),
            (3, UNHEX('aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa'), UNHEX('bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb'), '2025-10-17', 'v1', UNHEX('1234'), '[]'),
            (4, UNHEX('aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa'), UNHEX('bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb'), '2025-10-18', 'v1', UNHEX('1234'), '[]'),
            (5, UNHEX('aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa'), UNHEX('bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb'), '2025-10-19', 'v1', UNHEX('1234'), '[]'),
            (6, UNHEX('aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa'), UNHEX('bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb'), '2025-10-20', 'v1', UNHEX('1234'), '[]'),
            (7, UNHEX('aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa'), UNHEX('bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb'), '2025-10-21', 'v1', UNHEX('1234'), '[]'),
            (8, UNHEX('aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa'), UNHEX('bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb'), '2025-10-22', 'v1', UNHEX('1234'), '[]'),
            (9, UNHEX('aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa'), UNHEX('bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb'), '2025-10-23', 'v1', UNHEX('1234'), '[]'),
            (10, UNHEX('aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa'), UNHEX('bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb'), '2025-10-24', 'v1', UNHEX('1234'), '[]');
        "

        # Crear slots disponibles
        docker exec piloto-nodejs-mysql-1 mysql -uroot -proot vacations -e "
        -- Limpiar slots existentes
        TRUNCATE day_slots;
        
        -- Crear nuevos slots
        INSERT INTO day_slots (id, period_id, dept_id, day, status, slot_no)
        SELECT 
            CONCAT(cd.id, '-', s.slot) as id,
            cd.periodId, 
            cd.deptId, 
            cd.day, 
            'AVAILABLE', 
            s.slot
        FROM competition_day cd
        CROSS JOIN (
            SELECT 1 AS slot UNION SELECT 2 UNION SELECT 3 UNION SELECT 4 UNION 
            SELECT 5 UNION SELECT 6 UNION SELECT 7 UNION SELECT 8 UNION SELECT 9 UNION SELECT 10
        ) s
        WHERE cd.periodId = UNHEX('aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa')
        LIMIT 100;
        "
        
        # Verificar los slots creados
        $slotsCount = docker exec piloto-nodejs-mysql-1 mysql -uroot -proot vacations -e "SELECT COUNT(*) AS slots_count FROM day_slots WHERE status = 'AVAILABLE';" | Select-String -Pattern '\d+' | ForEach-Object { $_.Matches[0].Value }
        
        Write-Host "Se han inicializado $slotsCount slots disponibles" -ForegroundColor Green
        return $true
    }
    catch {
        Write-Host "Error al inicializar datos: $_" -ForegroundColor Red
        return $false
    }
}

# ========== EJECUCIÓN PRINCIPAL ==========
Write-Header "BENCHMARK API NODE.JS"

# Verificar sistema
Write-Host "Verificando sistema..."
if (-not (Test-Endpoint $NODE_URL)) {
    Write-Host "`n❌ La API Node.js no está disponible" -ForegroundColor Red
    exit 1
}

# Inicializar slots
Initialize-NodeJSSlots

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
    Start-Sleep 10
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
$bestTests = $allResults | Sort-Object -Property SuccessRate -Descending

if ($passedTests) {
    $maxUsers = ($passedTests | Measure-Object -Property Users -Maximum).Maximum
    $maxRPS = ($passedTests | Measure-Object -Property RPS -Maximum).Maximum
    Write-Host "`n--- LÍMITES DEL SISTEMA ---" -ForegroundColor Yellow
    Write-Host ("Máximo usuarios concurrentes: {0}" -f $maxUsers) -ForegroundColor Green
    Write-Host ("Máximo RPS sostenido: {0}" -f $maxRPS) -ForegroundColor Green
} elseif ($bestTests) {
    # Si no hay tests pasados, usamos los mejores resultados disponibles
    $bestTest = $bestTests[0]
    Write-Host "`n--- LÍMITES DEL SISTEMA (BASADO EN MEJOR RESULTADO) ---" -ForegroundColor Yellow
    Write-Host ("Mejor resultado: {0} usuarios, {1} RPS, {2}% éxito" -f $bestTest.Users, $bestTest.RPS, $bestTest.SuccessRate) -ForegroundColor Green
}

$failedTests = $allResults | Where-Object { $_.Failed }
if ($failedTests) {
    $failPoint = ($failedTests | Measure-Object -Property Users -Minimum).Minimum
    Write-Host ("Punto de falla: {0} usuarios" -f $failPoint) -ForegroundColor Red
}

# Guardar resultados para comparación posterior
# Asegurándonos de que siempre hay un valor para las métricas importantes
# usando el mejor resultado disponible (el que tiene mejor tasa de éxito)
$bestTest = $allResults | Where-Object { $_ -ne $true } | Sort-Object -Property SuccessRate -Descending | Select-Object -First 1

$resultsJson = @{
    Name = "Node.js"
    Tests = $allResults
    # Usar el mejor resultado siempre
    MaxRPS = if ($bestTest) { $bestTest.RPS } else { 0 }
    MaxUsers = if ($bestTest) { $bestTest.Users } else { 0 }
    AvgResponseTime = if ($bestTest) { $bestTest.AvgResponseTime } else { 0 }
    Timestamp = Get-Date -Format "yyyy-MM-dd HH:mm:ss"
} | ConvertTo-Json -Depth 4

# Guardar tanto en la carpeta de scripts como en la raíz para compatibilidad
$resultsJson | Out-File -FilePath "nodejs-benchmark-results.json"
$resultsJson | Out-File -FilePath (Join-Path (Split-Path -Parent -Path $PSScriptRoot) "nodejs-benchmark-results.json")

Write-Host "`n🎯 Benchmark de Node.js completado. Resultados guardados en nodejs-benchmark-results.json" -ForegroundColor Green