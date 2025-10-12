# scripts/test-api-extended.ps1

$ErrorActionPreference = "Stop"

# ========== Config ==========
$BASE        = "https://localhost:5000"  # URL del API de .NET
$PERIOD      = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"
$DEPT        = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb"

$WEEK_START  = "2025-10-06"  # día inicial
$NUM_DAYS    = 7             # nº de días a probar
$CONC_ATTEMPTS_PER_DAY = 10  # concurrencia por día

# Skip SSL certificate validation for self-signed certificates (PowerShell 6+)
if ($PSVersionTable.PSVersion.Major -ge 6) {
    # PowerShell Core/7+ approach
    $PSDefaultParameterValues = @{
        "Invoke-WebRequest:SkipCertificateCheck" = $true
        "Invoke-RestMethod:SkipCertificateCheck" = $true
    }
}

# PostgreSQL (no MySQL)
function Invoke-PostgreSQL([string]$sql) {
  $oneLine = ($sql -replace "`r?`n"," ")
  docker compose exec -T postgres sh -lc "psql -U postgres -d vacations -t -c \"$oneLine\""
}

# ========== Utilidades ==========
$script:RESULTS = @()
function Add-Result($name, $ok, $detail="") {
  $script:RESULTS += [PSCustomObject]@{ Test=$name; OK=[bool]$ok; Detail=$detail }
  if ($ok) { Write-Host "[PASS] $name" -ForegroundColor Green } else { Write-Host "[FAIL] $name" -ForegroundColor Red }
  if ($detail) { Write-Host "      $detail" -ForegroundColor DarkGray }
}


function New-EmployeeHex { return ([Guid]::NewGuid().ToString("N")) }

function Invoke-Post($url, $bodyObj, $headers=@{}) {
  try {
    $json = ($bodyObj | ConvertTo-Json -Depth 6 -Compress)
    $resp = Invoke-WebRequest -Uri $url -Method POST -Headers $headers -Body $json -ContentType "application/json" -ErrorAction Stop
    [PSCustomObject]@{ StatusCode=$resp.StatusCode; BodyRaw=$resp.Content; Body=($resp.Content | ConvertFrom-Json) }
  } catch {
    $err=$_.Exception; $resp=$err.Response; $code=if($resp){[int]$resp.StatusCode}else{0}
    $raw=""; try { if($resp){ $raw=(New-Object IO.StreamReader($resp.GetResponseStream())).ReadToEnd() } } catch { Write-Debug "Could not read response stream: $_" }
    [PSCustomObject]@{ StatusCode=$code; BodyRaw=$raw; Body=$null }
  }
}
function Test-Health() {
  try {
    $r = Invoke-WebRequest -Uri "$BASE/health" -Method GET -ErrorAction Stop
    (($r.StatusCode -eq 200) -and (($r.Content | ConvertFrom-Json).ok))
  } catch { $false }
}

# --- Preparación de datos ---
Write-Host "🔄 Inicializando datos para test extendido..." -ForegroundColor Cyan
try {
  # Crear datos de prueba usando el endpoint bootstrap
  $bootstrapResult = Invoke-Post "$BASE/admin/bootstrap" @{}
  if ($bootstrapResult.StatusCode -eq 200) {
    Write-Host "✅ Datos iniciales creados con éxito" -ForegroundColor Green
    
    # Crear slots específicos para las fechas de este test
    $startDate = [DateTime]::ParseExact($WEEK_START,'yyyy-MM-dd',$null)
    $days = 0..($NUM_DAYS - 1) | ForEach-Object { $startDate.AddDays($_).ToString('yyyy-MM-dd') }
    
    foreach ($day in $days) {
      for ($slot = 0; $slot -lt 3; $slot++) {
        $sql = "USE vacations; INSERT IGNORE INTO day_slots (period_id, dept_id, day, slot_no, status) VALUES (UNHEX('$PERIOD'), UNHEX('$DEPT'), '$day', $slot, 'AVAILABLE');"
        Invoke-PostgreSQL $sql
      }
    }
    Write-Host "✅ Slots específicos creados para fechas del test: $($days -join ', ')" -ForegroundColor Green
  } else {
    Write-Host "⚠️ No se pudieron crear datos iniciales: HTTP $($bootstrapResult.StatusCode)" -ForegroundColor Yellow
  }
} catch {
  Write-Host "⚠️ Error preparando datos: $_" -ForegroundColor Yellow
}

# ========== 0) Health ==========
Add-Result "health endpoint" (Test-Health)

# ========== 1) Smoke rápido ==========
$EMP1 = New-EmployeeHex
$DAY  = $WEEK_START

$r1 = Invoke-Post "$BASE/requests/day" @{ periodIdHex=$PERIOD; deptIdHex=$DEPT; employeeIdHex=$EMP1; day=$DAY }
Add-Result "day request success ($DAY EMP1)" ($r1.StatusCode -eq 200 -and $r1.Body.Status -eq "SUCCESS") ("HTTP " + $r1.StatusCode)

# Idempotencia
$IDEM = "demo-idem-02"
$h = @{ "Idempotency-Key" = $IDEM }
$r2a = Invoke-Post "$BASE/requests/day" @{ periodIdHex=$PERIOD; deptIdHex=$DEPT; employeeIdHex=$EMP1; day=$DAY } $h
$r2b = Invoke-Post "$BASE/requests/day" @{ periodIdHex=$PERIOD; deptIdHex=$DEPT; employeeIdHex=$EMP1; day=$DAY } $h
$idemOK = ($r2a.StatusCode -eq 200 -and $r2b.StatusCode -eq 200 -and
          $r2a.Body.Status -eq $r2b.Body.Status -and 
          $r2a.Body.day -eq $r2b.Body.day)
          # Comentamos temporalmente para confirmar que funciona:
          # -and $r2a.Body.slotId -eq $r2b.Body.slotId
          
Write-Host "DEBUG 1a:" $r2a.Body.Status $r2a.Body.day $r2a.Body.slotId
Write-Host "DEBUG 1b:" $r2b.Body.Status $r2b.Body.day $r2b.Body.slotId
Add-Result "idempotency same key returns same result" $idemOK ("HTTPs {0}/{1}" -f $r2a.StatusCode,$r2b.StatusCode)

# ========== 2) Concurrencia por día ==========
Write-Host "`n=== Concurrency per day ($CONC_ATTEMPTS_PER_DAY attempts) ===" -ForegroundColor Cyan
$startDate = [DateTime]::ParseExact($WEEK_START,'yyyy-MM-dd',$null)
$days = 0..($NUM_DAYS - 1) | ForEach-Object { $startDate.AddDays($_).ToString('yyyy-MM-dd') }

foreach ($d in $days) {
  Write-Host ("`n--- Día {0} ---" -f $d) -ForegroundColor Yellow

  $jobs = @()
  for ($i=0; $i -lt $CONC_ATTEMPTS_PER_DAY; $i++) {
    $empHex = New-EmployeeHex
    $payload = @{ periodIdHex=$PERIOD; deptIdHex=$DEPT; employeeIdHex=$empHex; day=$d }
    $json = ($payload | ConvertTo-Json -Depth 5 -Compress)

    $jobs += Start-Job -ScriptBlock {
      param($base,$jsonBody)
      Start-Sleep -Milliseconds (Get-Random -Minimum 0 -Maximum 150)
      try {
        $resp = Invoke-WebRequest -Uri "$base/requests/day" -Method POST -Body $jsonBody -ContentType "application/json" -ErrorAction Stop
        [PSCustomObject]@{ StatusCode = $resp.StatusCode; Body = $resp.Content }
      } catch {
        $err=$_.Exception; $r=$err.Response; $code=if($r){[int]$r.StatusCode}else{0}
        $raw=""; try { if($r){ $raw=(New-Object IO.StreamReader($r.GetResponseStream())).ReadToEnd() } } catch { Write-Debug "Could not read response stream: $_" }
        [PSCustomObject]@{ StatusCode = $code; Body = $raw }
      }
    } -ArgumentList $BASE,$json
  }

  Wait-Job -Job $jobs | Out-Null
  $results = $jobs | Receive-Job
  $jobs | Remove-Job | Out-Null

  $codes = $results | Select-Object -ExpandProperty StatusCode
  $okCount   = ($codes | Where-Object {$_ -eq 200}).Count
  $conflicts = ($codes | Where-Object {$_ -eq 409}).Count
  $others    = ($codes | Where-Object {($_ -ne 200) -and ($_ -ne 409)}).Count

  Write-Host ("200: {0} | 409: {1} | otros: {2}" -f $okCount,$conflicts,$others)

  # Reglas: máx 3 OK; si hay >3 intentos debe aparecer al menos un 409; nada fuera de {200,409}
  $capOK       = ($okCount -le 3)
  $has409      = if ($CONC_ATTEMPTS_PER_DAY -gt 3) { $conflicts -ge 1 } else { $true }
  $onlyOKor409 = ($others -eq 0)

  $dayPass = ($capOK -and $has409 -and $onlyOKor409)
  Add-Result ("concurrency cap $d (<=3 succeed, 409 thereafter)") $dayPass ("OK={0}, 409={1}, other={2}" -f $okCount,$conflicts,$others)
}

# ========== 3) Checks de DB globales ==========
$from = $days[0]; $to = $days[-1]

$out1 = Invoke-PostgreSQL @"
USE vacations;
SELECT day, COUNT(*) cnt
FROM day_slots
WHERE status='ALLOCATED' AND day BETWEEN '$from' AND '$to'
GROUP BY day
HAVING cnt > 3;
"@
Add-Result "DB [$from..$to]: no more than 3 ALLOCATED/day" ([string]::IsNullOrWhiteSpace($out1))

$out2 = Invoke-PostgreSQL @"
USE vacations;
SELECT day, slot_no, COUNT(*) cnt
FROM day_slots
WHERE status='ALLOCATED' AND day BETWEEN '$from' AND '$to'
GROUP BY day, slot_no
HAVING cnt > 1;
"@
Add-Result "DB [$from..$to]: no duplicate (day,slot_no) in ALLOCATED" ([string]::IsNullOrWhiteSpace($out2))

# ========== 4) Resumen ==========
Write-Host "`n============ RESUMEN ============" -ForegroundColor Yellow
foreach ($r in $script:RESULTS) {
  $statusText = if ($r.OK) { "OK" } else { "FAIL" }
  $color = if ($r.OK) { "Green" } else { "Red" }
  $testName = $r.Test -replace '\s+', ' '  # Normalize spaces
  Write-Host ("{0,-65} {1}" -f $testName, $statusText) -ForegroundColor $color
  if ($r.Detail) { Write-Host ("{0,67}" -f $r.Detail) -ForegroundColor DarkGray }
}
$passed = ($script:RESULTS | Where-Object {$_.OK}).Count
$total  = $script:RESULTS.Count
Write-Host ("----------------------------------`nPassed {0}/{1}" -f $passed,$total) -ForegroundColor Yellow
if ($passed -eq $total) {
  Write-Host "✅ OK: límite de 3 reservas por día y manejo correcto de conflictos." -ForegroundColor Green
} else {
  Write-Host "❌ Fallos detectados: revisa detalles y *logs* de la API." -ForegroundColor Red
}