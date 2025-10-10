# scripts/run-benchmarks-comparison.ps1
# Script para ejecutar pruebas comparativas entre las versiones Node.js y .NET

$ErrorActionPreference = "Stop"

# ========== Configuración ==========
$NODE_URL = "http://localhost:3000"  # API Node.js
$NET_URL = "http://localhost:5000"   # API .NET

# ========== Funciones ==========
function Write-Header($title) {
    Write-Host "`n`n"
    Write-Host ("=" * 80) -ForegroundColor Cyan
    Write-Host (" " + $title.ToUpper() + " ") -ForegroundColor Yellow -BackgroundColor DarkBlue
    Write-Host ("=" * 80) -ForegroundColor Cyan
}

function Test-Endpoint($name, $url) {
    Write-Host "Verificando disponibilidad de $name... " -NoNewline
    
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

function Measure-Performance($name, $url, $count = 100) {
    $times = @()
    $successes = 0
    $errors = 0
    $periodId = ""
    $deptId = ""
    
    # Configurar IDs según la API que estamos probando
    if ($name -eq "Node.js") {
        $periodId = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"
        $deptId = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb"
        $dateFormat = "yyyy-MM-dd"
    } else {
        $periodId = "11111111111111111111111111111111"
        $deptId = "22222222222222222222222222222222"
        $dateFormat = "yyyy-MM-dd"
    }
    
    Write-Host "`nRealizando $count llamadas a $name..." -ForegroundColor Yellow
    
    for ($i = 1; $i -le $count; $i++) {
        $empId = [Guid]::NewGuid().ToString("N")
        if ($name -eq "Node.js") {
            $day = (Get-Date).AddDays(($i % 10) + 1).ToString($dateFormat)
        } else {
            $day = (Get-Date -Year 2023 -Month 1 -Day 1).AddDays(($i % 10)).ToString($dateFormat)
        }
        
        $payload = @{
            periodIdHex = $periodId
            deptIdHex = $deptId
            employeeIdHex = $empId
            day = $day
        } | ConvertTo-Json
        
        try {
            $sw = [System.Diagnostics.Stopwatch]::StartNew()
            Invoke-WebRequest -Uri "$url/requests/day" -Method POST `
                            -Body $payload -ContentType "application/json" -TimeoutSec 5 | Out-Null
            $sw.Stop()
            
            $times += $sw.ElapsedMilliseconds
            $successes++
            
            # Mostrar progreso
            if ($i % 10 -eq 0) {
                Write-Host "." -NoNewline -ForegroundColor Green
            }
        }
        catch {
            $errors++
            Write-Host "x" -NoNewline -ForegroundColor Red
        }
    }
    
    Write-Host " Completado" -ForegroundColor Green
    
    # Calcular estadísticas
    $stats = $times | Measure-Object -Average -Minimum -Maximum -Sum
    
    return @{
        Name = $name
        Count = $count
        Successes = $successes
        Errors = $errors
        AvgMs = [math]::Round($stats.Average, 2)
        MinMs = $stats.Minimum
        MaxMs = $stats.Maximum
        TotalMs = $stats.Sum
    }
}

function Reset-NodeJSData {
    Write-Host "`nReseteando datos de prueba para Node.js..." -ForegroundColor Yellow
    
    try {
        docker exec piloto-nodejs-mysql-1 mysql -uroot -pexample vac -e "
        UPDATE day_slots 
        SET status = 0, employee_id = NULL
        WHERE period_id = 1;
        DELETE FROM idempotency_keys;
        DELETE FROM audit_events;
        "
        Write-Host "Datos reseteados correctamente para Node.js" -ForegroundColor Green
        return $true
    }
    catch {
        Write-Host "Error al resetear datos para Node.js: $_" -ForegroundColor Red
        return $false
    }
}

function Reset-DotNetData {
    Write-Host "`nReseteando datos de prueba para .NET..." -ForegroundColor Yellow
    
    try {
        docker exec piloto-net-mysql-1 mysql -uroot -proot vacations -e "
        UPDATE day_slots 
        SET status = 'AVAILABLE', employee_id = NULL, held_until = NULL;
        DELETE FROM idempotency_keys;
        DELETE FROM audit_events;
        "
        Write-Host "Datos reseteados correctamente para .NET" -ForegroundColor Green
        return $true
    }
    catch {
        Write-Host "Error al resetear datos para .NET: $_" -ForegroundColor Red
        return $false
    }
}

function Test-Concurrency($api, $url, $users=10, $requests=10) {
    Write-Host "`nProbando $api con $users usuarios concurrentes ($requests peticiones por usuario)..." -ForegroundColor Yellow
    
    $periodId = ""
    $deptId = ""
    $day = ""
    
    # Configurar IDs según la API que estamos probando
    if ($api -eq "Node.js") {
        Reset-NodeJSData
        $periodId = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"
        $deptId = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb"
        $day = "2023-08-15" # Un día específico para Node.js
    } else {
        Reset-DotNetData
        $periodId = "11111111111111111111111111111111"
        $deptId = "22222222222222222222222222222222"
        $day = "2023-01-01" # Un día específico para .NET
    }

    $jobs = @()
    $startTime = Get-Date
    
    for ($u = 1; $u -le $users; $u++) {
        $jobs += Start-Job -ScriptBlock {
            param($baseUrl, $numRequests, $userId, $periodIdParam, $deptIdParam, $dayParam)
            
            $results = @()
            
            for ($i = 1; $i -le $numRequests; $i++) {
                $empId = [Guid]::NewGuid().ToString("N")
                
                $payload = @{
                    periodIdHex = $periodIdParam
                    deptIdHex = $deptIdParam
                    employeeIdHex = $empId
                    day = $dayParam
                }
                
                try {
                    $sw = [System.Diagnostics.Stopwatch]::StartNew()
                    Invoke-RestMethod -Uri "$baseUrl/requests/day" -Method POST `
                                -Body ($payload | ConvertTo-Json) -ContentType "application/json" -TimeoutSec 5 | Out-Null
                    $sw.Stop()
                    
                    $status = 200
                    $success = $true
                } catch {
                    $sw.Stop()
                    $status = if ($_.Exception.Response) { $_.Exception.Response.StatusCode.value__ } else { 500 }
                    $success = $false
                }
                
                $results += @{
                    UserId = $userId
                    RequestNum = $i
                    TimeMs = $sw.ElapsedMilliseconds
                    StatusCode = $status
                    Success = $success
                }
                
                # Pequeña pausa aleatoria
                Start-Sleep -Milliseconds (Get-Random -Minimum 10 -Maximum 50)
            }
            
            return $results
        } -ArgumentList $url, $requests, $u, $periodId, $deptId, $day
    }
    
    # Esperar a que terminen todos los trabajos
    Wait-Job -Job $jobs | Out-Null
    $endTime = Get-Date
    $totalTime = ($endTime - $startTime).TotalSeconds
    
    # Recopilar resultados
    $allResults = @()
    foreach ($j in $jobs) {
        $allResults += $j | Receive-Job
    }
    $jobs | Remove-Job | Out-Null
    
    # Calcular estadísticas
    $successes = ($allResults | Where-Object { $_.Success -eq $true }).Count
    $conflicts = ($allResults | Where-Object { $_.StatusCode -eq 409 }).Count
    $errors = ($allResults | Where-Object { $_.Success -eq $false -and $_.StatusCode -ne 409 }).Count
    $times = $allResults | Select-Object -ExpandProperty TimeMs
    $avgTime = [math]::Round(($times | Measure-Object -Average).Average, 2)
    
    return @{
        API = $api
        TotalRequests = $allResults.Count
        Successes = $successes
        Conflicts = $conflicts
        Errors = $errors
        AvgTimeMs = $avgTime
        TotalTimeS = [math]::Round($totalTime, 2)
        RPS = [math]::Round($allResults.Count / $totalTime, 2)
    }
}

# ========== Ejecución Principal ==========
Write-Header "Comparativa de Rendimiento: Node.js vs .NET"

# Iniciar ambas versiones si no están corriendo
Write-Host "`nAsegurándonos de que ambas APIs estén disponibles..."

# Iniciar Node.js si no está disponible
if (-not (Test-Endpoint "Node.js API" $NODE_URL)) {
    Write-Host "Iniciando contenedores de Node.js..." -ForegroundColor Yellow
    Set-Location -Path d:\Proyectos\Vacaciones\vacations-pilot\piloto-NodeJs
    docker-compose up -d
    Start-Sleep 10 # Dar tiempo a que arranque
}

# Iniciar .NET si no está disponible
if (-not (Test-Endpoint ".NET API" $NET_URL)) {
    Write-Host "Iniciando contenedores de .NET..." -ForegroundColor Yellow
    Set-Location -Path d:\Proyectos\Vacaciones\vacations-pilot\piloto-Net
    docker-compose up -d
    Start-Sleep 10 # Dar tiempo a que arranque
}

# Verificar disponibilidad de APIs nuevamente
$nodeAvailable = Test-Endpoint "Node.js API" $NODE_URL
$netAvailable = Test-Endpoint ".NET API" $NET_URL

if (-not ($nodeAvailable -and $netAvailable)) {
    Write-Host "`n❌ Las dos APIs deben estar disponibles para ejecutar las pruebas comparativas" -ForegroundColor Red
    exit 1
}

# Resetear datos para pruebas limpias
Reset-NodeJSData
Reset-DotNetData

# Prueba 1: Medida de rendimiento secuencial
Write-Host "`n=== Prueba de Rendimiento Secuencial ===" -ForegroundColor Cyan

$nodeStats = Measure-Performance "Node.js" $NODE_URL 100
$netStats = Measure-Performance ".NET" $NET_URL 100

Write-Host "`n=== Resultados de Rendimiento ===" -ForegroundColor Magenta
$comparison = @(
    [PSCustomObject]@{
        API = $nodeStats.Name
        "Resp. Promedio" = "$($nodeStats.AvgMs) ms"
        "Min" = "$($nodeStats.MinMs) ms"
        "Max" = "$($nodeStats.MaxMs) ms"
        "Éxito" = "$($nodeStats.Successes)/$($nodeStats.Count)"
    },
    [PSCustomObject]@{
        API = $netStats.Name
        "Resp. Promedio" = "$($netStats.AvgMs) ms"
        "Min" = "$($netStats.MinMs) ms"
        "Max" = "$($netStats.MaxMs) ms"
        "Éxito" = "$($netStats.Successes)/$($netStats.Count)"
    }
)
$comparison | Format-Table -AutoSize

# Calcular mejora/degradación
$percentDiff = if ($nodeStats.AvgMs -gt 0) { 
    [math]::Round((($nodeStats.AvgMs - $netStats.AvgMs) / $nodeStats.AvgMs) * 100, 1) 
} else { 0 }

if ($percentDiff -gt 0) {
    Write-Host "➡️ .NET es $percentDiff% más rápido que Node.js" -ForegroundColor Green
} elseif ($percentDiff -lt 0) {
    Write-Host "➡️ .NET es $([math]::Abs($percentDiff))% más lento que Node.js" -ForegroundColor Yellow
} else {
    Write-Host "➡️ Rendimiento similar entre ambas implementaciones" -ForegroundColor Cyan
}

# Prueba 2: Prueba de concurrencia
Write-Host "`n=== Prueba de Concurrencia (10 usuarios simultáneos) ===" -ForegroundColor Cyan

$nodeConcurrency = Test-Concurrency "Node.js" $NODE_URL 10 10
$netConcurrency = Test-Concurrency ".NET" $NET_URL 10 10

Write-Host "`n=== Resultados de Concurrencia ===" -ForegroundColor Magenta
$concurrencyComparison = @(
    [PSCustomObject]@{
        API = $nodeConcurrency.API
        "RPS" = $nodeConcurrency.RPS
        "Tiempo Medio" = "$($nodeConcurrency.AvgTimeMs) ms"
        "Exitosas" = $nodeConcurrency.Successes
        "Conflictos" = $nodeConcurrency.Conflicts
        "Errores" = $nodeConcurrency.Errors
    },
    [PSCustomObject]@{
        API = $netConcurrency.API
        "RPS" = $netConcurrency.RPS
        "Tiempo Medio" = "$($netConcurrency.AvgTimeMs) ms"
        "Exitosas" = $netConcurrency.Successes
        "Conflictos" = $netConcurrency.Conflicts
        "Errores" = $netConcurrency.Errors
    }
)
$concurrencyComparison | Format-Table -AutoSize

# Resumen final
Write-Header "Conclusión"
$rpsImprovement = if ($nodeConcurrency.RPS -gt 0) {
    [math]::Round((($netConcurrency.RPS - $nodeConcurrency.RPS) / $nodeConcurrency.RPS) * 100, 1)
} else { 0 }

Write-Host "`n📊 COMPARATIVA FINAL NODE.JS VS .NET:" -ForegroundColor Yellow
Write-Host "- Peticiones secuenciales: .NET es $percentDiff% $(if ($percentDiff -gt 0) { 'más rápido' } else { 'más lento' })" -ForegroundColor $(if ($percentDiff -gt 0) { 'Green' } else { 'Red' })
Write-Host "- Peticiones concurrentes: .NET procesa $rpsImprovement% $(if ($rpsImprovement -gt 0) { 'más' } else { 'menos' }) RPS" -ForegroundColor $(if ($rpsImprovement -gt 0) { 'Green' } else { 'Red' })
Write-Host "- Errores: .NET: $($netConcurrency.Errors), Node.js: $($nodeConcurrency.Errors)" -ForegroundColor $(if ($netConcurrency.Errors -le $nodeConcurrency.Errors) { 'Green' } else { 'Red' })

Write-Host "`n🎯 Pruebas comparativas completadas." -ForegroundColor Cyan