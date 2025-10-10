# scripts/smart-benchmark.ps1
# Benchmark inteligente con detección automática de límites y observabilidad

param(
    [int]$MaxErrorRate = 50,        # % de errores para parar automáticamente
    [int]$MaxDuration = 600,        # Máximo 10 minutos por seguridad
    [switch]$UseObservability,      # Activar colección de métricas de observabilidad
    [int]$SampleInterval = 5        # Intervalo entre muestras (segundos)
)

$ErrorActionPreference = "Stop"

# ========== CONFIGURACIÓN ==========
$TIMESTAMP = Get-Date -Format "yyyy-MM-dd_HH-mm-ss"
$RESULTS_DIR = "benchmark-results"
$OBSERVABILITY_DIR = "$RESULTS_DIR/observability-$TIMESTAMP"

if (!(Test-Path $RESULTS_DIR)) {
    New-Item -ItemType Directory -Path $RESULTS_DIR | Out-Null
}

if ($UseObservability -and !(Test-Path $OBSERVABILITY_DIR)) {
    New-Item -ItemType Directory -Path $OBSERVABILITY_DIR | Out-Null
}

Write-Host "🧠 BENCHMARK INTELIGENTE CON AUTO-DETECCIÓN DE LÍMITES" -ForegroundColor Cyan
Write-Host "======================================================" -ForegroundColor Cyan
Write-Host "Timestamp: $TIMESTAMP" -ForegroundColor Yellow
Write-Host "Max Error Rate: $MaxErrorRate%" -ForegroundColor Yellow
Write-Host "Max Duration: $MaxDuration segundos" -ForegroundColor Yellow
Write-Host "Observabilidad: $UseObservability" -ForegroundColor Yellow
Write-Host ""

# ========== FUNCIONES DE OBSERVABILIDAD ==========

function Get-GrafanaMetrics {
    param([string]$OutputFile)
    
    try {
        Write-Host "📊 Recopilando métricas de Grafana..." -ForegroundColor Yellow
        
        # Exportar dashboard de Grafana (si está configurado)
        $grafanaUrl = "http://localhost:3001"
        $healthCheck = Invoke-RestMethod "$grafanaUrl/api/health" -TimeoutSec 5 -ErrorAction SilentlyContinue
        
        if ($healthCheck) {
            # Obtener lista de dashboards
            $dashboards = Invoke-RestMethod "$grafanaUrl/api/search" -TimeoutSec 10 -ErrorAction SilentlyContinue
            @{
                Timestamp = Get-Date
                GrafanaHealth = $healthCheck
                Dashboards = $dashboards
                Note = "Grafana disponible en $grafanaUrl"
            } | ConvertTo-Json -Depth 5 | Out-File $OutputFile
            
            Write-Host "✅ Métricas de Grafana guardadas en $OutputFile" -ForegroundColor Green
        } else {
            Write-Host "⚠️  Grafana no disponible o sin configuración" -ForegroundColor Yellow
        }
    } catch {
        Write-Host "❌ Error obteniendo métricas de Grafana: $_" -ForegroundColor Red
    }
}

function Get-JaegerTraces {
    param([string]$OutputFile, [string]$ServiceName = "vacation-api")
    
    try {
        Write-Host "🔍 Recopilando trazas de Jaeger..." -ForegroundColor Yellow
        
        $jaegerUrl = "http://localhost:16686"
        $apiUrl = "$jaegerUrl/api"
        
        # Obtener servicios disponibles
        $services = Invoke-RestMethod "$apiUrl/services" -TimeoutSec 10 -ErrorAction SilentlyContinue
        
        if ($services) {
            # Obtener trazas recientes (últimos 15 minutos)
            $endTime = [DateTimeOffset]::Now.ToUnixTimeMilliseconds() * 1000  # microsegundos
            $startTime = ([DateTimeOffset]::Now.AddMinutes(-15)).ToUnixTimeMilliseconds() * 1000
            
            $tracesUrl = "$apiUrl/traces?service=$ServiceName&start=$startTime&end=$endTime&limit=100"
            $traces = Invoke-RestMethod $tracesUrl -TimeoutSec 15 -ErrorAction SilentlyContinue
            
            @{
                Timestamp = Get-Date
                Services = $services
                TracesCount = $traces.data.Count
                Traces = $traces.data | Select-Object -First 10  # Solo las primeras 10 para no saturar
                JaegerUrl = $jaegerUrl
            } | ConvertTo-Json -Depth 8 | Out-File $OutputFile
            
            Write-Host "✅ Trazas de Jaeger guardadas en $OutputFile" -ForegroundColor Green
        } else {
            Write-Host "⚠️  Jaeger no disponible o sin trazas" -ForegroundColor Yellow
        }
    } catch {
        Write-Host "❌ Error obteniendo trazas de Jaeger: $_" -ForegroundColor Red
    }
}

function Get-DatabaseMetrics {
    param([string]$OutputFile)
    
    try {
        Write-Host "🗄️  Recopilando métricas de BD..." -ForegroundColor Yellow
        
        $dbMetrics = docker exec vacations-pilot-mysql-1 mysql -u root -proot vacations -e "
            SELECT 'connections' as metric, VARIABLE_VALUE as value FROM performance_schema.global_status WHERE VARIABLE_NAME = 'Threads_connected'
            UNION ALL
            SELECT 'queries', VARIABLE_VALUE FROM performance_schema.global_status WHERE VARIABLE_NAME = 'Queries'  
            UNION ALL
            SELECT 'slow_queries', VARIABLE_VALUE FROM performance_schema.global_status WHERE VARIABLE_NAME = 'Slow_queries'
            UNION ALL
            SELECT 'bytes_received', VARIABLE_VALUE FROM performance_schema.global_status WHERE VARIABLE_NAME = 'Bytes_received'
            UNION ALL
            SELECT 'bytes_sent', VARIABLE_VALUE FROM performance_schema.global_status WHERE VARIABLE_NAME = 'Bytes_sent'
            UNION ALL
            SELECT 'innodb_rows_read', VARIABLE_VALUE FROM performance_schema.global_status WHERE VARIABLE_NAME = 'Innodb_rows_read'
            UNION ALL
            SELECT 'innodb_rows_inserted', VARIABLE_VALUE FROM performance_schema.global_status WHERE VARIABLE_NAME = 'Innodb_rows_inserted'
            UNION ALL
            SELECT 'innodb_rows_updated', VARIABLE_VALUE FROM performance_schema.global_status WHERE VARIABLE_NAME = 'Innodb_rows_updated';
            
            SELECT 
                'day_slots_total' as metric,
                COUNT(*) as value
            FROM day_slots
            UNION ALL
            SELECT 
                'day_slots_allocated',
                COUNT(*)
            FROM day_slots WHERE status = 'ALLOCATED'
            UNION ALL
            SELECT 
                'day_slots_available', 
                COUNT(*)
            FROM day_slots WHERE status = 'AVAILABLE';
        " 2>$null
        
        @{
            Timestamp = Get-Date
            DatabaseMetrics = $dbMetrics
        } | ConvertTo-Json -Depth 3 | Out-File $OutputFile
        
        Write-Host "✅ Métricas de BD guardadas en $OutputFile" -ForegroundColor Green
    } catch {
        Write-Host "❌ Error obteniendo métricas de BD: $_" -ForegroundColor Red
    }
}

# ========== FUNCIÓN PRINCIPAL DE BENCHMARK ==========

function Start-SmartBenchmark {
    param([string]$TestConfig)
    
    Write-Host "🚀 Iniciando benchmark inteligente..." -ForegroundColor Green
    
    # Crear archivo de configuración temporal para Artillery
    $testFile = "tests/artillery/smart-test-$TIMESTAMP.yml"
    $testConfig | Out-File -FilePath $testFile
    
    # Variables de control
    $startTime = Get-Date
    $previousErrors = 0
    $consecutiveHighErrors = 0
    $stopped = $false
    $results = @()
    
    try {
        # Métricas iniciales de observabilidad
        if ($UseObservability) {
            Get-GrafanaMetrics "$OBSERVABILITY_DIR/grafana-pre.json"
            Get-JaegerTraces "$OBSERVABILITY_DIR/jaeger-pre.json"
            Get-DatabaseMetrics "$OBSERVABILITY_DIR/database-pre.json"
        }
        
        # Iniciar Artillery en background
        Write-Host "▶️  Iniciando Artillery..." -ForegroundColor Cyan
        Push-Location "tests/artillery"
        
        $artilleryJob = Start-Job -ScriptBlock {
            param($testFileName)
            artillery run $testFileName --quiet 2>&1
        } -ArgumentList "smart-test-$TIMESTAMP.yml"
        
        Pop-Location
        
        Write-Host "🔍 Monitoreando progreso (Ctrl+C para parar manualmente)..." -ForegroundColor Yellow
        Write-Host ""
        
        # Loop de monitoreo inteligente
        while (-not $stopped) {
            Start-Sleep $SampleInterval
            
            # Verificar tiempo máximo
            $elapsed = (Get-Date) - $startTime
            if ($elapsed.TotalSeconds -gt $MaxDuration) {
                Write-Host "⏰ Tiempo máximo alcanzado ($MaxDuration s), deteniendo..." -ForegroundColor Yellow
                $stopped = $true
                break
            }
            
            # Obtener resultados parciales de Artillery
            $jobOutput = Receive-Job $artilleryJob -Keep
            
            if ($jobOutput) {
                # Parsear errores y métricas
                $errorLines = $jobOutput | Where-Object { $_ -match "Error:|errors\." }
                $currentErrors = $errorLines.Count
                
                # Buscar métricas en tiempo real
                $metricsLine = $jobOutput | Where-Object { $_ -match "http\.requests:" } | Select-Object -Last 1
                $responsesLine = $jobOutput | Where-Object { $_ -match "http\.responses:" } | Select-Object -Last 1
                
                if ($metricsLine -and $responsesLine) {
                    # Extraer números de requests y responses
                    if ($metricsLine -match "(\d+)$") { $requests = [int]$matches[1] }
                    if ($responsesLine -match "(\d+)$") { $responses = [int]$matches[1] }
                    
                    if ($requests -gt 0) {
                        $errorRate = [math]::Round((($requests - $responses) / $requests) * 100, 1)
                        $successRate = [math]::Round(($responses / $requests) * 100, 1)
                        
                        # Mostrar progreso
                        Write-Host ("⏱️  {0:mm\:ss} | Requests: {1} | Responses: {2} | Error Rate: {3}% | Success: {4}%" -f 
                            $elapsed, $requests, $responses, $errorRate, $successRate) -ForegroundColor Gray
                        
                        # Verificar si debemos parar
                        if ($errorRate -gt $MaxErrorRate) {
                            $consecutiveHighErrors++
                            Write-Host "⚠️  Error rate alto: $errorRate% (consecutivo: $consecutiveHighErrors)" -ForegroundColor Yellow
                            
                            if ($consecutiveHighErrors -ge 3) {
                                Write-Host "🛑 LÍMITE ALCANZADO: Error rate >$MaxErrorRate% por 3 muestras consecutivas" -ForegroundColor Red
                                Write-Host "   Requests procesadas antes del límite: $requests" -ForegroundColor Red
                                $stopped = $true
                                break
                            }
                        } else {
                            $consecutiveHighErrors = 0
                        }
                        
                        # Guardar sample para análisis
                        $results += @{
                            Timestamp = Get-Date
                            Elapsed = $elapsed.TotalSeconds
                            Requests = $requests
                            Responses = $responses
                            ErrorRate = $errorRate
                            SuccessRate = $successRate
                        }
                    }
                }
            }
            
            # Verificar si el job terminó
            if ($artilleryJob.State -eq "Completed") {
                Write-Host "✅ Artillery completado normalmente" -ForegroundColor Green
                $stopped = $true
            } elseif ($artilleryJob.State -eq "Failed") {
                Write-Host "❌ Artillery falló" -ForegroundColor Red
                $stopped = $true
            }
        }
        
        # Parar Artillery si aún está corriendo
        if ($artilleryJob.State -eq "Running") {
            Write-Host "🛑 Deteniendo Artillery..." -ForegroundColor Yellow
            Stop-Job $artilleryJob
        }
        
        # Obtener resultados finales
        $finalOutput = Receive-Job $artilleryJob
        Remove-Job $artilleryJob
        
        # Métricas finales de observabilidad
        if ($UseObservability) {
            Get-GrafanaMetrics "$OBSERVABILITY_DIR/grafana-post.json"
            Get-JaegerTraces "$OBSERVABILITY_DIR/jaeger-post.json"
            Get-DatabaseMetrics "$OBSERVABILITY_DIR/database-post.json"
        }
        
        # Generar reporte final
        Write-Host "`n📊 GENERANDO REPORTE FINAL..." -ForegroundColor Green
        
        $reportFile = "$RESULTS_DIR/smart-benchmark-$TIMESTAMP.json"
        @{
            Timestamp = $TIMESTAMP
            Configuration = @{
                MaxErrorRate = $MaxErrorRate
                MaxDuration = $MaxDuration
                UseObservability = $UseObservability
            }
            Results = $results
            FinalMetrics = if ($results.Count -gt 0) { $results[-1] } else { $null }
            Duration = $elapsed.TotalSeconds
            StoppedReason = if ($consecutiveHighErrors -ge 3) { "ErrorRateLimit" } 
                          elseif ($elapsed.TotalSeconds -gt $MaxDuration) { "TimeLimit" } 
                          else { "Completed" }
            ArtilleryOutput = $finalOutput | Where-Object { $_ -notmatch "^Error:" } # Filtrar errores spam
        } | ConvertTo-Json -Depth 5 | Out-File $reportFile
        
        Write-Host "✅ Reporte guardado en: $reportFile" -ForegroundColor Green
        
        if ($UseObservability) {
            Write-Host "📈 Métricas de observabilidad en: $OBSERVABILITY_DIR" -ForegroundColor Green
            Write-Host "   - Grafana: http://localhost:3001" -ForegroundColor Gray
            Write-Host "   - Jaeger: http://localhost:16686" -ForegroundColor Gray
        }
        
    } finally {
        # Limpiar archivo temporal
        if (Test-Path $testFile) {
            Remove-Item $testFile -ErrorAction SilentlyContinue
        }
    }
}

# ========== CONFIGURACIÓN DE TEST INTELIGENTE ==========

$smartTestConfig = @"
config:
  target: "http://localhost:3000"
  phases:
    - duration: 60
      arrivalRate: 50
      name: "Warm-up Phase"
    - duration: 120  
      arrivalRate: 100
      name: "Normal Load Phase"
    - duration: 180
      arrivalRate: 200
      name: "Heavy Load Phase"
    - duration: 240
      arrivalRate: 400
      name: "Stress Phase"
    - duration: 300
      arrivalRate: 600
      name: "Breaking Point Phase"
  processor: "./functions.js"
  defaults:
    headers:
      Content-Type: "application/json"

scenarios:
  - weight: 70
    name: "Day requests"
    flow:
      - function: "generateRandomDay"
      - post:
          url: "/requests/day"
          headers:
            Idempotency-Key: "{{ \$uuid }}"
          json:
            periodIdHex: "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"
            deptIdHex: "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb"
            employeeIdHex: "{{ employeeId }}"
            day: "{{ randomDay }}"

  - weight: 20
    name: "Week requests"
    flow:
      - function: "generateRandomWeekStart"
      - post:
          url: "/requests/week"
          headers:
            Idempotency-Key: "{{ \$uuid }}"
          json:
            periodIdHex: "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"
            deptIdHex: "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb"
            employeeIdHex: "{{ employeeId }}"
            startDay: "{{ weekStart }}"

  - weight: 10
    name: "Health checks"
    flow:
      - get:
          url: "/health"
"@

# ========== PREPARACIÓN ==========

Write-Host "🔄 Preparando entorno..." -ForegroundColor Yellow
& pwsh .\scripts\reset-test-data.ps1

# ========== EJECUCIÓN ==========

Start-SmartBenchmark $smartTestConfig

Write-Host "`n🎉 BENCHMARK INTELIGENTE COMPLETADO" -ForegroundColor Green
Write-Host "📁 Resultados en: $RESULTS_DIR" -ForegroundColor Cyan

if ($UseObservability) {
    Write-Host "`n🔗 ENLACES DE OBSERVABILIDAD:" -ForegroundColor Cyan
    Write-Host "   📊 Grafana: http://localhost:3001" -ForegroundColor Gray
    Write-Host "   🔍 Jaeger: http://localhost:16686" -ForegroundColor Gray
    Write-Host "   🗄️  MySQL: localhost:3306" -ForegroundColor Gray
}