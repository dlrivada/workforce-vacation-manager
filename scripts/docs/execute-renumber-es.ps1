# ADR Renumbering Execution Script
# This script performs the actual file renaming in chronological order

Write-Host "=============================================" -ForegroundColor Cyan
Write-Host "  Executing ADR Renumbering (33 files)" -ForegroundColor Green
Write-Host "=============================================" -ForegroundColor Cyan
Write-Host ""

# Step 1: Create temporary directory
$tempDir = "temp_renumber"
if (Test-Path $tempDir) {
    Remove-Item -Path $tempDir -Recurse -Force
}
New-Item -ItemType Directory -Path $tempDir | Out-Null
Write-Host "Created temporary directory: $tempDir" -ForegroundColor Yellow

# Step 2: Define mapping
$mapping = @{
    "001-docker-deployment.md" = "001-docker-deployment.md"
    "002-observability-stack.md" = "002-observability-stack.md"
    "003-api-contract-design.md" = "003-api-contract-design.md"
    "004-3-tier-monolithic-architecture.md" = "004-3-tier-monolithic-architecture.md"
    "005-use-pessimistic-locking.md" = "005-use-pessimistic-locking.md"
    "006-implement-idempotency-pattern.md" = "006-implement-idempotency-pattern.md"
    "007-two-phase-commit-for-weeks.md" = "007-two-phase-commit-for-weeks.md"
    "008-complete-audit-trail.md" = "008-complete-audit-trail.md"
    "019-mongodb-for-pilot0.md" = "009-mongodb-for-pilot0.md"
    "020-nodejs-platform-pilot0.md" = "010-nodejs-platform-pilot0.md"
    "021-express-framework-nodejs.md" = "011-express-framework-nodejs.md"
    "030-split-mysql-for-nodejs.md" = "012-split-mysql-for-nodejs.md"
    "032-split-typeorm-for-nodejs.md" = "013-split-typeorm-for-nodejs.md"
    "028-react-frontend-shared.md" = "014-react-frontend-shared.md"
    "012-jest-testing-framework.md" = "015-jest-testing-framework.md"
    "027-testing-strategy-all-pilots.md" = "016-testing-strategy-all-pilots.md"
    "022-dotnet10-csharp13-platform.md" = "017-dotnet10-csharp13-platform.md"
    "031-split-postgresql-for-dotnet.md" = "018-split-postgresql-for-dotnet.md"
    "024-minimal-apis-dotnet.md" = "019-minimal-apis-dotnet.md"
    "033-split-dapper-for-dotnet.md" = "020-split-dapper-for-dotnet.md"
    "023-xunit-testing-framework-dotnet.md" = "021-xunit-testing-framework-dotnet.md"
    "025-http-files-api-testing.md" = "022-http-files-api-testing.md"
    "015-adopt-cqrs-pattern.md" = "023-adopt-cqrs-pattern.md"
    "026-decorator-pattern-cross-cutting.md" = "024-decorator-pattern-cross-cutting.md"
    "029-blazor-wasm-dotnet.md" = "025-blazor-wasm-dotnet.md"
    "016-scrutor-decorator-pattern.md" = "026-scrutor-decorator-pattern.md"
    "017-fscheck-property-based-testing.md" = "027-fscheck-property-based-testing.md"
    "018-stryker-mutation-testing.md" = "028-stryker-mutation-testing.md"
    "013-http3-support-dotnet.md" = "029-http3-support-dotnet.md"
    "014-adopt-languageext-functional-programming.md" = "030-adopt-languageext-functional-programming.md"
    "009-database-selection.md" = "031-database-selection.md"
    "010-orm-vs-micro-orm.md" = "032-orm-vs-micro-orm.md"
    "011-typescript-nodejs-pilot.md" = "033-typescript-nodejs-pilot.md"
}

# Step 3: Copy all files to temp directory with new names
Write-Host ""
Write-Host "Copying files to temporary directory with new names..." -ForegroundColor Yellow
$successCount = 0
$errorCount = 0

foreach ($oldName in $mapping.Keys) {
    $newName = $mapping[$oldName]

    if (Test-Path $oldName) {
        $tempPath = Join-Path $tempDir $newName
        Copy-Item -Path $oldName -Destination $tempPath -Force
        Write-Host "  $oldName -> $newName" -ForegroundColor White
        $successCount++
    } else {
        Write-Host "  [ERROR] File not found: $oldName" -ForegroundColor Red
        $errorCount++
    }
}

Write-Host ""
Write-Host "Copied $successCount files successfully" -ForegroundColor Green
if ($errorCount -gt 0) {
    Write-Host "Failed to find $errorCount files" -ForegroundColor Red
}

# Step 4: Delete original files
Write-Host ""
Write-Host "Deleting original files..." -ForegroundColor Yellow
foreach ($oldName in $mapping.Keys) {
    if (Test-Path $oldName) {
        Remove-Item -Path $oldName -Force
        Write-Host "  Deleted: $oldName" -ForegroundColor Gray
    }
}

# Step 5: Move files from temp to current directory
Write-Host ""
Write-Host "Moving renamed files to current directory..." -ForegroundColor Yellow
Get-ChildItem -Path $tempDir -Filter "*.md" | ForEach-Object {
    Move-Item -Path $_.FullName -Destination . -Force
    Write-Host "  Moved: $($_.Name)" -ForegroundColor White
}

# Step 6: Clean up temp directory
Remove-Item -Path $tempDir -Recurse -Force
Write-Host ""
Write-Host "Temporary directory cleaned up" -ForegroundColor Yellow

# Step 7: Verify final state
Write-Host ""
Write-Host "=============================================" -ForegroundColor Cyan
Write-Host "  Verification" -ForegroundColor Green
Write-Host "=============================================" -ForegroundColor Cyan

$finalFiles = Get-ChildItem -Filter "*.md" | Where-Object { $_.Name -match '^\d{3}-.*\.md$' } | Sort-Object Name
Write-Host ""
Write-Host "Final ADR files (should be 001-033):" -ForegroundColor Yellow
$finalFiles | ForEach-Object {
    Write-Host "  $($_.Name)" -ForegroundColor White
}

Write-Host ""
Write-Host "=============================================" -ForegroundColor Cyan
Write-Host "  Renumbering Complete!" -ForegroundColor Green
Write-Host "=============================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Next steps:" -ForegroundColor Yellow
Write-Host "1. Run this script from docs/es/adr/ for Spanish versions" -ForegroundColor White
Write-Host "2. Update cross-references in all 33 ADRs" -ForegroundColor White
Write-Host "3. Update README.md files in both EN and ES" -ForegroundColor White
