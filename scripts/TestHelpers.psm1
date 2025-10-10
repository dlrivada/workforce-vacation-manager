# TestHelpers.psm1
# PowerShell module with shared testing utilities

<#
.SYNOPSIS
    Shared testing utilities for vacation API validation
#>

class TestResult {
    [string]$Name
    [bool]$Passed
    [string]$Detail
}

class TestRunner {
    [System.Collections.Generic.List[TestResult]]$Results
    [int]$PassedCount
    [int]$TotalCount

    TestRunner() {
        $this.Results = [System.Collections.Generic.List[TestResult]]::new()
        $this.PassedCount = 0
        $this.TotalCount = 0
    }

    [void]AddResult([string]$name, [bool]$passed, [string]$detail) {
        $result = [TestResult]@{
            Name = $name
            Passed = $passed
            Detail = $detail
        }
        $this.Results.Add($result)
        $this.TotalCount++

        if ($passed) {
            $this.PassedCount++
            Write-Host "[PASS] $name" -ForegroundColor Green
        } else {
            Write-Host "[FAIL] $name" -ForegroundColor Red
        }

        if ($detail) {
            Write-Host "      $detail" -ForegroundColor DarkGray
        }
    }

    [void]PrintSummary() {
        Write-Host "`n============ RESUMEN ============" -ForegroundColor Yellow

        foreach ($result in $this.Results) {
            $statusText = if ($result.Passed) { "OK" } else { "FAIL" }
            $color = if ($result.Passed) { "Green" } else { "Red" }
            $testName = $result.Name -replace '\s+', ' '
            Write-Host ("{0,-65} {1}" -f $testName, $statusText) -ForegroundColor $color

            if ($result.Detail) {
                Write-Host ("{0,67}" -f $result.Detail) -ForegroundColor DarkGray
            }
        }

        Write-Host ("----------------------------------`nPassed {0}/{1}" -f $this.PassedCount, $this.TotalCount) -ForegroundColor Yellow

        if ($this.PassedCount -eq $this.TotalCount) {
            Write-Host "✅ All tests passed" -ForegroundColor Green
        } else {
            Write-Host "❌ Some tests failed - check API logs" -ForegroundColor Red
        }
    }
}

function New-EmployeeHex {
    <#
    .SYNOPSIS
        Generate a new random employee ID in hex format
    #>
    return ([Guid]::NewGuid().ToString("N"))
}

function Invoke-ApiPost {
    <#
    .SYNOPSIS
        Make a POST request to the API with error handling
    #>
    param(
        [Parameter(Mandatory)]
        [string]$Url,

        [Parameter(Mandatory)]
        [hashtable]$Body,

        [hashtable]$Headers = @{}
    )

    try {
        $json = ($Body | ConvertTo-Json -Depth 6 -Compress)
        $response = Invoke-WebRequest `
            -Uri $Url `
            -Method POST `
            -Headers $Headers `
            -Body $json `
            -ContentType "application/json" `
            -ErrorAction Stop

        return [PSCustomObject]@{
            StatusCode = $response.StatusCode
            BodyRaw = $response.Content
            Body = ($response.Content | ConvertFrom-Json)
        }
    } catch {
        $err = $_.Exception
        $resp = $err.Response
        $code = if ($resp) { [int]$resp.StatusCode } else { 0 }

        $raw = ""
        if ($resp) {
            try {
                $stream = $resp.GetResponseStream()
                $reader = New-Object IO.StreamReader($stream)
                $raw = $reader.ReadToEnd()
            } catch {
                # Ignore stream read errors
            }
        }

        return [PSCustomObject]@{
            StatusCode = $code
            BodyRaw = $raw
            Body = $null
        }
    }
}

function Test-ApiHealth {
    <#
    .SYNOPSIS
        Check if the API health endpoint responds correctly
    #>
    param(
        [Parameter(Mandatory)]
        [string]$BaseUrl
    )

    try {
        $response = Invoke-WebRequest -Uri "$BaseUrl/health" -Method GET -ErrorAction Stop
        $isOk = ($response.StatusCode -eq 200)

        if ($isOk) {
            $content = $response.Content | ConvertFrom-Json
            return $content.ok
        }

        return $false
    } catch {
        return $false
    }
}

function Invoke-MySqlQuery {
    <#
    .SYNOPSIS
        Execute MySQL query in Docker container
    #>
    param(
        [Parameter(Mandatory)]
        [string]$Query
    )

    $oneLine = ($Query -replace "`r?`n", " ")
    docker compose exec -T mysql sh -lc "mysql -uroot -proot -N -e `"$oneLine`""
}

function Invoke-PostgreSqlQuery {
    <#
    .SYNOPSIS
        Execute PostgreSQL query in Docker container
    #>
    param(
        [Parameter(Mandatory)]
        [string]$Query
    )

    $oneLine = ($Query -replace "`r?`n", " ")
    docker compose exec -T postgres sh -lc "psql -U postgres -d vacations -t -c `"$oneLine`""
}

# Export module members
Export-ModuleMember -Function @(
    'New-EmployeeHex',
    'Invoke-ApiPost',
    'Test-ApiHealth',
    'Invoke-MySqlQuery',
    'Invoke-PostgreSqlQuery'
) -Class @(
    'TestRunner',
    'TestResult'
)
