# Debug test script
$BASE = "http://localhost:8080"

# Test overbooking protection
Write-Host "=== OVERBOOKING TEST ===" -ForegroundColor Yellow

# First employee
$body1 = @{
    periodIdHex = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"
    deptIdHex = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb"
    employeeIdHex = "11111111111111111111111111111111"
    day = "2025-12-01"
} | ConvertTo-Json

$response1 = Invoke-RestMethod -Uri "$BASE/requests/day" -Method POST -Body $body1 -ContentType "application/json"
Write-Host "First employee - Status: $($response1.status), HTTP: 200"

# Second employee (should be FULL)
$body2 = @{
    periodIdHex = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"
    deptIdHex = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb"
    employeeIdHex = "22222222222222222222222222222222"
    day = "2025-12-01"
} | ConvertTo-Json

try {
    $response2 = Invoke-RestMethod -Uri "$BASE/requests/day" -Method POST -Body $body2 -ContentType "application/json"
    Write-Host "Second employee - Status: $($response2.status), HTTP: 200 (UNEXPECTED)"
} catch {
    Write-Host "Second employee - HTTP: $($_.Exception.Response.StatusCode)"
    if ($_.Exception.Response.StatusCode -eq 'Conflict') {
        Write-Host "This should be 409 with FULL status"
    }
}

# Test invalid ID
Write-Host "`n=== INVALID ID TEST ===" -ForegroundColor Yellow
try {
    $invalidResponse = Invoke-RestMethod -Uri "$BASE/requests/day" -Method POST -Body '{"periodIdHex":"INVALID","deptIdHex":"bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb","employeeIdHex":"cccccccccccccccccccccccccccccccc","day":"2025-11-15"}' -ContentType "application/json"
    Write-Host "Invalid ID - Status: $($invalidResponse.status), HTTP: 200 (UNEXPECTED)"
} catch {
    Write-Host "Invalid ID - HTTP: $($_.Exception.Response.StatusCode)"
}