# EN: Generate self-signed certificate for HTTP/3 development/testing
# EN: This certificate is NOT for production use
# ES: Generar certificado auto-firmado para desarrollo/testing de HTTP/3
# ES: Este certificado NO es para uso en producción

$certPassword = "YourSecurePassword123"
$certPath = "./https"
$certFile = "$certPath/aspnetapp.pfx"

# EN: Create directory if it doesn't exist
# ES: Crear directorio si no existe
if (-not (Test-Path $certPath)) {
    New-Item -ItemType Directory -Path $certPath | Out-Null
    Write-Host "✅ Created directory: $certPath" -ForegroundColor Green
}

# EN: Check if certificate already exists
# ES: Verificar si el certificado ya existe
if (Test-Path $certFile) {
    Write-Host "⚠️  Certificate already exists at: $certFile" -ForegroundColor Yellow
    $response = Read-Host "Do you want to regenerate it? (y/N)"
    if ($response -ne "y" -and $response -ne "Y") {
        Write-Host "❌ Cancelled" -ForegroundColor Red
        exit 0
    }
    Remove-Item $certFile -Force
}

Write-Host "🔐 Generating self-signed certificate..." -ForegroundColor Cyan

# EN: Generate self-signed certificate using .NET dev-certs tool
# ES: Generar certificado auto-firmado usando herramienta dev-certs de .NET
try {
    # EN: Clean existing dev certs
    # ES: Limpiar certificados de desarrollo existentes
    dotnet dev-certs https --clean | Out-Null

    # EN: Create new dev cert
    # ES: Crear nuevo certificado de desarrollo
    dotnet dev-certs https -ep $certFile -p $certPassword --trust

    if ($LASTEXITCODE -eq 0) {
        Write-Host "✅ Certificate generated successfully!" -ForegroundColor Green
        Write-Host ""
        Write-Host "📋 Certificate details:" -ForegroundColor Cyan
        Write-Host "   Path: $certFile"
        Write-Host "   Password: $certPassword"
        Write-Host ""
        Write-Host "🚀 To use this certificate with Docker:" -ForegroundColor Cyan
        Write-Host "   1. Update docker-compose.yml to mount the certificate"
        Write-Host "   2. Set environment variables:"
        Write-Host "      ASPNETCORE_Kestrel__Certificates__Default__Path=/https/aspnetapp.pfx"
        Write-Host "      ASPNETCORE_Kestrel__Certificates__Default__Password=$certPassword"
        Write-Host ""
        Write-Host "✅ HTTP/3 will be enabled when certificate is available" -ForegroundColor Green
    } else {
        Write-Host "❌ Failed to generate certificate" -ForegroundColor Red
        exit 1
    }
} catch {
    Write-Host "❌ Error: $_" -ForegroundColor Red
    exit 1
}
