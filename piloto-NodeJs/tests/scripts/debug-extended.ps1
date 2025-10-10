# Debug del test extendido
$ErrorActionPreference = "Stop"

# --- Config ---
$BASE        = "http://localhost:3000"
$PERIOD      = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"
$DEPT        = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb"

$global:RESULTS = @()
function Add-Result($name, $ok, $detail="") {
  $global:RESULTS += [PSCustomObject]@{ Test=$name; OK=[bool]$ok; Detail=$detail }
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
    $raw=""; try { if($resp){ $raw=(New-Object IO.StreamReader($resp.GetResponseStream())).ReadToEnd() } } catch { Write-Verbose "Could not read response stream" }
    [PSCustomObject]@{ StatusCode=$code; BodyRaw=$raw; Body=$null }
  }
}

# Test simple
$EMP1 = New-EmployeeHex
$DAY  = "2025-10-06"

$r1 = Invoke-Post "$BASE/requests/day" @{ periodIdHex=$PERIOD; deptIdHex=$DEPT; employeeIdHex=$EMP1; day=$DAY }
Add-Result "day request success ($DAY EMP1)" ($r1.StatusCode -eq 200 -and $r1.Body.status -eq "SUCCESS") ("HTTP " + $r1.StatusCode)

Write-Host "`n=== DEBUG RESULTS ===" -ForegroundColor Magenta
$global:RESULTS | ForEach-Object { 
    Write-Host "Test: [$($_.Test)] OK: [$($_.OK)] Detail: [$($_.Detail)]" -ForegroundColor Cyan
}

# Test del resumen
Write-Host "`n=== RESUMEN DEBUG ===" -ForegroundColor Yellow
foreach ($r in $global:RESULTS) {
  $statusText = if ($r.OK) { "OK" } else { "FAIL" }
  $color = if ($r.OK) { "Green" } else { "Red" }
  $testName = $r.Test
  $formatted = "{0,-65} {1}" -f $testName, $statusText
  Write-Host "Raw format: [$formatted]" -ForegroundColor Magenta
  Write-Host $formatted -ForegroundColor $color
  if ($r.Detail) { Write-Host ("{0,67}" -f $r.Detail) -ForegroundColor DarkGray }
}