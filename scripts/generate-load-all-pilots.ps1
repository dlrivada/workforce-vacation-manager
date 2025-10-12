# Script para generar carga en los 3 pilotos y poblar métricas en Grafana
# Ejecuta peticiones simultáneas a los 3 pilotos para generar datos de observabilidad

$ErrorActionPreference = "Stop"

Write-Host "🚀 Generando carga en los 3 pilotos..." -ForegroundColor Cyan
Write-Host ""

# Configuración de endpoints
$PILOT0_BASE = "http://localhost:3001"  # legacy-api
$NODEJS_BASE = "http://localhost:3000"  # nodejs-api
$DOTNET_BASE = "https://localhost:5000" # dotnet-api

# IDs hexadecimales para Node.js y .NET
$PERIOD = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"
$DEPT = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb"

# Fechas para pruebas
$DAY1 = "2025-11-01"
$DAY2 = "2025-11-02"
$DAY3 = "2025-11-03"
$DAY4 = "2025-11-04"
$DAY5 = "2025-11-05"
$WEEK_START = "2025-11-04"

# Skip SSL certificate validation for .NET (PowerShell 6+)
if ($PSVersionTable.PSVersion.Major -ge 6) {
    $PSDefaultParameterValues = @{
        "Invoke-WebRequest:SkipCertificateCheck" = $true
        "Invoke-RestMethod:SkipCertificateCheck" = $true
    }
}

# Función para generar ID de empleado (Pilot-0)
function New-EmployeeId {
    $timestamp = [DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds()
    $random = Get-Random -Min 1000 -Max 9999
    "emp-${timestamp}-${random}"
}

# Función para generar ID hexadecimal de empleado (Node.js y .NET)
function New-EmployeeHex {
    [Guid]::NewGuid().ToString("N")
}

# Función para realizar POST request
function Invoke-SafePost($url, $bodyObj, $skipCertCheck = $false) {
    try {
        $json = ($bodyObj | ConvertTo-Json -Depth 6 -Compress)
        $params = @{
            Uri = $url
            Method = "POST"
            Body = $json
            ContentType = "application/json"
            ErrorAction = "SilentlyContinue"
        }
        if ($skipCertCheck) {
            $params.SkipCertificateCheck = $true
        }
        $resp = Invoke-WebRequest @params
        return $resp.StatusCode
    } catch {
        if ($_.Exception.Response) {
            return [int]$_.Exception.Response.StatusCode
        }
        return 0
    }
}

# Verificar que las APIs estén disponibles
Write-Host "🔍 Verificando disponibilidad de APIs..." -ForegroundColor Yellow
$checks = @()

try {
    $r = Invoke-WebRequest -Uri "$PILOT0_BASE/health" -Method GET -ErrorAction Stop
    $checks += "✅ Pilot-0 (Baseline) - OK"
} catch {
    $checks += "❌ Pilot-0 (Baseline) - NO DISPONIBLE"
}

try {
    $r = Invoke-WebRequest -Uri "$NODEJS_BASE/health" -Method GET -ErrorAction Stop
    $checks += "✅ Node.js - OK"
} catch {
    $checks += "❌ Node.js - NO DISPONIBLE"
}

try {
    $r = Invoke-WebRequest -Uri "$DOTNET_BASE/health" -Method GET -SkipCertificateCheck -ErrorAction Stop
    $checks += "✅ .NET - OK"
} catch {
    $checks += "❌ .NET - NO DISPONIBLE"
}

$checks | ForEach-Object { Write-Host $_ }
Write-Host ""

# Resetear datos en los 3 pilotos
Write-Host "🔄 Reseteando datos en los 3 pilotos..." -ForegroundColor Cyan
Invoke-SafePost "$PILOT0_BASE/admin/bootstrap" @{} | Out-Null
Invoke-SafePost "$NODEJS_BASE/admin/bootstrap" @{} | Out-Null
Invoke-SafePost "$DOTNET_BASE/admin/bootstrap" @{} $true | Out-Null
Write-Host "✅ Datos reseteados" -ForegroundColor Green
Write-Host ""

# Generar carga - Mix de peticiones exitosas, errores, etc.
Write-Host "📊 Generando carga de prueba (50 peticiones por piloto)..." -ForegroundColor Cyan
$totalRequests = 50
$results = @{
    "Pilot0" = @{ Success = 0; Conflict = 0; Error = 0 }
    "NodeJS" = @{ Success = 0; Conflict = 0; Error = 0 }
    "DotNet" = @{ Success = 0; Conflict = 0; Error = 0 }
}

for ($i = 1; $i -le $totalRequests; $i++) {
    # Variar el tipo de petición y día
    $requestType = Get-Random -Minimum 1 -Maximum 10
    $days = @($DAY1, $DAY2, $DAY3, $DAY4, $DAY5)
    $day = $days[(Get-Random -Minimum 0 -Maximum $days.Count)]

    # Pilot-0 - API diferente
    $empId0 = New-EmployeeId
    if ($requestType -le 7) {
        $body0 = @{ type = "day"; employeeId = $empId0; day = $day }
        $status = Invoke-SafePost "$PILOT0_BASE/request" $body0
    } elseif ($requestType -le 9) {
        $body0 = @{ type = "week"; employeeId = $empId0; startDay = $WEEK_START }
        $status = Invoke-SafePost "$PILOT0_BASE/request" $body0
    } else {
        $body0 = @{ type = "day"; employeeId = $empId0; day = "invalid-date" }
        $status = Invoke-SafePost "$PILOT0_BASE/request" $body0
    }
    if ($status -eq 200) { $results.Pilot0.Success++ }
    elseif ($status -eq 409) { $results.Pilot0.Conflict++ }
    else { $results.Pilot0.Error++ }

    # Node.js - Usa formato hexadecimal
    $empIdHex = New-EmployeeHex
    if ($requestType -le 7) {
        $bodyNode = @{ periodIdHex = $PERIOD; deptIdHex = $DEPT; employeeIdHex = $empIdHex; day = $day }
        $status = Invoke-SafePost "$NODEJS_BASE/requests/day" $bodyNode
    } elseif ($requestType -le 9) {
        $bodyNode = @{ periodIdHex = $PERIOD; deptIdHex = $DEPT; employeeIdHex = $empIdHex; startDay = $WEEK_START }
        $status = Invoke-SafePost "$NODEJS_BASE/requests/week" $bodyNode
    } else {
        $bodyNode = @{ periodIdHex = $PERIOD; deptIdHex = $DEPT; employeeIdHex = $empIdHex; day = "invalid-date" }
        $status = Invoke-SafePost "$NODEJS_BASE/requests/day" $bodyNode
    }
    if ($status -eq 200) { $results.NodeJS.Success++ }
    elseif ($status -eq 409) { $results.NodeJS.Conflict++ }
    else { $results.NodeJS.Error++ }

    # .NET - Usa formato hexadecimal
    $empIdHex = New-EmployeeHex
    if ($requestType -le 7) {
        $bodyNet = @{ periodIdHex = $PERIOD; deptIdHex = $DEPT; employeeIdHex = $empIdHex; day = $day }
        $status = Invoke-SafePost "$DOTNET_BASE/requests/day" $bodyNet $true
    } elseif ($requestType -le 9) {
        $bodyNet = @{ periodIdHex = $PERIOD; deptIdHex = $DEPT; employeeIdHex = $empIdHex; startDay = $WEEK_START }
        $status = Invoke-SafePost "$DOTNET_BASE/requests/week" $bodyNet $true
    } else {
        $bodyNet = @{ periodIdHex = $PERIOD; deptIdHex = $DEPT; employeeIdHex = $empIdHex; day = "invalid-date" }
        $status = Invoke-SafePost "$DOTNET_BASE/requests/day" $bodyNet $true
    }
    if ($status -eq 200) { $results.DotNet.Success++ }
    elseif ($status -eq 409) { $results.DotNet.Conflict++ }
    else { $results.DotNet.Error++ }

    # Progress bar
    if ($i % 10 -eq 0) {
        Write-Host "." -NoNewline -ForegroundColor Gray
    }
}

Write-Host ""
Write-Host ""
Write-Host "✅ Carga generada completamente" -ForegroundColor Green
Write-Host ""

# Mostrar resultados
Write-Host "============ RESULTADOS ============" -ForegroundColor Yellow
Write-Host ""

Write-Host "Pilot-0 (Baseline):" -ForegroundColor Red
Write-Host "  ✅ Exitosas:  $($results.Pilot0.Success)" -ForegroundColor Green
Write-Host "  ⚠️  Conflictos: $($results.Pilot0.Conflict)" -ForegroundColor Yellow
Write-Host "  ❌ Errores:    $($results.Pilot0.Error)" -ForegroundColor Red
Write-Host ""

Write-Host "Node.js:" -ForegroundColor Green
Write-Host "  ✅ Exitosas:  $($results.NodeJS.Success)" -ForegroundColor Green
Write-Host "  ⚠️  Conflictos: $($results.NodeJS.Conflict)" -ForegroundColor Yellow
Write-Host "  ❌ Errores:    $($results.NodeJS.Error)" -ForegroundColor Red
Write-Host ""

Write-Host ".NET:" -ForegroundColor Blue
Write-Host "  ✅ Exitosas:  $($results.DotNet.Success)" -ForegroundColor Green
Write-Host "  ⚠️  Conflictos: $($results.DotNet.Conflict)" -ForegroundColor Yellow
Write-Host "  ❌ Errores:    $($results.DotNet.Error)" -ForegroundColor Red
Write-Host ""

Write-Host "=====================================" -ForegroundColor Yellow
Write-Host ""
Write-Host "📊 Ahora puedes revisar los dashboards en Grafana:" -ForegroundColor Cyan
Write-Host "   http://localhost:3002" -ForegroundColor White
Write-Host ""
Write-Host "Dashboards disponibles:" -ForegroundColor Cyan
Write-Host "  • Vacation System - Viability Assessment" -ForegroundColor White
Write-Host "  • Vacation System - Operational Health" -ForegroundColor White
Write-Host "  • Vacation System - Limits & Scalability" -ForegroundColor White
Write-Host ""
