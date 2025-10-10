# scripts/benchmark-complete.ps1
# Benchmark completo del sistema de vacaciones
# Mide rendimiento, capacidad, límites y recursos del sistema

param(
    [string]$TestType = "all",  # all, gradual, stress, sustained
    [switch]$SkipPrep,          # Saltar preparación de datos
    [switch]$MonitorResources   # Activar monitoreo de recursos
)

$ErrorActionPreference = "Stop"

# ========== CONFIGURACIÓN ==========
$BENCHMARK_DIR = "tests/artillery"
$RESULTS_DIR = "benchmark-results"
$TIMESTAMP = Get-Date -Format "yyyy-MM-dd_HH-mm-ss"

# Crear directorio de resultados
if (!(Test-Path $RESULTS_DIR)) {
    New-Item -ItemType Directory -Path $RESULTS_DIR | Out-Null
}

Write-Host "🚀 BENCHMARK COMPLETO DEL PILOTO DE VACACIONES" -ForegroundColor Cyan
Write-Host "=============================================" -ForegroundColor Cyan
Write-Host "Timestamp: $TIMESTAMP" -ForegroundColor Yellow
Write-Host "Test Type: $TestType" -ForegroundColor Yellow
Write-Host ""

# ========== FUNCIONES AUXILIARES ==========

function Write-Section($title) {
    Write-Host "`n📊 $title" -ForegroundColor Green
    Write-Host ("=" * ($title.Length + 3)) -ForegroundColor Green
}

function Get-SystemMetrics {
    $metrics = @{}
    
    # Métricas del sistema host
    try {
        $cpu = (Get-CimInstance -ClassName Win32_Processor | Measure-Object -Property LoadPercentage -Average).Average
        $memInfo = Get-CimInstance -ClassName Win32_OperatingSystem
        $memTotal = [math]::Round($memInfo.TotalVisibleMemorySize / 1KB, 0)
        $memAvailable = [math]::Round($memInfo.FreePhysicalMemory / 1KB, 0)
        $memUsed = $memTotal - $memAvailable
        
        $metrics.HostCPU = [math]::Round($cpu, 2)
        $metrics.HostMemoryUsed = $memUsed
        $metrics.HostMemoryTotal = $memTotal
        $metrics.HostMemoryPercent = [math]::Round($memUsed / $memTotal * 100, 2)
    } catch {
        $metrics.HostCPU = 0
        $metrics.HostMemoryUsed = 0
        $metrics.HostMemoryTotal = 0
        $metrics.HostMemoryPercent = 0
    }
    
    # Métricas de Docker
    try {
        $dockerStats = docker stats --no-stream --format "table {{.Name}}\t{{.CPUPerc}}\t{{.MemUsage}}" | Select-Object -Skip 1
        $metrics.DockerContainers = @()
        
        foreach ($line in $dockerStats) {
            if ($line -match "^(\S+)\s+([\d.]+)%\s+([\d.]+\w+)\s*/\s*([\d.]+\w+)") {
                $metrics.DockerContainers += @{
                    Name = $matches[1]
                    CPU = $matches[2]
                    MemoryUsed = $matches[3]
                    MemoryTotal = $matches[4]
                }
            }
        }
    } catch {
        Write-Warning "No se pudieron obtener métricas de Docker: $_"
        $metrics.DockerContainers = @()
    }
    
    return $metrics
}

function Get-DatabaseMetrics {
    try {
        $dbStats = docker exec vacations-pilot-mysql-1 mysql -u root -proot vacations -e "
            SHOW STATUS LIKE 'Threads_connected';
            SHOW STATUS LIKE 'Queries';
            SHOW STATUS LIKE 'Bytes_received';
            SHOW STATUS LIKE 'Bytes_sent';
            SELECT 
                COUNT(*) as total_slots,
                SUM(CASE WHEN status='ALLOCATED' THEN 1 ELSE 0 END) as allocated_slots,
                SUM(CASE WHEN status='AVAILABLE' THEN 1 ELSE 0 END) as available_slots
            FROM day_slots;
        " 2>$null
        
        return $dbStats
    } catch {
        Write-Warning "No se pudieron obtener métricas de BD: $_"
        return "Error getting DB metrics"
    }
}

function Reset-TestData {
    Write-Host "🔄 Reseteando datos para benchmark..." -ForegroundColor Yellow
    & pwsh .\scripts\reset-test-data.ps1
}

function Invoke-ArtilleryTest($testFile, $outputFile) {
    Write-Host "▶️  Ejecutando: $testFile" -ForegroundColor Cyan
    
    # Verificar que Artillery está instalado
    try {
        npm list artillery -g 2>$null | Out-Null
        if ($LASTEXITCODE -ne 0) {
            Write-Host "⚠️  Instalando Artillery..." -ForegroundColor Yellow
            npm install -g artillery
        }
    } catch {
        Write-Host "⚠️  Instalando Artillery..." -ForegroundColor Yellow
        npm install -g artillery
    }
    
    $startTime = Get-Date
    $preMetrics = Get-SystemMetrics
    
    try {
        # Ejecutar Artillery desde el directorio correcto
        Push-Location $BENCHMARK_DIR
        artillery run $testFile --output "$env:TEMP\artillery-$TIMESTAMP.json" | Tee-Object -FilePath "../../$outputFile"
        Pop-Location
        
        $endTime = Get-Date
        $duration = $endTime - $startTime
        
        # Métricas post-test
        $postMetrics = Get-SystemMetrics
        
        # Guardar métricas del sistema
        $metricsFile = $outputFile -replace ".txt", "-metrics.json"
        @{
            TestFile = $testFile
            StartTime = $startTime
            EndTime = $endTime
            Duration = $duration.TotalMinutes
            PreMetrics = $preMetrics
            PostMetrics = $postMetrics
            DatabaseMetrics = Get-DatabaseMetrics
        } | ConvertTo-Json -Depth 10 | Out-File $metricsFile
        
        Write-Host "✅ Completado en $([math]::Round($duration.TotalMinutes, 2)) minutos" -ForegroundColor Green
        
        # Generar reporte HTML si existe el JSON
        $jsonFile = "$env:TEMP\artillery-$TIMESTAMP.json"
        if (Test-Path $jsonFile) {
            $htmlFile = $outputFile -replace ".txt", ".html"
            Push-Location $BENCHMARK_DIR
            artillery report "$jsonFile" --output "../../$htmlFile"
            Pop-Location
            Write-Host "📈 Reporte HTML: $htmlFile" -ForegroundColor Cyan
        }
        
    } catch {
        Pop-Location
        Write-Error "Error ejecutando $testFile : $_"
    }
}

# ========== PREPARACIÓN ==========

Write-Section "PREPARACIÓN DEL SISTEMA"

# Verificar que Docker está corriendo
Write-Host "🐳 Verificando Docker..." -ForegroundColor Yellow
docker ps 2>$null | Out-Null
if ($LASTEXITCODE -ne 0) {
    Write-Error "Docker no está corriendo. Inicia Docker Desktop y vuelve a intentar."
}

# Verificar servicios
Write-Host "🔍 Verificando servicios..." -ForegroundColor Yellow
$services = docker ps --format "{{.Names}}" | Where-Object { $_ -match "vacations-pilot" }
Write-Host "Servicios activos: $($services -join ', ')" -ForegroundColor Gray

# Métricas iniciales del sistema
$initialMetrics = Get-SystemMetrics
Write-Host "💻 Sistema - CPU: $($initialMetrics.HostCPU)%, RAM: $($initialMetrics.HostMemoryPercent)%" -ForegroundColor Gray

# Reset de datos si no se especifica lo contrario
if (-not $SkipPrep) {
    Reset-TestData
}

# ========== TESTS DE BENCHMARK ==========

$tests = @()

if ($TestType -eq "all" -or $TestType -eq "gradual") {
    $tests += @{
        Name = "Carga Gradual"
        File = "load-test-gradual.yml"
        Description = "Encuentra límites incrementando carga gradualmente"
    }
}

if ($TestType -eq "all" -or $TestType -eq "stress") {
    $tests += @{
        Name = "Estrés - Día de Apertura"
        File = "stress-test-opening.yml"
        Description = "Simula picos masivos del día de apertura de cupos"
    }
}

if ($TestType -eq "all" -or $TestType -eq "sustained") {
    $tests += @{
        Name = "Carga Sostenida"
        File = "sustained-load-test.yml"
        Description = "Prueba capacidad durante operación normal prolongada"
    }
}

foreach ($test in $tests) {
    Write-Section "TEST: $($test.Name.ToUpper())"
    Write-Host $test.Description -ForegroundColor Gray
    Write-Host ""
    
    $outputFile = "$RESULTS_DIR\$($test.Name -replace ' ', '-')-$TIMESTAMP.txt"
    Invoke-ArtilleryTest $test.File $outputFile
    
    # Pausa entre tests para estabilizar el sistema
    if ($test -ne $tests[-1]) {
        Write-Host "⏸️  Pausa de estabilización (30s)..." -ForegroundColor Yellow
        Start-Sleep 30
        Reset-TestData
    }
}

# ========== RESUMEN FINAL ==========

Write-Section "RESUMEN DEL BENCHMARK"

$finalMetrics = Get-SystemMetrics
Write-Host "📊 Métricas Finales:" -ForegroundColor Cyan
Write-Host "   CPU Host: $($finalMetrics.HostCPU)%" -ForegroundColor Gray
Write-Host "   RAM Host: $($finalMetrics.HostMemoryPercent)% ($($finalMetrics.HostMemoryUsed)MB/$($finalMetrics.HostMemoryTotal)MB)" -ForegroundColor Gray

foreach ($container in $finalMetrics.DockerContainers) {
    Write-Host "   Docker $($container.Name): CPU $($container.CPU)%, RAM $($container.MemoryUsed)" -ForegroundColor Gray
}

Write-Host "`n📁 Resultados guardados en: $RESULTS_DIR" -ForegroundColor Green
Write-Host "🎯 Timestamp: $TIMESTAMP" -ForegroundColor Green

Write-Host "`n✅ BENCHMARK COMPLETADO" -ForegroundColor Green
Write-Host "📋 Archivos generados:" -ForegroundColor Yellow
Get-ChildItem $RESULTS_DIR | Where-Object { $_.Name -match $TIMESTAMP } | ForEach-Object {
    Write-Host "   - $($_.Name)" -ForegroundColor Gray
}

Write-Host "`n🚀 Listo para comparar con el piloto C#!" -ForegroundColor Cyan