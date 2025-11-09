# Script para renumerar ADRs en orden cronológico correcto (33 ADRs)
# Ejecutar desde: docs/en/adr/ o docs/es/adr/

$mapping = @{
    # Infraestructura (Septiembre 2024)
    "001-docker-deployment.md" = @{new="001-docker-deployment.md"; date="2024-09-10"}
    "002-observability-stack.md" = @{new="002-observability-stack.md"; date="2024-09-15"}
    "003-api-contract-design.md" = @{new="003-api-contract-design.md"; date="2024-09-20"}
    "004-3-tier-monolithic-architecture.md" = @{new="004-3-tier-monolithic-architecture.md"; date="2024-09-25"}

    # Core Patterns (Septiembre-Octubre 2024)
    "005-use-pessimistic-locking.md" = @{new="005-use-pessimistic-locking.md"; date="2024-10-01"}
    "006-implement-idempotency-pattern.md" = @{new="006-implement-idempotency-pattern.md"; date="2024-10-05"}
    "007-two-phase-commit-for-weeks.md" = @{new="007-two-phase-commit-for-weeks.md"; date="2024-10-10"}
    "008-complete-audit-trail.md" = @{new="008-complete-audit-trail.md"; date="2024-10-15"}

    # Pilot-0 Baseline (Septiembre 2024)
    "019-mongodb-for-pilot0.md" = @{new="009-mongodb-for-pilot0.md"; date="2024-09-01"}
    "020-nodejs-platform-pilot0.md" = @{new="010-nodejs-platform-pilot0.md"; date="2024-09-01"}
    "021-express-framework-nodejs.md" = @{new="011-express-framework-nodejs.md"; date="2024-09-05"}

    # Pilot-NodeJs Modernization (Noviembre-Diciembre 2024)
    "030-split-mysql-for-nodejs.md" = @{new="012-split-mysql-for-nodejs.md"; date="2024-11-10"}
    "032-split-typeorm-for-nodejs.md" = @{new="013-split-typeorm-for-nodejs.md"; date="2024-12-05"}
    "028-react-frontend-shared.md" = @{new="014-react-frontend-shared.md"; date="2024-11-25"}
    "012-jest-testing-framework.md" = @{new="015-jest-testing-framework.md"; date="2024-12-01"}
    "027-testing-strategy-all-pilots.md" = @{new="016-testing-strategy-all-pilots.md"; date="2024-11-20"}

    # Pilot-.NET Advanced (Enero 2025)
    "022-dotnet10-csharp13-platform.md" = @{new="017-dotnet10-csharp13-platform.md"; date="2025-01-05"}
    "031-split-postgresql-for-dotnet.md" = @{new="018-split-postgresql-for-dotnet.md"; date="2025-01-08"}
    "024-minimal-apis-dotnet.md" = @{new="019-minimal-apis-dotnet.md"; date="2025-01-08"}
    "033-split-dapper-for-dotnet.md" = @{new="020-split-dapper-for-dotnet.md"; date="2025-01-12"}
    "023-xunit-testing-framework-dotnet.md" = @{new="021-xunit-testing-framework-dotnet.md"; date="2025-01-15"}
    "025-http-files-api-testing.md" = @{new="022-http-files-api-testing.md"; date="2025-01-20"}
    "015-adopt-cqrs-pattern.md" = @{new="023-adopt-cqrs-pattern.md"; date="2025-01-22"}
    "026-decorator-pattern-cross-cutting.md" = @{new="024-decorator-pattern-cross-cutting.md"; date="2025-01-25"}
    "029-blazor-wasm-dotnet.md" = @{new="025-blazor-wasm-dotnet.md"; date="2025-01-25"}
    "016-scrutor-decorator-pattern.md" = @{new="026-scrutor-decorator-pattern.md"; date="2025-01-28"}
    "017-fscheck-property-based-testing.md" = @{new="027-fscheck-property-based-testing.md"; date="2025-01-30"}
    "018-stryker-mutation-testing.md" = @{new="028-stryker-mutation-testing.md"; date="2025-02-01"}

    # HTTP/3 Support (Enero 2025)
    "013-http3-support-dotnet.md" = @{new="029-http3-support-dotnet.md"; date="2025-01-10"}

    # LanguageExt Functional Programming (Febrero 2025)
    "014-adopt-languageext-functional-programming.md" = @{new="030-adopt-languageext-functional-programming.md"; date="2025-02-05"}

    # Superseded ADRs (moved to end for reference)
    "009-database-selection.md" = @{new="031-database-selection.md"; date="2024-11-10"}
    "010-orm-vs-micro-orm.md" = @{new="032-orm-vs-micro-orm.md"; date="2024-11-15"}

    # TypeScript for Node.js (Noviembre 2024)
    "011-typescript-nodejs-pilot.md" = @{new="033-typescript-nodejs-pilot.md"; date="2024-11-08"}
}

Write-Host "=============================================" -ForegroundColor Cyan
Write-Host "  ADR Renumbering Script (33 ADRs total)" -ForegroundColor Green
Write-Host "=============================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "This script will renumber $($mapping.Count) ADRs in chronological order" -ForegroundColor Yellow
Write-Host ""
Write-Host "Plan de renumeración:" -ForegroundColor Cyan
$mapping.GetEnumerator() | Sort-Object {$_.Value.new} | ForEach-Object {
    $oldNum = $_.Key -replace '-.*$', ''
    $newNum = $_.Value.new -replace '-.*$', ''
    Write-Host "  $($_.Key.PadRight(50)) -> $($_.Value.new.PadRight(50)) (Date: $($_.Value.date))" -ForegroundColor White
}

Write-Host ""
Write-Host "To execute this renumbering:" -ForegroundColor Yellow
Write-Host "1. Run this script from docs/en/adr/ directory" -ForegroundColor White
Write-Host "2. Verify all files are renamed correctly" -ForegroundColor White
Write-Host "3. Run from docs/es/adr/ directory for Spanish versions" -ForegroundColor White
Write-Host "4. Update cross-references in all ADRs" -ForegroundColor White
Write-Host "5. Update README.md files" -ForegroundColor White

# Uncomment to actually perform the renaming:
# foreach ($oldName in $mapping.Keys) {
#     $newName = $mapping[$oldName].new
#     if (Test-Path $oldName) {
#         Rename-Item -Path $oldName -NewName $newName -Force
#         Write-Host "Renamed: $oldName -> $newName" -ForegroundColor Green
#     } else {
#         Write-Host "File not found: $oldName" -ForegroundColor Red
#     }
# }
