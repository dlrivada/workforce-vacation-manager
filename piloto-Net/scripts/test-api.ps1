# test-api.ps1
# .NET Pilot API validation tests

#Requires -Version 5.1
$ErrorActionPreference = "Stop"

# Import shared test utilities
$modulePath = Join-Path $PSScriptRoot "..\..\scripts\TestHelpers.psm1"
Import-Module $modulePath -Force

# Configuration
$config = @{
    BaseUrl = "https://localhost:5000"
    PeriodId = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"
    DeptId = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb"
    Day1 = "2025-11-01"
    Day2 = "2025-11-02"
    Day3 = "2025-11-10"
    WeekStart = "2025-11-03"
}

# Skip SSL certificate validation for self-signed certificates
if ($PSVersionTable.PSVersion.Major -ge 6) {
    $PSDefaultParameterValues = @{
        "Invoke-WebRequest:SkipCertificateCheck" = $true
        "Invoke-RestMethod:SkipCertificateCheck" = $true
    }
}

# Initialize test runner
$runner = [TestRunner]::new()

# Prepare test data
Write-Host "🔄 Preparing test data..." -ForegroundColor Cyan
try {
    $bootstrapResponse = Invoke-ApiPost -Url "$($config.BaseUrl)/admin/bootstrap" -Body @{}
    if ($bootstrapResponse.StatusCode -eq 200) {
        Write-Host "✅ Test data created successfully" -ForegroundColor Green
    } else {
        Write-Host "⚠️ Could not create test data: HTTP $($bootstrapResponse.StatusCode)" -ForegroundColor Yellow
    }
} catch {
    Write-Host "⚠️ Error preparing data: $_" -ForegroundColor Yellow
}

# Test 1: Health check
$runner.AddResult("health endpoint", (Test-ApiHealth -BaseUrl $config.BaseUrl), "")

# Test 2: Basic day request
$emp1 = New-EmployeeHex
$response = Invoke-ApiPost `
    -Url "$($config.BaseUrl)/requests/day" `
    -Body @{
        periodIdHex = $config.PeriodId
        deptIdHex = $config.DeptId
        employeeIdHex = $emp1
        day = $config.Day1
    }

$runner.AddResult(
    "day request success ($($config.Day1) EMP)",
    ($response.StatusCode -eq 200 -and $response.Body.Status -eq "SUCCESS"),
    "HTTP $($response.StatusCode)"
)

# Test 3: Idempotency
$idempotencyKey = "demo-idem-01"
$headers = @{ "Idempotency-Key" = $idempotencyKey }
$emp2 = New-EmployeeHex

$response1 = Invoke-ApiPost `
    -Url "$($config.BaseUrl)/requests/day" `
    -Body @{
        periodIdHex = $config.PeriodId
        deptIdHex = $config.DeptId
        employeeIdHex = $emp2
        day = $config.Day2
    } `
    -Headers $headers

$response2 = Invoke-ApiPost `
    -Url "$($config.BaseUrl)/requests/day" `
    -Body @{
        periodIdHex = $config.PeriodId
        deptIdHex = $config.DeptId
        employeeIdHex = $emp2
        day = $config.Day2
    } `
    -Headers $headers

$idempotencyPassed = (
    $response1.StatusCode -eq 200 -and
    $response2.StatusCode -eq 200 -and
    $response1.Body.Status -eq $response2.Body.Status -and
    $response1.Body.day -eq $response2.Body.day
)

Write-Host "DEBUG 1a: $($response1.Body.Status) $($response1.Body.day) $($response1.Body.slotId)"
Write-Host "DEBUG 1b: $($response2.Body.Status) $($response2.Body.day) $($response2.Body.slotId)"

$runner.AddResult(
    "idempotency same key returns same result",
    $idempotencyPassed,
    "HTTP $($response1.StatusCode)/$($response2.StatusCode)"
)

# Test 4: Overbooking protection (4 requests for same day)
$emp3 = New-EmployeeHex
$emp4 = New-EmployeeHex
$emp5 = New-EmployeeHex
$emp6 = New-EmployeeHex

$r3a = Invoke-ApiPost "$($config.BaseUrl)/requests/day" @{
    periodIdHex = $config.PeriodId
    deptIdHex = $config.DeptId
    employeeIdHex = $emp3
    day = $config.Day3
}

$r3b = Invoke-ApiPost "$($config.BaseUrl)/requests/day" @{
    periodIdHex = $config.PeriodId
    deptIdHex = $config.DeptId
    employeeIdHex = $emp4
    day = $config.Day3
}

$r3c = Invoke-ApiPost "$($config.BaseUrl)/requests/day" @{
    periodIdHex = $config.PeriodId
    deptIdHex = $config.DeptId
    employeeIdHex = $emp5
    day = $config.Day3
}

$r3d = Invoke-ApiPost "$($config.BaseUrl)/requests/day" @{
    periodIdHex = $config.PeriodId
    deptIdHex = $config.DeptId
    employeeIdHex = $emp6
    day = $config.Day3
}

$overbookingPassed = (
    $r3a.StatusCode -eq 200 -and
    $r3b.StatusCode -eq 200 -and
    $r3c.StatusCode -eq 200 -and
    $r3d.StatusCode -eq 409
)

$runner.AddResult(
    "overbooking protection (<=3 per day)",
    $overbookingPassed,
    "HTTP: $($r3a.StatusCode)/$($r3b.StatusCode)/$($r3c.StatusCode)/$($r3d.StatusCode)"
)

# Test 5: Week request
$weekResponse = Invoke-ApiPost "$($config.BaseUrl)/requests/week" @{
    periodIdHex = $config.PeriodId
    deptIdHex = $config.DeptId
    employeeIdHex = (New-EmployeeHex)
    startDay = $config.WeekStart
}

$runner.AddResult(
    "week request success ($($config.WeekStart))",
    ($weekResponse.StatusCode -eq 200 -and $weekResponse.Body.Status -eq "SUCCESS"),
    "HTTP $($weekResponse.StatusCode)"
)

# Test 6: Input validation
$r5a = Invoke-ApiPost "$($config.BaseUrl)/requests/day" @{
    periodIdHex = $config.PeriodId
    deptIdHex = $config.DeptId
    employeeIdHex = $emp1
    day = "1900-01-01"
}

$r5b = Invoke-ApiPost "$($config.BaseUrl)/requests/day" @{
    periodIdHex = $config.PeriodId
    deptIdHex = $config.DeptId
    employeeIdHex = $emp1
    day = "01-10-2025"
}

$runner.AddResult(
    "input validation (invalid dates)",
    (($r5a.StatusCode -ge 400) -and ($r5b.StatusCode -ge 400)),
    "HTTP $($r5a.StatusCode)/$($r5b.StatusCode)"
)

# Test 7: Database validation - no more than 3 ALLOCATED per day
$query1 = @"
SELECT day, COUNT(*) cnt
FROM day_slots
WHERE status='ALLOCATED' AND day BETWEEN '$($config.WeekStart)' AND '$($config.WeekStart)'
GROUP BY day
HAVING cnt > 3;
"@

$dbResult1 = Invoke-PostgreSqlQuery -Query $query1
$runner.AddResult(
    "DB: no more than 3 ALLOCATED per day",
    [string]::IsNullOrWhiteSpace($dbResult1),
    ""
)

# Test 8: Database validation - no duplicate (day, slot_no)
$query2 = @"
SELECT day, slot_no, COUNT(*) cnt
FROM day_slots
WHERE status='ALLOCATED' AND day BETWEEN '$($config.WeekStart)' AND '$($config.WeekStart)'
GROUP BY day, slot_no
HAVING cnt > 1;
"@

$dbResult2 = Invoke-PostgreSqlQuery -Query $query2
$runner.AddResult(
    "DB: no duplicate ALLOCATED for same day+slot",
    [string]::IsNullOrWhiteSpace($dbResult2),
    ""
)

# Informational queries
Write-Host "`n--- Recent audit events ---" -ForegroundColor Cyan
Invoke-PostgreSqlQuery @"
SELECT id, ts, type, data->>'Status' AS resultStatus
FROM audit_events
ORDER BY id DESC LIMIT 10;
"@

Write-Host "`n--- Recent idempotency keys ---" -ForegroundColor Cyan
Invoke-PostgreSqlQuery @"
SELECT id, scope, key, created_at
FROM idempotency_keys
ORDER BY id DESC LIMIT 10;
"@

# Print summary
$runner.PrintSummary()

# Exit with appropriate code
exit ($runner.PassedCount -eq $runner.TotalCount ? 0 : 1)
