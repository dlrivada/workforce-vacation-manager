# Debug detallado del problema del resumen
$ErrorActionPreference = "Stop"

$script:RESULTS = @()
function Add-Result($name, $ok, $detail="") {
  Write-Host "DEBUG: Adding result: name=[$name] ok=[$ok] detail=[$detail]" -ForegroundColor Magenta
  $script:RESULTS += [PSCustomObject]@{ Test=$name; OK=[bool]$ok; Detail=$detail }
  if ($ok) { Write-Host "[PASS] $name" -ForegroundColor Green } else { Write-Host "[FAIL] $name" -ForegroundColor Red }
  if ($detail) { Write-Host "      $detail" -ForegroundColor DarkGray }
}

# Agregar varios tests de ejemplo
Add-Result "health endpoint" $true
Add-Result "day request success (2025-10-06 EMP1)" $true ("HTTP 200")
Add-Result "idempotency same key returns same result" $true ("HTTPs 200/200")
Add-Result "concurrency cap 2025-10-07 (<=3 succeed, 409 thereafter)" $true ("OK=3, 409=7, other=0")

Write-Host "`n=== FULL DEBUG RESULTS ===" -ForegroundColor Magenta
for ($i = 0; $i -lt $script:RESULTS.Count; $i++) {
    $r = $script:RESULTS[$i]
    Write-Host "[$i] Test: [$($r.Test)] OK: [$($r.OK)] Detail: [$($r.Detail)]" -ForegroundColor Cyan
}

Write-Host "`n=== RESUMEN DEBUG ===" -ForegroundColor Yellow
for ($i = 0; $i -lt $script:RESULTS.Count; $i++) {
  $r = $script:RESULTS[$i]
  $statusText = if ($r.OK) { "OK" } else { "FAIL" }
  $color = if ($r.OK) { "Green" } else { "Red" }
  $testName = $r.Test
  Write-Host "[$i] Processing: name=[$testName] ok=[$($r.OK)] status=[$statusText]" -ForegroundColor Magenta
  $formatted = "{0,-65} {1}" -f $testName, $statusText
  Write-Host "[$i] Formatted: [$formatted]" -ForegroundColor Cyan
  Write-Host $formatted -ForegroundColor $color
  if ($r.Detail) { Write-Host ("{0,67}" -f $r.Detail) -ForegroundColor DarkGray }
}