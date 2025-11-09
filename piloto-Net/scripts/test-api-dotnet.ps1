# test-api-dotnet.ps1 - Adaptado para API .NET con SQLite

$ErrorActionPreference = "Stop"

# --- Config para .NET API ---
$BASE   = "http://localhost:8080"  # Puerto de la API .NET
$PERIOD = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"
$DEPT   = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb"
$DAY1   = "2025-11-01"   # test básico
$DAY2   = "2025-11-02"   # test idempotencia
$DAY3   = "2025-11-10"   # test overbooking
$WEEK   = @("2025-11-03", "2025-11-04", "2025-11-05", "2025-11-06", "2025-11-07")  # semana completa

# --- helpers ---
$script:RESULTS = @()
function Add-Result($name, $ok, $detail="") {
  $script:RESULTS += [PSCustomObject]@{ Test=$name; OK=[bool]$ok; Detail=$detail }
  if ($ok) { Write-Host "[PASS] $name" -ForegroundColor Green } else { Write-Host "[FAIL] $name" -ForegroundColor Red }
  if ($detail) { Write-Host "      $detail" -ForegroundColor DarkGray }
}

function Invoke-Post($url, $bodyObj, $headers=@{}) {
  try {
    $json = ($bodyObj | ConvertTo-Json -Depth 6 -Compress)
    $resp = Invoke-WebRequest -Uri $url -Method POST -Headers $headers -Body $json -ContentType "application/json" -ErrorAction Stop
    [PSCustomObject]@{ StatusCode=$resp.StatusCode; BodyRaw=$resp.Content; Body=($resp.Content | ConvertFrom-Json) }
  } catch {
    $statusCode = if ($_.Exception.Response) { [int]$_.Exception.Response.StatusCode } else { 0 }
    $body = if ($_.ErrorDetails.Message) { 
      try { 
        $_.ErrorDetails.Message | ConvertFrom-Json
      } catch { $null }
    } else { $null }
    [PSCustomObject]@{ StatusCode=$statusCode; BodyRaw=""; Body=$body }
  }
}

function Check-Health {
  try {
    $resp = Invoke-WebRequest "$BASE/health" -Method GET -ErrorAction Stop
    $body = $resp.Content | ConvertFrom-Json
    return ($resp.StatusCode -eq 200 -and $body.ok -eq $true)
  } catch { return $false }
}

function New-EmployeeHex {
  $guid = [System.Guid]::NewGuid().ToString("N")
  return $guid
}

# --- Iniciar tests ---
Write-Host "🔄 Iniciando tests para API .NET con SQLite..." -ForegroundColor Cyan

# Limpiar datos existentes
try {
  $cleanup = Invoke-WebRequest "$BASE/requests/cleanup" -Method DELETE -ErrorAction SilentlyContinue
  Write-Host "✅ Datos limpiados para testing" -ForegroundColor Green
} catch {
  Write-Host "⚠️ No se pudo limpiar datos automáticamente" -ForegroundColor Yellow
}

Add-Result "health endpoint" (Check-Health)

# --- 1) /requests/day ---
$EMP = New-EmployeeHex
$r1 = Invoke-Post "$BASE/requests/day" @{ periodIdHex=$PERIOD; deptIdHex=$DEPT; employeeIdHex=$EMP; day=$DAY1 }
Add-Result "day request success ($DAY1)" ($r1.StatusCode -eq 200 -and $r1.Body.status -eq "SUCCESS") ("HTTP $($r1.StatusCode), Status: $($r1.Body.status)")

# idempotencia (usando la misma clave de empleado + día)
$EMP2 = New-EmployeeHex
$r2a = Invoke-Post "$BASE/requests/day" @{ periodIdHex=$PERIOD; deptIdHex=$DEPT; employeeIdHex=$EMP2; day=$DAY2 }
$r2b = Invoke-Post "$BASE/requests/day" @{ periodIdHex=$PERIOD; deptIdHex=$DEPT; employeeIdHex=$EMP2; day=$DAY2 }
$idemOK = ($r2a.StatusCode -eq 200 -and $r2b.StatusCode -eq 200 -and $r2a.Body.status -eq $r2b.Body.status)
Add-Result "idempotency same employee+day returns same result" $idemOK ("HTTPs $($r2a.StatusCode)/$($r2b.StatusCode), Status: $($r2a.Body.status)/$($r2b.Body.status)")

# overbooking (más de 3 empleados para mismo día - configurado con MaxEmployees=3)
$EMP3 = New-EmployeeHex; $EMP4 = New-EmployeeHex; $EMP5 = New-EmployeeHex; $EMP6 = New-EmployeeHex
$r3a = Invoke-Post "$BASE/requests/day" @{ periodIdHex=$PERIOD; deptIdHex=$DEPT; employeeIdHex=$EMP3; day=$DAY3 }
$r3b = Invoke-Post "$BASE/requests/day" @{ periodIdHex=$PERIOD; deptIdHex=$DEPT; employeeIdHex=$EMP4; day=$DAY3 }
$r3c = Invoke-Post "$BASE/requests/day" @{ periodIdHex=$PERIOD; deptIdHex=$DEPT; employeeIdHex=$EMP5; day=$DAY3 }
$r3d = Invoke-Post "$BASE/requests/day" @{ periodIdHex=$PERIOD; deptIdHex=$DEPT; employeeIdHex=$EMP6; day=$DAY3 }
$overbookOK = ($r3a.StatusCode -eq 200 -and $r3a.Body.status -eq "SUCCESS" -and 
               $r3b.StatusCode -eq 200 -and $r3b.Body.status -eq "SUCCESS" -and
               $r3c.StatusCode -eq 200 -and $r3c.Body.status -eq "SUCCESS" -and
               $r3d.StatusCode -eq 409 -and $r3d.Body.status -eq "FULL")
Add-Result "overbooking protection (max 3 per day)" $overbookOK ("HTTPs: $($r3a.StatusCode)/$($r3b.StatusCode)/$($r3c.StatusCode)/$($r3d.StatusCode), Status: $($r3a.Body.status)/$($r3b.Body.status)/$($r3c.Body.status)/$($r3d.Body.status)")

# week request - Node.js usa 'startDay' no 'days'
$EMP7 = New-EmployeeHex
$r4 = Invoke-Post "$BASE/requests/week" @{ periodIdHex=$PERIOD; deptIdHex=$DEPT; employeeIdHex=$EMP7; startDay=$WEEK[0] }
Add-Result "week request success" ($r4.StatusCode -eq 200 -and $r4.Body.status -eq "SUCCESS") ("HTTP $($r4.StatusCode), Status: $($r4.Body.status)")

# Validaciones (fechas inválidas)
$EMP8 = New-EmployeeHex
$r5a = Invoke-Post "$BASE/requests/day" @{ periodIdHex=$PERIOD; deptIdHex=$DEPT; employeeIdHex=$EMP8; day="1900-01-01" }
$r5b = Invoke-Post "$BASE/requests/day" @{ periodIdHex=$PERIOD; deptIdHex=$DEPT; employeeIdHex=$EMP8; day="01-10-2025" }
Add-Result "input validation (invalid dates)" (($r5a.StatusCode -eq 400) -and ($r5b.StatusCode -eq 400)) ("HTTPs $($r5a.StatusCode)/$($r5b.StatusCode)")

# Validación de IDs inválidos
$r6 = Invoke-Post "$BASE/requests/day" @{ periodIdHex="INVALID"; deptIdHex=$DEPT; employeeIdHex=$EMP8; day=$DAY1 }
Add-Result "input validation (invalid IDs)" ($r6.StatusCode -eq 400 -and $r6.Body.status -eq "INVALID_ID") ("HTTP $($r6.StatusCode), Status: $($r6.Body.status)")

# --- Resumen ---
Write-Host ""
Write-Host "============ RESUMEN ============" -ForegroundColor Yellow
$passed = ($script:RESULTS | Where-Object { $_.OK }).Count
$total = $script:RESULTS.Count

foreach ($result in $script:RESULTS) {
    $status = if ($result.OK) { "OK" } else { "FAIL" }
    $color = if ($result.OK) { "Green" } else { "Red" }
    Write-Host ("{0,-50} {1}" -f $result.Test, $status) -ForegroundColor $color
    if ($result.Detail) {
        Write-Host (" " * 50 + $result.Detail) -ForegroundColor DarkGray
    }
}

Write-Host "----------------------------------" -ForegroundColor Yellow
Write-Host "Passed $passed/$total" -ForegroundColor $(if ($passed -eq $total) { "Green" } else { "Red" })

if ($passed -ne $total) {
    Write-Host "❌ Hay fallos. Revisa los detalles arriba." -ForegroundColor Red
    exit 1
} else {
    Write-Host "✅ Todos los tests pasaron!" -ForegroundColor Green
    exit 0
}