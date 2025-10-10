# scripts/test-api-extended-fixed.ps1
# Test extendido corregido para validación exhaustiva

$ErrorActionPreference = "Stop"

# ========== Config ==========
$BASE        = "http://localhost:3000"
$PERIOD      = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"
$DEPT        = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb"

$WEEK_START  = "2025-10-06"  # día inicial
$NUM_DAYS    = 7             # nº de días a probar
$CONC_ATTEMPTS_PER_DAY = 10  # concurrencia por día

# MySQL
function Invoke-MySql([string]$sql) {
  $oneLine = ($sql -replace "`r?`n"," ")
  docker compose exec -T mysql sh -lc "mysql -uroot -proot -N -e \"$oneLine\""
}

# ========== Utilidades ==========
$global:TestResults = @()
$global:TestsPassed = 0
$global:TestsTotal = 0

function Test-Result($name, $ok, $detail="") {
  $global:TestResults += @{Name=$name; Passed=$ok; Detail=$detail}
  $global:TestsTotal++
  if ($ok) { 
    $global:TestsPassed++
    Write-Host "[PASS] $name" -ForegroundColor Green 
  } else { 
    Write-Host "[FAIL] $name" -ForegroundColor Red 
  }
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
    $raw=""; try { if($resp){ $raw=(New-Object IO.StreamReader($resp.GetResponseStream())).ReadToEnd() } } catch {}
    [PSCustomObject]@{ StatusCode=$code; BodyRaw=$raw; Body=$null }
  }
}

function Test-Health() {
  try {
    $r = Invoke-WebRequest -Uri "$BASE/health" -Method GET -ErrorAction Stop
    (($r.StatusCode -eq 200) -and (($r.Content | ConvertFrom-Json).ok))
  } catch { $false }
}

# ========== 0) Health ==========
Test-Result "health endpoint" (Test-Health)

# ========== 1) Smoke tests ==========
$EMP1 = New-EmployeeHex
$DAY  = $WEEK_START

$r1 = Invoke-Post "$BASE/requests/day" @{ periodIdHex=$PERIOD; deptIdHex=$DEPT; employeeIdHex=$EMP1; day=$DAY }
Test-Result "day request success ($DAY EMP1)" ($r1.StatusCode -eq 200 -and $r1.Body.status -eq "SUCCESS") ("HTTP " + $r1.StatusCode)

# Idempotencia
$IDEM = "demo-idem-02"
$h = @{ "Idempotency-Key" = $IDEM }
$r2a = Invoke-Post "$BASE/requests/day" @{ periodIdHex=$PERIOD; deptIdHex=$DEPT; employeeIdHex=$EMP1; day=$DAY } $h
$r2b = Invoke-Post "$BASE/requests/day" @{ periodIdHex=$PERIOD; deptIdHex=$DEPT; employeeIdHex=$EMP1; day=$DAY } $h
$idemOK = ($r2a.StatusCode -eq 200 -and $r2b.StatusCode -eq 200 -and
          ($r2a.Body.status -eq $r2b.Body.status) -and ($r2a.Body.slotId -eq $r2b.Body.slotId))
Test-Result "idempotency same key returns same result" $idemOK ("HTTPs {0}/{1}" -f $r2a.StatusCode,$r2b.StatusCode)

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
        $raw=""; try { if($r){ $raw=(New-Object IO.StreamReader($r.GetResponseStream())).ReadToEnd() } } catch {}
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
  Test-Result "concurrency cap $d (<=3 succeed, 409 thereafter)" $dayPass ("OK={0}, 409={1}, other={2}" -f $okCount,$conflicts,$others)
}

# ========== 3) Checks de DB globales ==========
$from = $days[0]; $to = $days[-1]

$out1 = Invoke-MySql @"
USE vacations;
SELECT day, COUNT(*) cnt
FROM day_slots
WHERE status='ALLOCATED' AND day BETWEEN '$from' AND '$to'
GROUP BY day
HAVING cnt > 3;
"@
Test-Result "DB [$from..$to]: no more than 3 ALLOCATED/day" ([string]::IsNullOrWhiteSpace($out1))

$out2 = Invoke-MySql @"
USE vacations;
SELECT day, slot_no, COUNT(*) cnt
FROM day_slots
WHERE status='ALLOCATED' AND day BETWEEN '$from' AND '$to'
GROUP BY day, slot_no
HAVING cnt > 1;
"@
Test-Result "DB [$from..$to]: no duplicate (day,slot_no) in ALLOCATED" ([string]::IsNullOrWhiteSpace($out2))

# ========== 4) Resumen Final ==========
Write-Host "`n============ RESUMEN ============" -ForegroundColor Yellow
foreach ($test in $global:TestResults) {
  $statusText = if ($test.Passed) { "OK" } else { "FAIL" }
  $color = if ($test.Passed) { "Green" } else { "Red" }
  Write-Host ("{0,-65} {1}" -f $test.Name, $statusText) -ForegroundColor $color
  if ($test.Detail) { Write-Host ("{0,67}" -f $test.Detail) -ForegroundColor DarkGray }
}

Write-Host ("----------------------------------`nPassed {0}/{1}" -f $global:TestsPassed, $global:TestsTotal) -ForegroundColor Yellow
if ($global:TestsPassed -eq $global:TestsTotal) {
  Write-Host "✅ OK: límite de 3 reservas por día y manejo correcto de conflictos." -ForegroundColor Green
} else {
  Write-Host "❌ Fallos detectados: revisa detalles y *logs* de la API." -ForegroundColor Red
}