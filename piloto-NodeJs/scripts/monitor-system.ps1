# scripts/monitor-system.ps1
# Monitoreo en tiempo real durante los benchmarks

param(
    [int]$Duration = 300,  # Duración en segundos
    [int]$Interval = 5     # Intervalo entre muestras
)

$ErrorActionPreference = "Stop"

Write-Host "📊 MONITOR DE SISTEMA EN TIEMPO REAL" -ForegroundColor Cyan
Write-Host "====================================" -ForegroundColor Cyan
Write-Host "Duración: $Duration segundos, Intervalo: $Interval segundos" -ForegroundColor Yellow

$startTime = Get-Date
$samples = @()

try {
    while ((Get-Date) -lt $startTime.AddSeconds($Duration)) {
        $timestamp = Get-Date
        
        # CPU del sistema
        $cpuCounter = Get-Counter "\Processor(_Total)\% Processor Time" -SampleInterval 1 -MaxSamples 1
        $cpu = [math]::Round($cpuCounter.CounterSamples[0].CookedValue, 2)
        
        # Memoria del sistema
        $memAvailable = (Get-Counter "\Memory\Available MBytes").CounterSamples[0].CookedValue
        $memTotal = (Get-CimInstance Win32_ComputerSystem).TotalPhysicalMemory / 1MB
        $memUsed = $memTotal - $memAvailable
        $memPercent = [math]::Round($memUsed / $memTotal * 100, 2)
        
        # Métricas de Docker (API container)
        $dockerStats = ""
        $apiCpu = "N/A"
        $apiMem = "N/A"
        
        try {
            $dockerLine = docker stats vacations-pilot-api-1 --no-stream --format "{{.CPUPerc}} {{.MemUsage}}" 2>$null
            if ($dockerLine -match "([\d.]+)% ([\d.]+\w+) / ([\d.]+\w+)") {
                $apiCpu = $matches[1] + "%"
                $apiMem = $matches[2]
            }
        } catch {
            # Ignorar errores de Docker stats
            Write-Debug "Docker stats error: $_"
        }
        
        # Base de datos - conexiones activas
        $dbConnections = "N/A"
        try {
            $dbResult = docker exec vacations-pilot-mysql-1 mysql -u root -proot -e "SHOW STATUS LIKE 'Threads_connected';" 2>$null
            if ($dbResult -match "Threads_connected\s+(\d+)") {
                $dbConnections = $matches[1]
            }
        } catch {
            # Ignorar errores de DB
            Write-Debug "Database query error: $_"
        }
        
        # Crear sample
        $sample = [PSCustomObject]@{
            Timestamp = $timestamp
            HostCPU = $cpu
            HostMemoryPercent = $memPercent
            HostMemoryUsedMB = [math]::Round($memUsed, 0)
            ApiCPU = $apiCpu
            ApiMemory = $apiMem
            DbConnections = $dbConnections
        }
        
        $samples += $sample
        
        # Mostrar en tiempo real
        $elapsed = [math]::Round(($timestamp - $startTime).TotalSeconds, 0)
        Write-Host ("⏱️  {0:00}:{1:00} | CPU: {2:00.0}% | RAM: {3:00.0}% ({4}MB) | API: {5} CPU, {6} RAM | DB: {7} conn" -f 
            [math]::Floor($elapsed / 60), ($elapsed % 60), $cpu, $memPercent, [math]::Round($memUsed,0), $apiCpu, $apiMem, $dbConnections) -ForegroundColor Gray
        
        Start-Sleep $Interval
    }
} catch {
    Write-Warning "Error en monitoreo: $_"
}

# Generar resumen
Write-Host "`n📈 RESUMEN DE MONITOREO" -ForegroundColor Green
Write-Host "========================" -ForegroundColor Green

$avgCpu = ($samples | Measure-Object -Property HostCPU -Average).Average
$maxCpu = ($samples | Measure-Object -Property HostCPU -Maximum).Maximum
$avgMem = ($samples | Measure-Object -Property HostMemoryPercent -Average).Average
$maxMem = ($samples | Measure-Object -Property HostMemoryPercent -Maximum).Maximum

Write-Host "CPU Promedio: $([math]::Round($avgCpu, 1))%" -ForegroundColor Yellow
Write-Host "CPU Máximo: $([math]::Round($maxCpu, 1))%" -ForegroundColor Yellow
Write-Host "RAM Promedio: $([math]::Round($avgMem, 1))%" -ForegroundColor Yellow
Write-Host "RAM Máximo: $([math]::Round($maxMem, 1))%" -ForegroundColor Yellow
Write-Host "Muestras tomadas: $($samples.Count)" -ForegroundColor Yellow

# Guardar datos CSV para análisis
$csvFile = "benchmark-results\system-monitor-$(Get-Date -Format 'yyyy-MM-dd_HH-mm-ss').csv"
$samples | Export-Csv -Path $csvFile -NoTypeInformation
Write-Host "`n💾 Datos guardados en: $csvFile" -ForegroundColor Green