param(
    [switch]$NoContainers
)

$ErrorActionPreference = 'Stop'

function Wait-Port([int]$Port, [int]$TimeoutSec = 60) {
    $sw = [Diagnostics.Stopwatch]::StartNew()
    while ($sw.Elapsed.TotalSeconds -lt $TimeoutSec) {
        try {
            $client = New-Object System.Net.Sockets.TcpClient
            $async = $client.BeginConnect('127.0.0.1', $Port, $null, $null)
            $ok = $async.AsyncWaitHandle.WaitOne(500)
            if ($ok -and $client.Connected) { $client.Close(); return $true }
            $client.Close()
        } catch {
            # Connection refused or timeout - expected when service is not ready yet
            Write-Debug "Port $Port not ready: $_"
        }
        Start-Sleep -Milliseconds 500
    }
    throw "Timeout esperando puerto $Port"
}

if (-not $NoContainers) {
    Write-Host "Arrancando Postgres y Redis en local via Docker..."
    docker ps --format '{{.Names}}' | Select-String -Quiet '^vac-postgres$' | Out-Null
    if ($LASTEXITCODE -ne 0) {
        docker run -d --rm --name vac-postgres -p 5432:5432 -e POSTGRES_USER=app -e POSTGRES_PASSWORD=app -e POSTGRES_DB=vacations postgres:16-alpine | Out-Null
    }
    docker ps --format '{{.Names}}' | Select-String -Quiet '^vac-redis$' | Out-Null
    if ($LASTEXITCODE -ne 0) {
        docker run -d --rm --name vac-redis -p 6379:6379 redis:7-alpine | Out-Null
    }
}

Write-Host "Esperando puertos..."
Wait-Port 5432 | Out-Null
Wait-Port 6379 | Out-Null

$repoRoot = Resolve-Path "$PSScriptRoot\..\..\.." | Select-Object -ExpandProperty Path
Push-Location $repoRoot

# Restaurar herramientas si es necesario
try {
    reportgenerator -? | Out-Null
} catch {
    Write-Host "Installing reportgenerator tool..."
    dotnet tool install --global dotnet-reportgenerator-globaltool | Out-Null
    $env:PATH += ";$env:USERPROFILE\.dotnet\tools"
}

Write-Host "Ejecutando tests con cobertura filtrada (Coverlet runsettings)..."
$runsettings = Join-Path $repoRoot 'coverlet.runsettings'
& dotnet test 'vacations-pilot.sln' --collect:"XPlat Code Coverage" --settings $runsettings

Write-Host "Generando informe HTML y badge locales (solo Api + Services)..."
$files = Get-ChildItem -Recurse -Filter coverage.cobertura.xml | Select-Object -ExpandProperty FullName
if (-not $files) { throw 'No se encontraron coverage.cobertura.xml' }
$targetDir = Join-Path $repoRoot 'coveragereport-local'
if (Test-Path $targetDir) { Remove-Item $targetDir -Recurse -Force }
$reportsArg = ($files -join ';')
reportgenerator -reports:"$reportsArg" -targetdir:"$targetDir" -reporttypes:"Html;TextSummary" -assemblyfilters:+Api -classfilters:+VacationApi.Services.* | Out-Null

Write-Host "Resumen de cobertura:" -ForegroundColor Green
Get-Content (Join-Path $targetDir 'Summary.txt') | Write-Host

Write-Host "Informe HTML: $targetDir\index.htm"

Pop-Location
