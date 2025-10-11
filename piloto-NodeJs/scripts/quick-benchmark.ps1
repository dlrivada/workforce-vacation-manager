# scripts/quick-benchmark.ps1
# Benchmark rápido para obtener métricas básicas

$ErrorActionPreference = "Stop"

Write-Host "⚡ BENCHMARK RÁPIDO - PILOTO NODE.JS" -ForegroundColor Cyan
Write-Host "=====================================" -ForegroundColor Cyan

# Verificar Artillery
try {
    npm list artillery -g 2>$null | Out-Null
    if ($LASTEXITCODE -ne 0) {
        Write-Host "📦 Instalando Artillery..." -ForegroundColor Yellow
        npm install -g artillery
    }
} catch {
    Write-Host "📦 Instalando Artillery..." -ForegroundColor Yellow
    npm install -g artillery
}

# Reset de datos
Write-Host "🔄 Preparando datos..." -ForegroundColor Yellow
& pwsh .\scripts\reset-test-data.ps1

# Crear test rápido
$quickTest = @"
config:
  target: "http://localhost:3000"
  phases:
    - duration: 30
      arrivalRate: 10
      name: "Warmup"
    - duration: 60
      arrivalRate: 50
      name: "Load Test"
    - duration: 30
      arrivalRate: 100
      name: "Stress Test"
  processor: "./functions.js"

scenarios:
  - weight: 70
    name: "Day requests"
    flow:
      - function: "generateRandomDay"
      - post:
          url: "/requests/day"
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

# Guardar test temporal
$testFile = "tests/artillery/quick-test-temp.yml"
$quickTest | Out-File -FilePath $testFile

# Métricas pre-test
Write-Host "📊 Métricas iniciales:" -ForegroundColor Green
try {
    $preCpu = (Get-CimInstance -ClassName Win32_Processor | Measure-Object -Property LoadPercentage -Average).Average
    $memInfo = Get-CimInstance -ClassName Win32_OperatingSystem
    $memTotal = [math]::Round($memInfo.TotalVisibleMemorySize / 1KB, 0)
    $memFree = [math]::Round($memInfo.FreePhysicalMemory / 1KB, 0)
    $preMemUsed = $memTotal - $memFree
    $preMemPercent = [math]::Round(($preMemUsed / $memTotal * 100), 1)

    Write-Host "  CPU: $([math]::Round($preCpu, 1))%" -ForegroundColor Gray
    Write-Host "  RAM: $preMemPercent% ($preMemUsed MB)" -ForegroundColor Gray
} catch {
    Write-Host "  Métricas del sistema no disponibles" -ForegroundColor Gray
    $preCpu = 0; $preMemUsed = 0; $preMemPercent = 0
}

# Ejecutar test
Write-Host "`n🚀 Ejecutando benchmark..." -ForegroundColor Yellow
$startTime = Get-Date

Push-Location "tests/artillery"
$result = artillery run "quick-test-temp.yml" 2>&1
Pop-Location

$endTime = Get-Date
$duration = ($endTime - $startTime).TotalSeconds

# Métricas post-test
try {
    $postCpu = (Get-CimInstance -ClassName Win32_Processor | Measure-Object -Property LoadPercentage -Average).Average
    $memInfo = Get-CimInstance -ClassName Win32_OperatingSystem
    $memFree = [math]::Round($memInfo.FreePhysicalMemory / 1KB, 0)
    $postMemUsed = $memTotal - $memFree
} catch {
    $postCpu = 0; $postMemUsed = 0
}

# Parsear resultados de Artillery
$summary = $result | Where-Object { $_ -match "(scenarios|requests|responses)" }
$rps = $result | Where-Object { $_ -match "RPS" } | Select-Object -Last 1
$latency = $result | Where-Object { $_ -match "response time" }

Write-Host "`n📈 RESULTADOS" -ForegroundColor Green
Write-Host "=============" -ForegroundColor Green
Write-Host "Duración: $([math]::Round($duration, 1)) segundos" -ForegroundColor Yellow

# Mostrar resumen de Artillery
foreach ($line in $summary) {
    Write-Host $line -ForegroundColor Gray
}

if ($rps) {
    Write-Host $rps -ForegroundColor Cyan
}

foreach ($line in $latency) {
    Write-Host $line -ForegroundColor Gray
}

Write-Host "`n💻 RECURSOS DEL SISTEMA" -ForegroundColor Green
Write-Host "=======================" -ForegroundColor Green
Write-Host "CPU - Inicial: $([math]::Round($preCpu, 1))%, Final: $([math]::Round($postCpu, 1))%" -ForegroundColor Yellow
Write-Host "RAM - Inicial: $([math]::Round($preMemUsed, 0))MB, Final: $([math]::Round($postMemUsed, 0))MB" -ForegroundColor Yellow

# Estado de la base de datos
try {
    $dbStats = docker exec vacations-pilot-mysql-1 mysql -u root -proot vacations -e "
        SELECT 
            COUNT(*) as total_slots,
            SUM(CASE WHEN status='ALLOCATED' THEN 1 ELSE 0 END) as allocated_slots,
            SUM(CASE WHEN status='AVAILABLE' THEN 1 ELSE 0 END) as available_slots
        FROM day_slots;" 2>$null
    
    Write-Host "`n🗄️  BASE DE DATOS" -ForegroundColor Green
    Write-Host "=================" -ForegroundColor Green
    Write-Host $dbStats -ForegroundColor Gray
} catch {
    Write-Warning "No se pudieron obtener estadísticas de BD"
}

# Limpiar archivo temporal
Remove-Item $testFile -ErrorAction SilentlyContinue

Write-Host "`n✅ Benchmark rápido completado!" -ForegroundColor Green
Write-Host "💡 Para benchmark completo ejecuta: pwsh .\scripts\benchmark-complete.ps1" -ForegroundColor Cyan