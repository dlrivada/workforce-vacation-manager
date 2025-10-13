param(
    [int]$TimeoutSec = 900
)

$ErrorActionPreference = 'Stop'

$scriptPath = Join-Path $PSScriptRoot 'run-coverage-local.ps1'
if (-not (Test-Path $scriptPath)) {
    throw "No se encontró $scriptPath"
}

$job = Start-Job -ScriptBlock { & $using:scriptPath }
$completed = $false
try {
    $null = Wait-Job -Job $job -Timeout $TimeoutSec
    $completed = ($job.State -eq 'Completed')
} finally {
    if (-not $completed) {
        try {
            Stop-Job -Job $job | Out-Null
        } catch {
            Write-Warning "Failed to stop job: $_"
        }
        Write-Host "Timeout alcanzado (${TimeoutSec}s). Script detenido." -ForegroundColor Yellow
    }
    try {
        Receive-Job -Job $job -Keep | Out-Host
    } catch {
        Write-Warning "Failed to receive job output: $_"
    }
    try {
        Remove-Job -Job $job -Force | Out-Null
    } catch {
        Write-Debug "Failed to remove job: $_"
    }
}

if (-not $completed) { exit 1 } else { exit 0 }
