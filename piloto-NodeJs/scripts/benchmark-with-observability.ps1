# scripts/benchmark-with-observability.ps1
# Benchmark avanzado con observabilidad completa y detección inteligente de límites

param(
    [ValidateSet("quick", "gradual", "stress", "sustained")]
    [string]$TestType = "gradual",
    [int]$MaxErrorThreshold = 40,    # % de errores para considerar límite alcanzado
    [int]$ErrorSamples = 3,          # Muestras consecutivas con errores altos
    [switch]$CollectObservability    # Recopilar datos de observabilidad
)

$ErrorActionPreference = "Continue"  # No parar por errores menores

# ========== CONFIGURACIÓN ==========
$TIMESTAMP = Get-Date -Format "yyyy-MM-dd_HH-mm-ss"
$RESULTS_DIR = "benchmark-results"
$OBSERVABILITY_DIR = "$RESULTS_DIR/observability-$TIMESTAMP"

if (!(Test-Path $RESULTS_DIR)) { New-Item -ItemType Directory -Path $RESULTS_DIR | Out-Null }
if ($CollectObservability -and !(Test-Path $OBSERVABILITY_DIR)) { 
    New-Item -ItemType Directory -Path $OBSERVABILITY_DIR | Out-Null 
}

Write-Host "🎯 BENCHMARK CON OBSERVABILIDAD AVANZADA" -ForegroundColor Cyan
Write-Host "=========================================" -ForegroundColor Cyan
Write-Host "Test Type: $TestType" -ForegroundColor Yellow
Write-Host "Error Threshold: $MaxErrorThreshold%" -ForegroundColor Yellow
Write-Host "Observability: $CollectObservability" -ForegroundColor Yellow
Write-Host "Timestamp: $TIMESTAMP" -ForegroundColor Gray
Write-Host ""

# ========== VERIFICAR SERVICIOS ==========
function Test-ServiceAvailability {
    $services = @{
        "API" = "http://localhost:3000/health"
        "Grafana" = "http://localhost:3001/api/health" 
        "Prometheus" = "http://localhost:9090/-/healthy"
        "Jaeger" = "http://localhost:16686/api/services"
    }
    
    Write-Host "🔍 Verificando servicios de observabilidad..." -ForegroundColor Yellow
    
    foreach ($service in $services.GetEnumerator()) {
        try {
            $response = Invoke-RestMethod $service.Value -TimeoutSec 5 -ErrorAction Stop
            Write-Host "  ✅ $($service.Key): Disponible" -ForegroundColor Green
        } catch {
            Write-Host "  ⚠️  $($service.Key): No disponible ($($service.Value))" -ForegroundColor Yellow
        }
    }
    Write-Host ""
}

# ========== RECOPILAR MÉTRICAS DE OBSERVABILIDAD ==========
function Get-ObservabilitySnapshot {
    param([string]$Phase)
    
    if (-not $CollectObservability) { return }
    
    $snapshotDir = "$OBSERVABILITY_DIR/$Phase"
    if (!(Test-Path $snapshotDir)) { New-Item -ItemType Directory -Path $snapshotDir | Out-Null }
    
    Write-Host "📊 Recopilando snapshot de observabilidad ($Phase)..." -ForegroundColor Cyan
    
    # Prometheus Metrics
    try {
        $prometheusTargets = Invoke-RestMethod "http://localhost:9090/api/v1/targets" -TimeoutSec 10
        $prometheusTargets | ConvertTo-Json -Depth 5 | Out-File "$snapshotDir/prometheus-targets.json"
        
        # Query específicas para el benchmark
        $queries = @(
            "up",
            "node_memory_MemAvailable_bytes",
            "node_cpu_seconds_total",
            "mysql_up",
            "mysql_global_status_threads_connected"
        )
        
        foreach ($query in $queries) {
            try {
                $result = Invoke-RestMethod "http://localhost:9090/api/v1/query?query=$query" -TimeoutSec 5
                $result | ConvertTo-Json -Depth 5 | Out-File "$snapshotDir/prometheus-$query.json"
            } catch {
                Write-Host "    ⚠️  Query '$query' falló: $_" -ForegroundColor Yellow
            }
        }
        Write-Host "    ✅ Métricas de Prometheus guardadas" -ForegroundColor Green
    } catch {
        Write-Host "    ❌ Error con Prometheus: $_" -ForegroundColor Red
    }
    
    # Jaeger Traces
    try {
        $services = Invoke-RestMethod "http://localhost:16686/api/services" -TimeoutSec 10
        $services | ConvertTo-Json -Depth 3 | Out-File "$snapshotDir/jaeger-services.json"
        Write-Host "    ✅ Servicios de Jaeger guardados" -ForegroundColor Green
    } catch {
        Write-Host "    ❌ Error con Jaeger: $_" -ForegroundColor Red
    }
    
    # MySQL Metrics
    try {
        $mysqlStats = docker exec vacations-pilot-mysql-1 mysql -u root -proot -e "
            SELECT 'timestamp' as metric, NOW() as value
            UNION ALL SELECT 'threads_connected', VARIABLE_VALUE FROM performance_schema.global_status WHERE VARIABLE_NAME = 'Threads_connected'
            UNION ALL SELECT 'queries_total', VARIABLE_VALUE FROM performance_schema.global_status WHERE VARIABLE_NAME = 'Queries'
            UNION ALL SELECT 'bytes_received', VARIABLE_VALUE FROM performance_schema.global_status WHERE VARIABLE_NAME = 'Bytes_received'
            UNION ALL SELECT 'bytes_sent', VARIABLE_VALUE FROM performance_schema.global_status WHERE VARIABLE_NAME = 'Bytes_sent';
            SELECT COUNT(*) as total_slots FROM vacations.day_slots;
            SELECT status, COUNT(*) as count FROM vacations.day_slots GROUP BY status;
        " 2>$null
        
        $mysqlStats | Out-File "$snapshotDir/mysql-stats.txt"
        Write-Host "    ✅ Estadísticas de MySQL guardadas" -ForegroundColor Green
    } catch {
        Write-Host "    ❌ Error con MySQL: $_" -ForegroundColor Red
    }
    
    # Docker Stats
    try {
        $dockerStats = docker stats --no-stream --format "table {{.Name}}\t{{.CPUPerc}}\t{{.MemUsage}}\t{{.NetIO}}\t{{.BlockIO}}"
        $dockerStats | Out-File "$snapshotDir/docker-stats.txt"
        Write-Host "    ✅ Estadísticas de Docker guardadas" -ForegroundColor Green
    } catch {
        Write-Host "    ❌ Error con Docker stats: $_" -ForegroundColor Red
    }
}

# ========== CONFIGURACIONES DE TEST ==========
$testConfigs = @{
    "quick" = @{
        Duration = 120
        MaxRPS = 100
        Description = "Test rápido de 2 minutos"
    }
    "gradual" = @{
        Duration = 300  
        MaxRPS = 400
        Description = "Incremento gradual hasta encontrar límites"
    }
    "stress" = @{
        Duration = 180
        MaxRPS = 600
        Description = "Test de estrés intenso"
    }
    "sustained" = @{
        Duration = 600
        MaxRPS = 200
        Description = "Carga sostenida por 10 minutos"
    }
}

$config = $testConfigs[$TestType]

# ========== CREAR CONFIGURACIÓN DE ARTILLERY ==========
$artilleryConfig = @"
config:
  target: "http://localhost:3000"
  phases:
    - duration: 30
      arrivalRate: 10
      name: "Warmup"
    - duration: $($config.Duration)
      arrivalRate: $($config.MaxRPS)
      name: "$($config.Description)"
  processor: "./functions.js"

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

# ========== EJECUCIÓN PRINCIPAL ==========

# Verificar servicios
Test-ServiceAvailability

# Preparar datos
Write-Host "🔄 Preparando datos de prueba..." -ForegroundColor Yellow
& pwsh .\scripts\reset-test-data.ps1 2>$null

# Snapshot inicial
Get-ObservabilitySnapshot "pre-test"

# Crear archivo de test temporal
$testFile = "tests/artillery/observability-test-$TIMESTAMP.yml"
$artilleryConfig | Out-File -FilePath $testFile

try {
    Write-Host "🚀 Iniciando benchmark: $($config.Description)" -ForegroundColor Green
    Write-Host "   Duración: $($config.Duration)s, RPS objetivo: $($config.MaxRPS)" -ForegroundColor Gray
    Write-Host "   Archivo de resultados: benchmark-results/observability-$TIMESTAMP-*" -ForegroundColor Gray
    Write-Host ""
    
    $startTime = Get-Date
    $highErrorCount = 0
    
    # Ejecutar Artillery con monitoreo inteligente
    Push-Location "tests/artillery"
    
    # Iniciar Artillery en background
    $artilleryJob = Start-Job -ScriptBlock {
        param($testFileName, $outputFile)
        artillery run $testFileName --output $outputFile 2>&1 | ForEach-Object {
            # Filtrar líneas de "Error:" repetitivas para evitar spam
            if ($_ -notmatch "^Error:\s*$") {
                $_
            }
        }
    } -ArgumentList "observability-test-$TIMESTAMP.yml", "$env:TEMP/artillery-$TIMESTAMP.json"
    
    Pop-Location
    
    # Monitoreo en tiempo real
    Write-Host "📊 Monitoreando progreso (presiona Ctrl+C para detener manualmente)..." -ForegroundColor Cyan
    
    while ($artilleryJob.State -eq "Running") {
        Start-Sleep 10
        
        # Obtener output parcial
        $output = Receive-Job $artilleryJob -Keep
        
        # Buscar métricas relevantes en las últimas líneas
        $recentLines = $output | Select-Object -Last 20
        $metricsLine = $recentLines | Where-Object { $_ -match "http\.requests:\s*\.+\s*(\d+)" } | Select-Object -Last 1
        $responsesLine = $recentLines | Where-Object { $_ -match "http\.responses:\s*\.+\s*(\d+)" } | Select-Object -Last 1
        $errorsLine = $recentLines | Where-Object { $_ -match "errors\." } | Measure-Object
        
        if ($metricsLine -and $responsesLine) {
            if ($metricsLine -match "(\d+)$") { $requests = [int]$matches[1] }
            if ($responsesLine -match "(\d+)$") { $responses = [int]$matches[1] }
            
            if ($requests -gt 100) {  # Solo mostrar cuando hay datos significativos
                $errorRate = [math]::Round((($requests - $responses) / $requests) * 100, 1)
                $elapsed = (Get-Date) - $startTime
                
                Write-Host ("⏱️  {0:mm\:ss} | Requests: {1,5} | Responses: {2,5} | Error Rate: {3,5}%" -f 
                    $elapsed, $requests, $responses, $errorRate) -ForegroundColor Gray
                
                # Detectar si hemos alcanzado el límite
                if ($errorRate -gt $MaxErrorThreshold) {
                    $highErrorCount++
                    Write-Host "    ⚠️  Error rate alto detectado ($errorRate%) - Muestra $highErrorCount/$ErrorSamples" -ForegroundColor Yellow
                    
                    if ($highErrorCount -ge $ErrorSamples) {
                        Write-Host "    🛑 LÍMITE ALCANZADO - Deteniendo test automáticamente" -ForegroundColor Red
                        Stop-Job $artilleryJob
                        break
                    }
                } else {
                    $highErrorCount = 0
                }
            }
        }
    }
    
    # Recopilar resultados finales
    Write-Host "📥 Recopilando resultados finales..." -ForegroundColor Yellow
    $finalOutput = Receive-Job $artilleryJob
    Remove-Job $artilleryJob
    
    # Snapshot final
    Get-ObservabilitySnapshot "post-test"
    
    # Generar reporte final filtrado (sin spam de errores)
    $cleanOutput = $finalOutput | Where-Object { 
        $_ -notmatch "^Error:\s*$" -and 
        $_ -notmatch "^\s*Error:\s*$" -and
        $_ -ne "Error: " -and
        $_ -ne "Error:" 
    }
    
    $reportFile = "$RESULTS_DIR/observability-$TIMESTAMP-results.txt"
    $cleanOutput | Out-File $reportFile
    
    # Generar resumen JSON
    $summaryFile = "$RESULTS_DIR/observability-$TIMESTAMP-summary.json"
    @{
        Timestamp = $TIMESTAMP
        TestType = $TestType
        Configuration = $config
        Duration = ((Get-Date) - $startTime).TotalSeconds
        StoppedDueToErrors = $highErrorCount -ge $ErrorSamples
        ObservabilityCollected = $CollectObservability
        OutputFile = $reportFile
        ObservabilityDir = if ($CollectObservability) { $OBSERVABILITY_DIR } else { $null }
    } | ConvertTo-Json -Depth 3 | Out-File $summaryFile
    
    Write-Host ""
    Write-Host "✅ BENCHMARK COMPLETADO" -ForegroundColor Green
    Write-Host "📄 Resultados: $reportFile" -ForegroundColor Cyan
    Write-Host "📊 Resumen: $summaryFile" -ForegroundColor Cyan
    
    if ($CollectObservability) {
        Write-Host "📈 Observabilidad: $OBSERVABILITY_DIR" -ForegroundColor Cyan
        Write-Host ""
        Write-Host "🔗 Enlaces de observabilidad:" -ForegroundColor Yellow
        Write-Host "   📊 Grafana:    http://localhost:3001" -ForegroundColor Gray
        Write-Host "   📈 Prometheus: http://localhost:9090" -ForegroundColor Gray  
        Write-Host "   🔍 Jaeger:     http://localhost:16686" -ForegroundColor Gray
    }
    
} finally {
    # Limpiar archivo temporal
    if (Test-Path $testFile) {
        Remove-Item $testFile -ErrorAction SilentlyContinue
    }
}