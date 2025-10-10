# Performance Benchmark Startup Script
# Starts shared observability stack and both pilots for comparison

param(
    [Parameter(Mandatory=$false)]
    [ValidateSet("all", "observability", "nodejs", "dotnet")]
    [string]$Target = "all",

    [Parameter(Mandatory=$false)]
    [switch]$Down,

    [Parameter(Mandatory=$false)]
    [switch]$Rebuild
)

$ErrorActionPreference = "Stop"

Write-Host "==================================" -ForegroundColor Cyan
Write-Host "  Vacation Pilots - Benchmark Setup" -ForegroundColor Cyan
Write-Host "==================================" -ForegroundColor Cyan
Write-Host ""

function Start-ObservabilityStack {
    Write-Host "[1/3] Starting Observability Stack..." -ForegroundColor Yellow
    Write-Host "  ├─ Grafana:    http://localhost:3001 (admin/admin)" -ForegroundColor Gray
    Write-Host "  ├─ Prometheus: http://localhost:9090" -ForegroundColor Gray
    Write-Host "  ├─ Jaeger:     http://localhost:16686" -ForegroundColor Gray
    Write-Host "  └─ Loki:       http://localhost:3100" -ForegroundColor Gray
    Write-Host ""

    docker-compose -f docker-compose.observability.yml up -d

    if ($LASTEXITCODE -ne 0) {
        Write-Host "✗ Failed to start observability stack" -ForegroundColor Red
        exit 1
    }

    Write-Host "✓ Observability stack started" -ForegroundColor Green
    Write-Host ""

    # Wait for services to be ready
    Write-Host "  Waiting for services to be ready..." -ForegroundColor Gray
    Start-Sleep -Seconds 10
}

function Start-NodejsPilot {
    Write-Host "[2/3] Starting Node.js Pilot..." -ForegroundColor Yellow
    Write-Host "  ├─ API:        http://localhost:3000" -ForegroundColor Gray
    Write-Host "  ├─ Frontend:   http://localhost:5173" -ForegroundColor Gray
    Write-Host "  ├─ MySQL:      localhost:3306" -ForegroundColor Gray
    Write-Host "  └─ Metrics:    http://localhost:3000/metrics" -ForegroundColor Gray
    Write-Host ""

    Set-Location piloto-NodeJs

    if ($Rebuild) {
        docker-compose build --no-cache
    }

    docker-compose up -d

    if ($LASTEXITCODE -ne 0) {
        Write-Host "✗ Failed to start Node.js pilot" -ForegroundColor Red
        Set-Location ..
        exit 1
    }

    Set-Location ..
    Write-Host "✓ Node.js pilot started" -ForegroundColor Green
    Write-Host ""
}

function Start-DotnetPilot {
    Write-Host "[3/3] Starting .NET Pilot..." -ForegroundColor Yellow
    Write-Host "  ├─ API:        http://localhost:5000" -ForegroundColor Gray
    Write-Host "  ├─ PostgreSQL: localhost:5432" -ForegroundColor Gray
    Write-Host "  ├─ Redis:      localhost:6379" -ForegroundColor Gray
    Write-Host "  └─ Metrics:    http://localhost:5000/metrics" -ForegroundColor Gray
    Write-Host ""

    Set-Location piloto-Net

    if ($Rebuild) {
        docker-compose build --no-cache
    }

    docker-compose up -d

    if ($LASTEXITCODE -ne 0) {
        Write-Host "✗ Failed to start .NET pilot" -ForegroundColor Red
        Set-Location ..
        exit 1
    }

    Set-Location ..
    Write-Host "✓ .NET pilot started" -ForegroundColor Green
    Write-Host ""
}

function Stop-AllServices {
    Write-Host "Stopping all services..." -ForegroundColor Yellow
    Write-Host ""

    # Stop pilots
    if (Test-Path "piloto-NodeJs/docker-compose.yml") {
        Write-Host "  Stopping Node.js pilot..." -ForegroundColor Gray
        Set-Location piloto-NodeJs
        docker-compose down
        Set-Location ..
    }

    if (Test-Path "piloto-Net/docker-compose.yml") {
        Write-Host "  Stopping .NET pilot..." -ForegroundColor Gray
        Set-Location piloto-Net
        docker-compose down
        Set-Location ..
    }

    # Stop observability stack
    Write-Host "  Stopping observability stack..." -ForegroundColor Gray
    docker-compose -f docker-compose.observability.yml down

    Write-Host ""
    Write-Host "✓ All services stopped" -ForegroundColor Green
}

# Main execution
try {
    if ($Down) {
        Stop-AllServices
        exit 0
    }

    # Start services based on target
    switch ($Target) {
        "all" {
            Start-ObservabilityStack
            Start-NodejsPilot
            Start-DotnetPilot
        }
        "observability" {
            Start-ObservabilityStack
        }
        "nodejs" {
            Start-ObservabilityStack
            Start-NodejsPilot
        }
        "dotnet" {
            Start-ObservabilityStack
            Start-DotnetPilot
        }
    }

    Write-Host "==================================" -ForegroundColor Cyan
    Write-Host "  ✓ Startup Complete!" -ForegroundColor Green
    Write-Host "==================================" -ForegroundColor Cyan
    Write-Host ""
    Write-Host "Access points:" -ForegroundColor White
    Write-Host "  • Grafana:    http://localhost:3001 (admin/admin)" -ForegroundColor Cyan
    Write-Host "  • Node.js:    http://localhost:3000" -ForegroundColor Cyan
    Write-Host "  • .NET:       http://localhost:5000" -ForegroundColor Cyan
    Write-Host "  • Prometheus: http://localhost:9090" -ForegroundColor Cyan
    Write-Host "  • Jaeger:     http://localhost:16686" -ForegroundColor Cyan
    Write-Host ""
    Write-Host "To stop all services:" -ForegroundColor Yellow
    Write-Host "  .\start-benchmarks.ps1 -Down" -ForegroundColor Gray
    Write-Host ""

} catch {
    Write-Host ""
    Write-Host "✗ Error: $_" -ForegroundColor Red
    Write-Host ""
    Write-Host "Rolling back..." -ForegroundColor Yellow
    Stop-AllServices
    exit 1
}