# scripts/test-api.ps1
# IMPORTANTE: Piloto-0 tiene problemas conocidos que estos tests DOCUMENTAN (no se espera que pasen todos)
# - Falta de idempotencia: permite duplicados
# - Falta de límites de concurrencia: puede sobreasignar
# - Race conditions en escrituras concurrentes

$ErrorActionPreference = "Stop"

# --- Config ---
$BASE   = "http://localhost:4000"
$DAY1   = "2025-11-01"   # test básico (sábado)
$DAY2   = "2025-11-02"   # test idempotencia (domingo)
$DAY3   = "2025-11-10"   # test overbooking (lunes)
$WEEK   = "2025-11-03"   # lunes para semana completa (2025-11-03 a 2025-11-09)

# Comando MongoDB dentro del contenedor
function Invoke-Mongo([string]$script) {
  $oneLine = ($script -replace "`r?`n"," ")
  docker compose exec -T mongo sh -lc "mongosh vacations --quiet --eval ""$oneLine"""
}

# --- helpers ---
class TestRunner {
  [System.Collections.Generic.List[PSCustomObject]]$Results = @()

  [void] AddResult([string]$name, [bool]$ok, [string]$detail, [bool]$expected) {
    # $expected=false significa que esperamos que falle (problema conocido)
    $actuallyOK = if ($expected) { $ok } else { -not $ok }
    $this.Results.Add([PSCustomObject]@{
      Test=$name
      OK=[bool]$actuallyOK
      Detail=$detail
      Expected=$expected
    })

    $status = if ($actuallyOK) { "PASS" } else { "FAIL" }
    $color = if ($actuallyOK) { "Green" } else { "Red" }
    $suffix = if (-not $expected) { " (problema conocido)" } else { "" }

    Write-Host "[$status] $name$suffix" -ForegroundColor $color
    if ($detail) { Write-Host "      $detail" -ForegroundColor DarkGray }
  }

  [void] PrintSummary() {
    Write-Host "`n============ RESUMEN ============" -ForegroundColor Yellow
    foreach ($r in $this.Results) {
      $statusText = if ($r.OK) { "OK" } else { "FAIL" }
      $color = if ($r.OK) { "Green" } else { "Red" }
      $suffix = if (-not $r.Expected) { " (problema conocido)" } else { ""  }
      Write-Host ("{0,-50} {1}{2}" -f $r.Test, $statusText, $suffix) -ForegroundColor $color
      if ($r.Detail) { Write-Host ("{0,52}" -f $r.Detail) -ForegroundColor DarkGray }
    }
    $passed = ($this.Results | Where-Object {$_.OK}).Count
    $total  = $this.Results.Count
    Write-Host ("----------------------------------`nPassed {0}/{1}" -f $passed,$total) -ForegroundColor Yellow

    $knownIssues = ($this.Results | Where-Object {-not $_.Expected}).Count
    if ($knownIssues -gt 0) {
      Write-Host "ℹ️  $knownIssues tests documentan problemas conocidos de piloto-0" -ForegroundColor Cyan
    }

    if ($passed -eq $total) {
      Write-Host "✅ OK" -ForegroundColor Green
    } else {
      Write-Host "⚠️  Algunos tests fallan (ver problemas conocidos arriba)" -ForegroundColor Yellow
    }
  }
}

$runner = [TestRunner]::new()

function Invoke-Post($url, $bodyObj, $headers=@{}) {
  try {
    $json = ($bodyObj | ConvertTo-Json -Depth 6 -Compress)
    $resp = Invoke-WebRequest -Uri $url -Method POST -Headers $headers -Body $json -ContentType "application/json" -ErrorAction Stop
    [PSCustomObject]@{ StatusCode=$resp.StatusCode; BodyRaw=$resp.Content; Body=($resp.Content | ConvertFrom-Json) }
  } catch {
    $err=$_.Exception; $resp=$err.Response; $code=if($resp){[int]$resp.StatusCode}else{0}
    $raw=""; try { if($resp){ $raw=(New-Object IO.StreamReader($resp.GetResponseStream())).ReadToEnd() } } catch { Write-Verbose "Could not read response stream" }
    $parsed=$null; try { if($raw){ $parsed=$raw | ConvertFrom-Json } } catch { Write-Verbose "Could not parse JSON response" }
    [PSCustomObject]@{ StatusCode=$code; BodyRaw=$raw; Body=$parsed }
  }
}

function New-EmployeeId { "emp" + (Get-Random -Min 1000 -Max 9999) }

function Check-Health() {
  try {
    $r = Invoke-WebRequest -Uri "$BASE/health" -Method GET -ErrorAction Stop
    (($r.StatusCode -eq 200) -and (($r.Content | ConvertFrom-Json).ok))
  } catch { $false }
}

# --- 0) Reset data & health ---
Write-Host "🔄 Preparando datos para tests..." -ForegroundColor Cyan
try {
  $bootstrapResult = Invoke-Post "$BASE/admin/bootstrap" @{}
  if ($bootstrapResult.StatusCode -eq 200) {
    Write-Host "✅ Datos iniciales creados con éxito" -ForegroundColor Green
  } else {
    Write-Host "⚠️ No se pudieron crear datos iniciales: HTTP $($bootstrapResult.StatusCode)" -ForegroundColor Yellow
  }
} catch {
  Write-Host "⚠️ Error preparando datos: $_" -ForegroundColor Yellow
}

$runner.AddResult("health endpoint", (Check-Health), "", $true)

# --- 1) /request (day) ---
$EMP = New-EmployeeId
$r1 = Invoke-Post "$BASE/request" @{ type="day"; employeeId=$EMP; day=$DAY1 }
$runner.AddResult("day request success ($DAY1)", ($r1.StatusCode -eq 200), ("HTTP " + $r1.StatusCode), $true)

# --- 2) Idempotencia (PROBLEMA CONOCIDO: piloto-0 NO tiene idempotencia) ---
$EMP2 = New-EmployeeId
$r2a = Invoke-Post "$BASE/request" @{ type="day"; employeeId=$EMP2; day=$DAY2 }
$r2b = Invoke-Post "$BASE/request" @{ type="day"; employeeId=$EMP2; day=$DAY2 }
$hasIdempotency = ($r2a.StatusCode -eq 200 -and $r2b.StatusCode -eq 200 -and $r2a.Body.ok -and $r2b.Body.ok)
# Esperamos que FALLE (expected=false) porque piloto-0 no tiene idempotencia
$runner.AddResult("idempotency protection", $hasIdempotency, ("HTTPs {0}/{1}" -f $r2a.StatusCode,$r2b.StatusCode), $false)

# --- 3) Overbooking (PROBLEMA CONOCIDO: piloto-0 NO limita capacidad por día) ---
# Intentamos 4 peticiones para el mismo día
$EMP3 = New-EmployeeId; $EMP4 = New-EmployeeId; $EMP5 = New-EmployeeId; $EMP6 = New-EmployeeId
$r3a = Invoke-Post "$BASE/request" @{ type="day"; employeeId=$EMP3; day=$DAY3 }
$r3b = Invoke-Post "$BASE/request" @{ type="day"; employeeId=$EMP4; day=$DAY3 }
$r3c = Invoke-Post "$BASE/request" @{ type="day"; employeeId=$EMP5; day=$DAY3 }
$r3d = Invoke-Post "$BASE/request" @{ type="day"; employeeId=$EMP6; day=$DAY3 }
$hasOverbookProtection = ($r3a.StatusCode -eq 200 -and $r3b.StatusCode -eq 200 -and $r3c.StatusCode -eq 200 -and $r3d.StatusCode -eq 409)
# Esperamos que FALLE (expected=false) porque piloto-0 no limita overbooking
$runner.AddResult("overbooking protection (<=3 per day)", $hasOverbookProtection, ("HTTPs: {0}/{1}/{2}/{3}" -f $r3a.StatusCode,$r3b.StatusCode,$r3c.StatusCode,$r3d.StatusCode), $false)

# --- 4) Week ---
$r4 = Invoke-Post "$BASE/request" @{ type="week"; employeeId=(New-EmployeeId); startDay=$WEEK }
$runner.AddResult("week request success ($WEEK)", ($r4.StatusCode -eq 200), ("HTTP " + $r4.StatusCode), $true)

# --- 5) Input validation ---
$r5a = Invoke-Post "$BASE/request" @{ type="day"; employeeId=$EMP; day="invalid-date" }
$r5b = Invoke-Post "$BASE/request" @{ type="day"; employeeId=$EMP; day="01-10-2025" }
$runner.AddResult("input validation (dates invalid)", (($r5a.StatusCode -ge 400) -and ($r5b.StatusCode -ge 400)), ("HTTPs {0}/{1}" -f $r5a.StatusCode,$r5b.StatusCode), $true)

# --- 6) DB checks ---
Write-Host "`n--- Verificaciones de base de datos ---" -ForegroundColor Cyan

# Contar vacaciones por empleado
$mongoScript = @"
db.employees.aggregate([
  { \`$unwind: '\`$vacations' },
  { \`$group: { _id: '\`$employeeId', count: { \`$sum: 1 } } },
  { \`$project: { _id: 0, employeeId: '\`$_id', count: 1 } }
]).forEach(printjson)
"@
Write-Host "Vacaciones por empleado:" -ForegroundColor Cyan
Invoke-Mongo $mongoScript

# --- 7) Resumen ---
$runner.PrintSummary()
