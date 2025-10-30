# Generate All Test Reports - piloto-Net
# Genera todos los tipos de reportes de tests y los organiza en una estructura clara

param(
    [string]$OutputDir = "../docs/test-results",
    [switch]$SkipBenchmarks,
    [switch]$SkipMutation,
    [switch]$OpenReports
)

$ErrorActionPreference = "Stop"
$timestamp = Get-Date -Format "yyyy-MM-dd_HH-mm-ss"
$reportDir = Join-Path $OutputDir $timestamp

Write-Host "🚀 Generando todos los reportes de tests..." -ForegroundColor Cyan
Write-Host "📁 Directorio de salida: $reportDir" -ForegroundColor Gray
Write-Host ""

# Crear directorio de reportes
New-Item -ItemType Directory -Path $reportDir -Force | Out-Null

# ============================================================================
# 1. TESTS UNITARIOS E INTEGRACIÓN
# ============================================================================
Write-Host "📋 1/5 Ejecutando tests unitarios e integración..." -ForegroundColor Yellow

Push-Location ../tests

try {
    # Ejecutar tests con múltiples loggers
    dotnet test --logger "trx;LogFileName=test-results.trx" `
                --logger "html;LogFileName=test-results.html" `
                --logger "json;LogFileName=test-results.json" `
                --collect:"XPlat Code Coverage" `
                --verbosity minimal

    if ($LASTEXITCODE -ne 0) {
        Write-Host "❌ Tests fallaron!" -ForegroundColor Red
        exit 1
    }

    # Copiar resultados
    Copy-Item "TestResults/*.html" $reportDir -ErrorAction SilentlyContinue
    Copy-Item "TestResults/*.trx" $reportDir -ErrorAction SilentlyContinue
    Copy-Item "TestResults/*.json" $reportDir -ErrorAction SilentlyContinue

    Write-Host "✅ Tests completados" -ForegroundColor Green
} finally {
    Pop-Location
}

# ============================================================================
# 2. COBERTURA DE CÓDIGO
# ============================================================================
Write-Host ""
Write-Host "📊 2/5 Generando reporte de cobertura..." -ForegroundColor Yellow

Push-Location ../tests

try {
    # Verificar si reportgenerator está instalado
    $reportGenExists = Get-Command reportgenerator -ErrorAction SilentlyContinue

    if (-not $reportGenExists) {
        Write-Host "⚠️  reportgenerator no encontrado. Instalando..." -ForegroundColor Yellow
        dotnet tool install -g dotnet-reportgenerator-globaltool
    }

    # Generar reporte HTML de cobertura
    reportgenerator -reports:"TestResults/*/coverage.cobertura.xml" `
                    -targetdir:"coverage-report" `
                    -reporttypes:Html

    # Copiar reporte de cobertura
    if (Test-Path "coverage-report") {
        Copy-Item "coverage-report" $reportDir -Recurse
        Write-Host "✅ Reporte de cobertura generado" -ForegroundColor Green
    } else {
        Write-Host "⚠️  No se pudo generar el reporte de cobertura" -ForegroundColor Yellow
    }
} catch {
    Write-Host "⚠️  Error generando reporte de cobertura: $_" -ForegroundColor Yellow
} finally {
    Pop-Location
}

# ============================================================================
# 3. BENCHMARKS
# ============================================================================
if (-not $SkipBenchmarks) {
    Write-Host ""
    Write-Host "⚡ 3/5 Ejecutando benchmarks..." -ForegroundColor Yellow

    Push-Location ../Benchmarks

    try {
        # Ejecutar benchmarks con múltiples exporters
        dotnet run -c Release -- --exporters json html markdown csv

        # Copiar resultados de benchmarks
        if (Test-Path "BenchmarkDotNet.Artifacts/results") {
            New-Item -ItemType Directory -Path "$reportDir/benchmarks" -Force | Out-Null
            Copy-Item "BenchmarkDotNet.Artifacts/results/*" "$reportDir/benchmarks" -Recurse
            Write-Host "✅ Benchmarks completados" -ForegroundColor Green
        } else {
            Write-Host "⚠️  No se encontraron resultados de benchmarks" -ForegroundColor Yellow
        }
    } catch {
        Write-Host "⚠️  Error ejecutando benchmarks: $_" -ForegroundColor Yellow
    } finally {
        Pop-Location
    }
} else {
    Write-Host ""
    Write-Host "⏭️  3/5 Saltando benchmarks (--SkipBenchmarks)" -ForegroundColor Gray
}

# ============================================================================
# 4. MUTATION TESTING
# ============================================================================
if (-not $SkipMutation) {
    Write-Host ""
    Write-Host "🧬 4/5 Ejecutando mutation testing..." -ForegroundColor Yellow

    Push-Location ../tests

    try {
        # Verificar si Stryker está instalado
        $strykerExists = Get-Command dotnet-stryker -ErrorAction SilentlyContinue

        if (-not $strykerExists) {
            Write-Host "⚠️  Stryker no encontrado. Instalando..." -ForegroundColor Yellow
            dotnet tool install -g dotnet-stryker
        }

        # Ejecutar Stryker
        dotnet stryker

        # Copiar último reporte de Stryker
        $latestStryker = Get-ChildItem "StrykerOutput" -Directory | Sort-Object Name -Descending | Select-Object -First 1

        if ($latestStryker) {
            New-Item -ItemType Directory -Path "$reportDir/mutation" -Force | Out-Null
            Copy-Item "$($latestStryker.FullName)/reports/*" "$reportDir/mutation" -Recurse
            Write-Host "✅ Mutation testing completado" -ForegroundColor Green
        } else {
            Write-Host "⚠️  No se encontraron resultados de mutation testing" -ForegroundColor Yellow
        }
    } catch {
        Write-Host "⚠️  Error ejecutando mutation testing: $_" -ForegroundColor Yellow
    } finally {
        Pop-Location
    }
} else {
    Write-Host ""
    Write-Host "⏭️  4/5 Saltando mutation testing (--SkipMutation)" -ForegroundColor Gray
}

# ============================================================================
# 5. SNAPSHOT TESTS
# ============================================================================
Write-Host ""
Write-Host "📸 5/5 Verificando snapshot tests..." -ForegroundColor Yellow

Push-Location ../tests

try {
    # Contar snapshots
    $verifiedSnapshots = (Get-ChildItem "Snapshots/*.verified.txt" -ErrorAction SilentlyContinue).Count
    $receivedSnapshots = (Get-ChildItem "Snapshots/*.received.txt" -ErrorAction SilentlyContinue).Count

    if ($verifiedSnapshots -gt 0) {
        # Copiar snapshots aprobados
        New-Item -ItemType Directory -Path "$reportDir/snapshots" -Force | Out-Null
        Copy-Item "Snapshots/*.verified.txt" "$reportDir/snapshots" -ErrorAction SilentlyContinue

        Write-Host "✅ $verifiedSnapshots snapshots verificados" -ForegroundColor Green

        if ($receivedSnapshots -gt 0) {
            Write-Host "⚠️  $receivedSnapshots snapshots nuevos pendientes de revisión" -ForegroundColor Yellow
        }
    } else {
        Write-Host "⚠️  No se encontraron snapshots verificados" -ForegroundColor Yellow
    }
} catch {
    Write-Host "⚠️  Error procesando snapshots: $_" -ForegroundColor Yellow
} finally {
    Pop-Location
}

# ============================================================================
# RESUMEN
# ============================================================================
Write-Host ""
Write-Host "═══════════════════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host "✅ Generación de reportes completada!" -ForegroundColor Green
Write-Host "═══════════════════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host ""
Write-Host "📁 Reportes guardados en:" -ForegroundColor White
Write-Host "   $reportDir" -ForegroundColor Gray
Write-Host ""
Write-Host "📊 Reportes generados:" -ForegroundColor White

$reportFiles = @(
    @{ Name = "Tests unitarios/integración"; Path = "test-results.html"; Color = "Green" },
    @{ Name = "Cobertura de código"; Path = "coverage-report/index.html"; Color = "Green" },
    @{ Name = "Benchmarks"; Path = "benchmarks/*.html"; Color = if ($SkipBenchmarks) { "Gray" } else { "Green" } },
    @{ Name = "Mutation testing"; Path = "mutation/mutation-report.html"; Color = if ($SkipMutation) { "Gray" } else { "Green" } },
    @{ Name = "Snapshots"; Path = "snapshots/*.verified.txt"; Color = "Green" }
)

foreach ($report in $reportFiles) {
    $fullPath = Join-Path $reportDir $report.Path
    $exists = Test-Path $fullPath
    $status = if ($exists -or ($report.Color -eq "Gray")) { "✅" } else { "❌" }

    Write-Host "   $status $($report.Name)" -ForegroundColor $report.Color
    if ($exists) {
        Write-Host "      → $($report.Path)" -ForegroundColor DarkGray
    }
}

# ============================================================================
# ABRIR REPORTES (OPCIONAL)
# ============================================================================
if ($OpenReports) {
    Write-Host ""
    Write-Host "🌐 Abriendo reportes en navegador..." -ForegroundColor Yellow

    $testResultsHtml = Join-Path $reportDir "test-results.html"
    $coverageHtml = Join-Path $reportDir "coverage-report/index.html"

    if (Test-Path $testResultsHtml) {
        Start-Process $testResultsHtml
    }

    if (Test-Path $coverageHtml) {
        Start-Process $coverageHtml
    }

    if (-not $SkipBenchmarks) {
        $benchmarkHtml = Get-ChildItem "$reportDir/benchmarks/*.html" | Select-Object -First 1
        if ($benchmarkHtml) {
            Start-Process $benchmarkHtml.FullName
        }
    }

    if (-not $SkipMutation) {
        $mutationHtml = Join-Path $reportDir "mutation/mutation-report.html"
        if (Test-Path $mutationHtml) {
            Start-Process $mutationHtml
        }
    }
}

Write-Host ""
Write-Host "💡 Tip: Usa -OpenReports para abrir los reportes automáticamente" -ForegroundColor DarkGray
Write-Host ""

# Crear un índice HTML simple
$indexHtml = @"
<!DOCTYPE html>
<html>
<head>
    <title>Test Reports - piloto-Net - $timestamp</title>
    <style>
        body { font-family: 'Segoe UI', Tahoma, Geneva, Verdana, sans-serif; margin: 40px; background: #f5f5f5; }
        h1 { color: #2c3e50; }
        .report-links { display: grid; grid-template-columns: repeat(auto-fit, minmax(300px, 1fr)); gap: 20px; margin-top: 30px; }
        .report-card { background: white; padding: 20px; border-radius: 8px; box-shadow: 0 2px 4px rgba(0,0,0,0.1); }
        .report-card h2 { color: #3498db; margin-top: 0; }
        .report-card a { color: #2980b9; text-decoration: none; font-weight: 500; }
        .report-card a:hover { text-decoration: underline; }
        .timestamp { color: #7f8c8d; font-size: 0.9em; }
    </style>
</head>
<body>
    <h1>🧪 Test Reports - piloto-Net</h1>
    <p class="timestamp">Generated: $timestamp</p>

    <div class="report-links">
        <div class="report-card">
            <h2>📋 Unit & Integration Tests</h2>
            <p>xUnit test results for all 189 tests</p>
            <a href="test-results.html">View Report →</a>
        </div>

        <div class="report-card">
            <h2>📊 Code Coverage</h2>
            <p>Line and branch coverage analysis</p>
            <a href="coverage-report/index.html">View Report →</a>
        </div>

        <div class="report-card">
            <h2>⚡ Performance Benchmarks</h2>
            <p>BenchmarkDotNet results for pure functions and integration</p>
            <a href="benchmarks/">View Reports →</a>
        </div>

        <div class="report-card">
            <h2>🧬 Mutation Testing</h2>
            <p>Stryker.NET mutation testing results</p>
            <a href="mutation/mutation-report.html">View Report →</a>
        </div>

        <div class="report-card">
            <h2>📸 Snapshot Tests</h2>
            <p>Verified snapshots for API responses</p>
            <a href="snapshots/">View Snapshots →</a>
        </div>
    </div>
</body>
</html>
"@

$indexPath = Join-Path $reportDir "index.html"
$indexHtml | Out-File -FilePath $indexPath -Encoding UTF8

Write-Host "📄 Índice de reportes creado: $indexPath" -ForegroundColor Cyan
