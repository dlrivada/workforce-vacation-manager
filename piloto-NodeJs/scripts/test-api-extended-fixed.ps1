# test-api-extended-fixed.ps1
# Extended API validation with concurrency testing

#Requires -Version 5.1
$ErrorActionPreference = "Stop"

# Import shared test utilities
$modulePath = Join-Path $PSScriptRoot "..\..\scripts\TestHelpers.psm1"
Import-Module $modulePath -Force

# Configuration
$config = @{
    BaseUrl = "http://localhost:3000"
    PeriodId = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"
    DeptId = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb"
    WeekStart = "2025-10-06"
    NumDays = 7
    ConcurrentAttemptsPerDay = 10
}

# Initialize test runner
$runner = [TestRunner]::new()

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
        day = $config.WeekStart
    }

$runner.AddResult(
    "day request success",
    ($response.StatusCode -eq 200 -and $response.Body.status -eq "SUCCESS"),
    "HTTP $($response.StatusCode)"
)

# Test 3: Idempotency
$idempotencyKey = "demo-idem-02"
$headers = @{ "Idempotency-Key" = $idempotencyKey }

$response1 = Invoke-ApiPost `
    -Url "$($config.BaseUrl)/requests/day" `
    -Body @{
        periodIdHex = $config.PeriodId
        deptIdHex = $config.DeptId
        employeeIdHex = $emp1
        day = $config.WeekStart
    } `
    -Headers $headers

$response2 = Invoke-ApiPost `
    -Url "$($config.BaseUrl)/requests/day" `
    -Body @{
        periodIdHex = $config.PeriodId
        deptIdHex = $config.DeptId
        employeeIdHex = $emp1
        day = $config.WeekStart
    } `
    -Headers $headers

$idempotencyPassed = (
    $response1.StatusCode -eq 200 -and
    $response2.StatusCode -eq 200 -and
    $response1.Body.status -eq $response2.Body.status -and
    $response1.Body.slotId -eq $response2.Body.slotId
)

$runner.AddResult(
    "idempotency returns same result",
    $idempotencyPassed,
    "HTTP $($response1.StatusCode)/$($response2.StatusCode)"
)

# Test 4: Concurrency per day
Write-Host "`n=== Concurrency Testing ($($config.ConcurrentAttemptsPerDay) attempts per day) ===" -ForegroundColor Cyan

$startDate = [DateTime]::ParseExact($config.WeekStart, 'yyyy-MM-dd', $null)
$days = 0..($config.NumDays - 1) | ForEach-Object {
    $startDate.AddDays($_).ToString('yyyy-MM-dd')
}

foreach ($day in $days) {
    Write-Host "`n--- Day: $day ---" -ForegroundColor Yellow

    $jobs = 1..$config.ConcurrentAttemptsPerDay | ForEach-Object {
        $employeeId = New-EmployeeHex
        $requestBody = @{
            periodIdHex = $config.PeriodId
            deptIdHex = $config.DeptId
            employeeIdHex = $employeeId
            day = $day
        } | ConvertTo-Json -Depth 5 -Compress

        Start-Job -ScriptBlock {
            param($baseUrl, $jsonBody)
            Start-Sleep -Milliseconds (Get-Random -Minimum 0 -Maximum 150)

            try {
                $resp = Invoke-WebRequest `
                    -Uri "$baseUrl/requests/day" `
                    -Method POST `
                    -Body $jsonBody `
                    -ContentType "application/json" `
                    -ErrorAction Stop

                [PSCustomObject]@{
                    StatusCode = $resp.StatusCode
                    Body = $resp.Content
                }
            } catch {
                $code = if ($_.Exception.Response) {
                    [int]$_.Exception.Response.StatusCode
                } else {
                    0
                }

                [PSCustomObject]@{
                    StatusCode = $code
                    Body = ""
                }
            }
        } -ArgumentList $config.BaseUrl, $requestBody
    }

    $null = Wait-Job -Job $jobs
    $results = $jobs | Receive-Job
    $null = $jobs | Remove-Job

    $statusCodes = $results | Select-Object -ExpandProperty StatusCode
    $okCount = ($statusCodes | Where-Object { $_ -eq 200 }).Count
    $conflictCount = ($statusCodes | Where-Object { $_ -eq 409 }).Count
    $otherCount = ($statusCodes | Where-Object { $_ -ne 200 -and $_ -ne 409 }).Count

    Write-Host "200: $okCount | 409: $conflictCount | other: $otherCount"

    $testPassed = (
        $okCount -le 3 -and
        ($config.ConcurrentAttemptsPerDay -le 3 -or $conflictCount -ge 1) -and
        $otherCount -eq 0
    )

    $runner.AddResult(
        "concurrency cap $day (<=3 succeed)",
        $testPassed,
        "OK=$okCount, 409=$conflictCount, other=$otherCount"
    )
}

# Test 5: Database validation - no more than 3 allocated per day
$fromDay = $days[0]
$toDay = $days[-1]

$query1 = @"
SELECT day, COUNT(*) cnt
FROM day_slots
WHERE status='ALLOCATED' AND day BETWEEN '$fromDay' AND '$toDay'
GROUP BY day
HAVING cnt > 3;
"@

$dbResult1 = Invoke-MySqlQuery -Query $query1
$runner.AddResult(
    "DB: no more than 3 ALLOCATED per day",
    [string]::IsNullOrWhiteSpace($dbResult1),
    ""
)

# Test 6: Database validation - no duplicate (day, slot_no)
$query2 = @"
SELECT day, slot_no, COUNT(*) cnt
FROM day_slots
WHERE status='ALLOCATED' AND day BETWEEN '$fromDay' AND '$toDay'
GROUP BY day, slot_no
HAVING cnt > 1;
"@

$dbResult2 = Invoke-MySqlQuery -Query $query2
$runner.AddResult(
    "DB: no duplicate (day,slot_no) in ALLOCATED",
    [string]::IsNullOrWhiteSpace($dbResult2),
    ""
)

# Print summary
$runner.PrintSummary()

# Exit with appropriate code
exit ($runner.PassedCount -eq $runner.TotalCount ? 0 : 1)
