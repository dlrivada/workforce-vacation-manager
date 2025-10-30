# Generate Coverage Report
# Ejecuta tests con cobertura y genera reporte HTML

param(
    [switch]$Open = $false,  # Abrir el reporte en el navegador
    [switch]$Clean = $false  # Limpiar reportes anteriores
)

Write-Host "Generando reporte de cobertura para piloto-Net..." -ForegroundColor Cyan

# Cambiar al directorio de tests
$testsDir = Split-Path -Parent $PSScriptRoot
Push-Location $testsDir

try {
    # Limpiar si se solicitó
    if ($Clean) {
        Write-Host "Limpiando reportes anteriores..." -ForegroundColor Yellow
        Remove-Item -Path "TestResults" -Recurse -Force -ErrorAction SilentlyContinue
        Remove-Item -Path "coverage-report" -Recurse -Force -ErrorAction SilentlyContinue
    }

    # Ejecutar tests con cobertura
    Write-Host "`nEjecutando tests con cobertura..." -ForegroundColor Green
    dotnet test --collect:"XPlat Code Coverage" --logger "console;verbosity=minimal"

    if ($LASTEXITCODE -ne 0) {
        Write-Host "`nERROR: Algunos tests fallaron" -ForegroundColor Red
        exit 1
    }

    # Verificar que existen archivos de cobertura
    $coverageFiles = Get-ChildItem -Path "TestResults\*\coverage.cobertura.xml" -Recurse
    if ($coverageFiles.Count -eq 0) {
        Write-Host "`nERROR: No se encontraron archivos de cobertura" -ForegroundColor Red
        exit 1
    }

    Write-Host "`nEncontrados $($coverageFiles.Count) archivos de cobertura" -ForegroundColor Green

    # Generar reporte HTML
    Write-Host "`nGenerando reporte HTML..." -ForegroundColor Green
    reportgenerator `
        -reports:"TestResults\*\coverage.cobertura.xml" `
        -targetdir:"coverage-report" `
        -reporttypes:"Html;TextSummary;Badges"

    if ($LASTEXITCODE -ne 0) {
        Write-Host "`nERROR: Falló la generación del reporte" -ForegroundColor Red
        exit 1
    }

    # Mostrar resumen
    Write-Host "`n==== RESUMEN DE COBERTURA ====" -ForegroundColor Cyan
    Get-Content "coverage-report\Summary.txt" | Select-String -Pattern "Line coverage|Branch coverage|Method coverage|Total tests" -Context 0,0

    $indexPath = Resolve-Path "coverage-report\index.html"
    Write-Host "`nReporte generado exitosamente:" -ForegroundColor Green
    Write-Host "  $indexPath" -ForegroundColor White

    # Abrir en navegador si se solicitó
    if ($Open) {
        Write-Host "`nAbriendo reporte en navegador..." -ForegroundColor Cyan
        Start-Process $indexPath
    }
    else {
        Write-Host "`nPara abrir el reporte ejecuta:" -ForegroundColor Yellow
        Write-Host "  Start-Process '$indexPath'" -ForegroundColor White
        Write-Host "O usa: .\generate-coverage-report.ps1 -Open" -ForegroundColor Gray
    }

    Write-Host "`n✓ Completado exitosamente" -ForegroundColor Green

} catch {
    Write-Host "`nERROR: $_" -ForegroundColor Red
    exit 1
} finally {
    Pop-Location
}
