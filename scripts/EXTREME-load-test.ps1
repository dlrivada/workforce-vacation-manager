# 🔥 TEST DE CARGA EXTREMA - 100 WORKERS
# Este es el test definitivo para ver .NET brillar

$ErrorActionPreference = "Stop"

Write-Host ""
Write-Host "💥💥💥 CARGA EXTREMA - 100 WORKERS 💥💥💥" -ForegroundColor Red
Write-Host "========================================" -ForegroundColor Red
Write-Host ""
Write-Host "⚠️  ADVERTENCIA: Este test generará ~500-1000 req/s" -ForegroundColor Yellow
Write-Host "   Puede saturar tu CPU y hardware" -ForegroundColor Yellow
Write-Host ""
Write-Host "Configuración:" -ForegroundColor Cyan
Write-Host "  • 50 workers para Node.js" -ForegroundColor White
Write-Host "  • 50 workers para .NET" -ForegroundColor White
Write-Host "  • Reset de cupos cada 20 segundos" -ForegroundColor White
Write-Host "  • Duración: 3 minutos" -ForegroundColor White
Write-Host "  • Objetivo: Saturar Node.js, ver .NET escalar" -ForegroundColor White
Write-Host ""

$NODEJS_BASE = "http://localhost:3000"
$DOTNET_BASE = "https://localhost:5000"
$PERIOD = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"
$DEPT = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb"
$WORKERS_PER_PILOT = 50
$DURATION_MINUTES = 3
$RESET_INTERVAL_SECONDS = 20

if ($PSVersionTable.PSVersion.Major -ge 6) {
    $PSDefaultParameterValues = @{
        "Invoke-WebRequest:SkipCertificateCheck" = $true
    }
}

function New-EmployeeHex {
    [Guid]::NewGuid().ToString("N")
}

function Invoke-Bootstrap {
    try {
        Invoke-WebRequest -Uri "$NODEJS_BASE/admin/bootstrap" -Method POST -Body "{}" -ContentType "application/json" -TimeoutSec 3 -ErrorAction SilentlyContinue | Out-Null
        Invoke-WebRequest -Uri "$DOTNET_BASE/admin/bootstrap" -Method POST -Body "{}" -ContentType "application/json" -TimeoutSec 3 -SkipCertificateCheck -ErrorAction SilentlyContinue | Out-Null
        Write-Host "   ♻️  Cupos renovados" -ForegroundColor Green
    } catch {
        # Silencioso - los errores de bootstrap son normales bajo carga extrema
        Write-Debug "Bootstrap error: $_"
    }
}

Write-Host "📊 IMPORTANTE: Abre Grafana AHORA" -ForegroundColor Red
Write-Host "   http://localhost:3002" -ForegroundColor White
Write-Host "   Dashboard: Node.js vs .NET Comparative Analysis" -ForegroundColor White
Write-Host ""
Write-Host "Observa estos paneles durante el test:" -ForegroundColor Cyan
Write-Host "  1. Eficiencia de CPU Multi-core" -ForegroundColor White
Write-Host "  2. Gestión de Concurrencia - ThreadPool" -ForegroundColor White
Write-Host "  3. Eficiencia: Requests por % CPU" -ForegroundColor White
Write-Host "  4. Escalabilidad - Latencia p95/p99" -ForegroundColor White
Write-Host ""
Write-Host "⏱️  Iniciando en 3 segundos..." -ForegroundColor Yellow
Start-Sleep -Seconds 3

Write-Host ""
Write-Host "🚀 INICIANDO CARGA EXTREMA..." -ForegroundColor Red
Write-Host ""

$startTime = Get-Date
$endTime = $startTime.AddMinutes($DURATION_MINUTES)
$lastReset = $startTime
$resetCount = 0

# Bootstrap inicial
Write-Host "📋 Bootstrap inicial..." -ForegroundColor Cyan
Invoke-Bootstrap
$resetCount++

Write-Host "🔥 Lanzando $WORKERS_PER_PILOT workers para Node.js..." -ForegroundColor Green
$nodeJobs = @()

for ($i = 1; $i -le $WORKERS_PER_PILOT; $i++) {
    $nodeJobs += Start-Job -ScriptBlock {
        param($url, $period, $dept, $endTimeParam)

        function New-EmployeeHex {
            [Guid]::NewGuid().ToString("N")
        }

        $count = 0
        $success = 0
        $days = @("2025-11-01", "2025-11-02", "2025-11-03", "2025-11-04", "2025-11-05")

        while ((Get-Date) -lt $endTimeParam) {
            $day = $days[(Get-Random -Minimum 0 -Maximum $days.Count)]
            $empId = New-EmployeeHex
            $body = @{ periodIdHex = $period; deptIdHex = $dept; employeeIdHex = $empId; day = $day } | ConvertTo-Json -Compress

            try {
                $resp = Invoke-WebRequest -Uri "$url/requests/day" -Method POST -Body $body -ContentType "application/json" -TimeoutSec 1 -ErrorAction Stop
                if ($resp.StatusCode -eq 200) { $success++ }
                $count++
            } catch {
                # Silencioso - los errores de bootstrap son normales bajo carga extrema
                Write-Debug "Request error: $_"
            }

            # Sin delay - máxima velocidad
        }
        return @{ Total = $count; Success = $success }
    } -ArgumentList $NODEJS_BASE, $PERIOD, $DEPT, $endTime
}

Write-Host "🔥 Lanzando $WORKERS_PER_PILOT workers para .NET..." -ForegroundColor Blue
$dotnetJobs = @()

for ($i = 1; $i -le $WORKERS_PER_PILOT; $i++) {
    $dotnetJobs += Start-Job -ScriptBlock {
        param($url, $period, $dept, $endTimeParam)

        $PSDefaultParameterValues = @{ "Invoke-WebRequest:SkipCertificateCheck" = $true }

        function New-EmployeeHex {
            [Guid]::NewGuid().ToString("N")
        }

        $count = 0
        $success = 0
        $days = @("2025-11-01", "2025-11-02", "2025-11-03", "2025-11-04", "2025-11-05")

        while ((Get-Date) -lt $endTimeParam) {
            $day = $days[(Get-Random -Minimum 0 -Maximum $days.Count)]
            $empId = New-EmployeeHex
            $body = @{ periodIdHex = $period; deptIdHex = $dept; employeeIdHex = $empId; day = $day } | ConvertTo-Json -Compress

            try {
                $resp = Invoke-WebRequest -Uri "$url/requests/day" -Method POST -Body $body -ContentType "application/json" -TimeoutSec 1 -SkipCertificateCheck -ErrorAction Stop
                if ($resp.StatusCode -eq 200) { $success++ }
                $count++
            } catch {
                # Silencioso - errores esperados bajo carga extrema
                Write-Debug "Request error: $_"
            }

            # Sin delay - máxima velocidad
        }
        return @{ Total = $count; Success = $success }
    } -ArgumentList $DOTNET_BASE, $PERIOD, $DEPT, $endTime
}

Write-Host ""
Write-Host "⚡ 100 WORKERS EN EJECUCIÓN" -ForegroundColor Red
Write-Host "   Node.js: 50 workers | .NET: 50 workers" -ForegroundColor White
Write-Host ""
Write-Host "📊 MONITOREA GRAFANA AHORA - Verás:" -ForegroundColor Yellow
Write-Host "   • Node.js CPU saturándose (limitado a ~1 core)" -ForegroundColor White
Write-Host "   • .NET CPU escalando (usando múltiples cores)" -ForegroundColor White
Write-Host "   • .NET ThreadPool creciendo a 20-50+ threads" -ForegroundColor White
Write-Host "   • Node.js constante en 1 thread" -ForegroundColor White
Write-Host ""

# Monitorear y resetear periódicamente
while ((Get-Date) -lt $endTime) {
    Start-Sleep -Seconds 5

    $now = Get-Date
    $elapsed = ($now - $startTime).TotalSeconds
    $remaining = ($endTime - $now).TotalSeconds

    # Resetear cupos
    if (($now - $lastReset).TotalSeconds -ge $RESET_INTERVAL_SECONDS) {
        Invoke-Bootstrap
        $resetCount++
        $lastReset = $now
    }

    $progress = [math]::Round(($elapsed / ($DURATION_MINUTES * 60)) * 100)
    Write-Host "   ⏳ Progreso: $progress% | $([math]::Round($elapsed))s / $($DURATION_MINUTES * 60)s | Resets: $resetCount" -ForegroundColor Gray
}

Write-Host ""
Write-Host "⏹️  FINALIZANDO TEST..." -ForegroundColor Yellow
Write-Host "   Esperando a que los workers terminen..." -ForegroundColor Gray

$nodeResults = $nodeJobs | Wait-Job -Timeout 10 | Receive-Job -ErrorAction SilentlyContinue
$dotnetResults = $dotnetJobs | Wait-Job -Timeout 10 | Receive-Job -ErrorAction SilentlyContinue

$nodeJobs | Remove-Job -Force -ErrorAction SilentlyContinue
$dotnetJobs | Remove-Job -Force -ErrorAction SilentlyContinue

$totalTime = ((Get-Date) - $startTime).TotalSeconds

$nodeTotal = ($nodeResults | Measure-Object -Property Total -Sum).Sum
$nodeSuccess = ($nodeResults | Measure-Object -Property Success -Sum).Sum
$dotnetTotal = ($dotnetResults | Measure-Object -Property Total -Sum).Sum
$dotnetSuccess = ($dotnetResults | Measure-Object -Property Success -Sum).Sum

Write-Host ""
Write-Host "========================================" -ForegroundColor Yellow
Write-Host "📊 RESULTADOS FINALES" -ForegroundColor Yellow
Write-Host "========================================" -ForegroundColor Yellow
Write-Host ""
Write-Host "⏱️  Duración: $([math]::Round($totalTime))s" -ForegroundColor Cyan
Write-Host "♻️  Resets de cupos: $resetCount" -ForegroundColor Cyan
Write-Host ""
Write-Host "Node.js:" -ForegroundColor Green
Write-Host "  Total requests:    $nodeTotal" -ForegroundColor White
Write-Host "  Exitosas:          $nodeSuccess ($([math]::Round(($nodeSuccess/$nodeTotal)*100, 1))%)" -ForegroundColor White
Write-Host "  Throughput:        $([math]::Round($nodeTotal / $totalTime, 2)) req/s" -ForegroundColor White
Write-Host "  Exitosas/s:        $([math]::Round($nodeSuccess / $totalTime, 2)) req/s" -ForegroundColor White
Write-Host ""
Write-Host ".NET:" -ForegroundColor Blue
Write-Host "  Total requests:    $dotnetTotal" -ForegroundColor White
Write-Host "  Exitosas:          $dotnetSuccess ($([math]::Round(($dotnetSuccess/$dotnetTotal)*100, 1))%)" -ForegroundColor White
Write-Host "  Throughput:        $([math]::Round($dotnetTotal / $totalTime, 2)) req/s" -ForegroundColor White
Write-Host "  Exitosas/s:        $([math]::Round($dotnetSuccess / $totalTime, 2)) req/s" -ForegroundColor White
Write-Host ""

if ($dotnetTotal -gt $nodeTotal) {
    $diff = [math]::Round((($dotnetTotal - $nodeTotal) / $nodeTotal) * 100, 1)
    Write-Host "🏆 .NET procesó $diff% MÁS requests que Node.js" -ForegroundColor Green
} elseif ($nodeTotal -gt $dotnetTotal) {
    $diff = [math]::Round((($nodeTotal - $dotnetTotal) / $dotnetTotal) * 100, 1)
    Write-Host "🏆 Node.js procesó $diff% MÁS requests que .NET" -ForegroundColor Green
}

Write-Host ""
Write-Host "========================================" -ForegroundColor Yellow
Write-Host ""
Write-Host "💡 REVISA GRAFANA - Últimos 5 minutos:" -ForegroundColor Cyan
Write-Host "   http://localhost:3002" -ForegroundColor White
Write-Host ""
Write-Host "Con esta carga extrema deberías ver:" -ForegroundColor Yellow
Write-Host "  ✅ .NET usando MÁS CPU (puede usar múltiples cores)" -ForegroundColor White
Write-Host "  ✅ .NET ThreadPool con 20-50+ threads activos" -ForegroundColor White
Write-Host "  ✅ Node.js limitado a 1 thread (línea plana)" -ForegroundColor White
Write-Host "  ✅ .NET procesando más req/s por %CPU usado" -ForegroundColor White
Write-Host "  ✅ Latencias: .NET mantiene bajas, Node.js puede degradarse" -ForegroundColor White
Write-Host ""
