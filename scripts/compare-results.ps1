# scripts/compare-results.ps1
# Script para comparar los resultados de los benchmarks de Node.js y .NET

$ErrorActionPreference = "Stop"

# Rutas a los archivos de resultados
$nodejsPath = Join-Path (Split-Path -Parent -Path $PSScriptRoot) "nodejs-benchmark-results.json"
$dotnetPath = Join-Path (Split-Path -Parent -Path $PSScriptRoot) "dotnet-benchmark-results.json"

# Comprobar que existen los archivos de resultados
if (-not (Test-Path -Path $nodejsPath)) {
    Write-Host "❌ No se encontró el archivo de resultados de Node.js ($nodejsPath)" -ForegroundColor Red
    Write-Host "Ejecuta primero el script benchmark-nodejs.ps1" -ForegroundColor Yellow
    exit 1
}

if (-not (Test-Path -Path $dotnetPath)) {
    Write-Host "❌ No se encontró el archivo de resultados de .NET ($dotnetPath)" -ForegroundColor Red
    Write-Host "Ejecuta primero el script benchmark-dotnet.ps1" -ForegroundColor Yellow
    exit 1
}

# Cargar resultados
$nodeResults = Get-Content -Path $nodejsPath | ConvertFrom-Json
$dotnetResults = Get-Content -Path $dotnetPath | ConvertFrom-Json

# ========== Funciones ==========
function Write-Header($title) {
    Write-Host "`n`n"
    Write-Host ("=" * 80) -ForegroundColor Cyan
    Write-Host (" " + $title.ToUpper() + " ") -ForegroundColor Yellow -BackgroundColor DarkBlue
    Write-Host ("=" * 80) -ForegroundColor Cyan
}

# ========== Comparar resultados ==========
Write-Header "COMPARATIVA DE RENDIMIENTO: NODE.JS VS .NET"

Write-Host "`nFecha de pruebas Node.js: $($nodeResults.Timestamp)"
Write-Host "Fecha de pruebas .NET: $($dotnetResults.Timestamp)`n"

# Comparar pruebas individuales
Write-Host "`n=== Comparación de pruebas individuales ===" -ForegroundColor Magenta

$testTypes = @("Single User", "Light Load", "Medium Load")

foreach ($testType in $testTypes) {
    $nodeTest = $nodeResults.Tests | Where-Object { $_.TestName -eq $testType } | Select-Object -First 1
    $dotnetTest = $dotnetResults.Tests | Where-Object { $_.TestName -eq $testType } | Select-Object -First 1

    if ($nodeTest -and $dotnetTest) {
        Write-Host "`n${testType}:" -ForegroundColor Cyan
        
        # Calcular diferencia porcentual
        $rpsChange = if ($nodeTest.RPS -gt 0) { [math]::Round((($dotnetTest.RPS - $nodeTest.RPS) / $nodeTest.RPS) * 100, 1) } else { 0 }
        $responseTimeChange = if ($nodeTest.AvgResponseTime -gt 0) { [math]::Round((($dotnetTest.AvgResponseTime - $nodeTest.AvgResponseTime) / $nodeTest.AvgResponseTime) * 100, 1) } else { 0 }
        
        # Información de la prueba
        [PSCustomObject]@{
            Métrica = "Implementación"
            "Node.js" = $nodeTest.Name
            ".NET" = $dotnetTest.Name
        } | Format-Table -AutoSize
        
        $rpsComparison = [PSCustomObject]@{
            Métrica = "Solicitudes/segundo"
            "Node.js" = $nodeTest.RPS
            ".NET" = $dotnetTest.RPS
            "Diferencia" = if ($rpsChange -gt 0) { "+$rpsChange%" } else { "$rpsChange%" }
        }
        
        $responseTimeComparison = [PSCustomObject]@{
            Métrica = "Tiempo de respuesta (ms)"
            "Node.js" = $nodeTest.AvgResponseTime
            ".NET" = $dotnetTest.AvgResponseTime
            "Diferencia" = if ($responseTimeChange -gt 0) { "+$responseTimeChange%" } else { "$responseTimeChange%" }
        }
        
        $successRateComparison = [PSCustomObject]@{
            Métrica = "Tasa de éxito"
            "Node.js" = "$($nodeTest.SuccessRate)%"
            ".NET" = "$($dotnetTest.SuccessRate)%"
            "Diferencia" = [math]::Round($dotnetTest.SuccessRate - $nodeTest.SuccessRate, 1)
        }
        
        $resourceComparison = [PSCustomObject]@{
            Métrica = "CPU API Máx."
            "Node.js" = "$($nodeTest.MaxApiCpu)%"
            ".NET" = "$($dotnetTest.MaxApiCpu)%"
            "Diferencia" = [math]::Round($dotnetTest.MaxApiCpu - $nodeTest.MaxApiCpu, 1)
        }
        
        $memComparison = [PSCustomObject]@{
            Métrica = "Memoria API Máx."
            "Node.js" = "$($nodeTest.MaxApiMem)%"
            ".NET" = "$($dotnetTest.MaxApiMem)%"
            "Diferencia" = [math]::Round($dotnetTest.MaxApiMem - $nodeTest.MaxApiMem, 1)
        }
        
        $comparisons = @($rpsComparison, $responseTimeComparison, $successRateComparison, $resourceComparison, $memComparison)
        $comparisons | Format-Table -AutoSize
    }
}

# Comparar límites del sistema
Write-Host "`n=== Límites del sistema ===" -ForegroundColor Magenta

$limitsComparison = [PSCustomObject]@{
    Métrica = "Máx. RPS sostenido"
    "Node.js" = $nodeResults.MaxRPS
    ".NET" = $dotnetResults.MaxRPS
    "Diferencia" = if ($nodeResults.MaxRPS -gt 0) { 
        [math]::Round((($dotnetResults.MaxRPS - $nodeResults.MaxRPS) / $nodeResults.MaxRPS) * 100, 1)
    } else { 0 }
}

$usersComparison = [PSCustomObject]@{
    Métrica = "Máx. usuarios concurrentes"
    "Node.js" = $nodeResults.MaxUsers
    ".NET" = $dotnetResults.MaxUsers
    "Diferencia" = $dotnetResults.MaxUsers - $nodeResults.MaxUsers
}

$avgResponseComparison = [PSCustomObject]@{
    Métrica = "Tiempo de respuesta promedio (ms)"
    "Node.js" = [math]::Round($nodeResults.AvgResponseTime, 2)
    ".NET" = [math]::Round($dotnetResults.AvgResponseTime, 2)
    "Diferencia" = if ($nodeResults.AvgResponseTime -gt 0) { 
        [math]::Round((($dotnetResults.AvgResponseTime - $nodeResults.AvgResponseTime) / $nodeResults.AvgResponseTime) * 100, 1)
    } else { 0 }
}

$limitsTable = @($limitsComparison, $usersComparison, $avgResponseComparison)
$limitsTable | Format-Table -AutoSize

# Conclusión final
Write-Header "CONCLUSIÓN FINAL"

# Determinar qué implementación es mejor en general
$netBetterInRPS = $dotnetResults.MaxRPS -gt $nodeResults.MaxRPS
$netBetterInResponseTime = $dotnetResults.AvgResponseTime -lt $nodeResults.AvgResponseTime
$netBetterInUsers = $dotnetResults.MaxUsers -ge $nodeResults.MaxUsers

$netAdvantageCount = 0
if ($netBetterInRPS) { $netAdvantageCount++ }
if ($netBetterInResponseTime) { $netAdvantageCount++ }
if ($netBetterInUsers) { $netAdvantageCount++ }

$winner = if ($netAdvantageCount -ge 2) { ".NET" } else { "Node.js" }

Write-Host "`n🏆 En términos generales, $winner muestra un mejor rendimiento:" -ForegroundColor Yellow

# Detallar las ventajas específicas
Write-Host "`n✅ Ventajas de .NET:" -ForegroundColor Green
if ($netBetterInRPS) {
    $rpsImprovement = [math]::Round((($dotnetResults.MaxRPS - $nodeResults.MaxRPS) / $nodeResults.MaxRPS) * 100, 1)
    Write-Host "  • $rpsImprovement% más solicitudes por segundo ($($dotnetResults.MaxRPS) vs $($nodeResults.MaxRPS))" -ForegroundColor Green
} 
if ($netBetterInResponseTime) {
    $rtImprovement = [math]::Round((($nodeResults.AvgResponseTime - $dotnetResults.AvgResponseTime) / $nodeResults.AvgResponseTime) * 100, 1)
    Write-Host "  • $rtImprovement% mejor tiempo de respuesta ($($dotnetResults.AvgResponseTime)ms vs $($nodeResults.AvgResponseTime)ms)" -ForegroundColor Green
}
if ($netBetterInUsers) {
    Write-Host "  • Soporta más usuarios concurrentes ($($dotnetResults.MaxUsers) vs $($nodeResults.MaxUsers))" -ForegroundColor Green
}

Write-Host "`n✅ Ventajas de Node.js:" -ForegroundColor Green
if (-not $netBetterInRPS) {
    $rpsImprovement = [math]::Round((($nodeResults.MaxRPS - $dotnetResults.MaxRPS) / $dotnetResults.MaxRPS) * 100, 1)
    Write-Host "  • $rpsImprovement% más solicitudes por segundo ($($nodeResults.MaxRPS) vs $($dotnetResults.MaxRPS))" -ForegroundColor Green
} 
if (-not $netBetterInResponseTime) {
    $rtImprovement = [math]::Round((($dotnetResults.AvgResponseTime - $nodeResults.AvgResponseTime) / $dotnetResults.AvgResponseTime) * 100, 1)
    Write-Host "  • $rtImprovement% mejor tiempo de respuesta ($($nodeResults.AvgResponseTime)ms vs $($dotnetResults.AvgResponseTime)ms)" -ForegroundColor Green
}
if (-not $netBetterInUsers) {
    Write-Host "  • Soporta más usuarios concurrentes ($($nodeResults.MaxUsers) vs $($dotnetResults.MaxUsers))" -ForegroundColor Green
}

Write-Host "`n📊 Resumen:" -ForegroundColor Cyan
Write-Host "  • .NET ganó en $netAdvantageCount de 3 métricas clave" -ForegroundColor Cyan
Write-Host "  • Node.js ganó en $(3 - $netAdvantageCount) de 3 métricas clave" -ForegroundColor Cyan

# Recomendación final
Write-Host "`n🔍 RECOMENDACIÓN:" -ForegroundColor Yellow
if ($winner -eq ".NET") {
    Write-Host "  Basado en las pruebas de rendimiento, la implementación de .NET es recomendada para este caso de uso." -ForegroundColor Yellow
} else {
    Write-Host "  Basado en las pruebas de rendimiento, la implementación de Node.js es recomendada para este caso de uso." -ForegroundColor Yellow
}

Write-Host "`n⚠️ NOTA: Esta comparación está basada solo en métricas de rendimiento. Considera también otros factores como:" -ForegroundColor DarkYellow
Write-Host "  • Facilidad de mantenimiento" -ForegroundColor DarkYellow
Write-Host "  • Disponibilidad de desarrolladores" -ForegroundColor DarkYellow
Write-Host "  • Integración con otros sistemas" -ForegroundColor DarkYellow
Write-Host "  • Requisitos específicos del proyecto" -ForegroundColor DarkYellow

Write-Host "`n🎯 Análisis comparativo completado." -ForegroundColor Green