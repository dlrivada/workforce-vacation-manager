# NEW PROJECT TEMPLATE GENERATOR
# Creates a complete project template with all best practices

param(
    [Parameter(Mandatory=$true)]
    [string]$ProjectName,

    [Parameter(Mandatory=$false)]
    [string]$ProjectPath = "D:\Proyectos",

    [Parameter(Mandatory=$false)]
    [string]$GitHubUser = "",

    [Parameter(Mandatory=$false)]
    [switch]$EnableLongPaths = $true
)

$ErrorActionPreference = "Stop"

# Banner
Write-Host ""
Write-Host "╔═══════════════════════════════════════════════════════════╗" -ForegroundColor Cyan
Write-Host "║                                                           ║" -ForegroundColor Cyan
Write-Host "║        PROJECT TEMPLATE GENERATOR                         ║" -ForegroundColor Cyan
Write-Host "║                                                           ║" -ForegroundColor Cyan
Write-Host "║  Creates a complete project structure with:              ║" -ForegroundColor Cyan
Write-Host "║  ✅ Bilingual documentation (EN/ES)                       ║" -ForegroundColor Cyan
Write-Host "║  ✅ AI conversation logging                               ║" -ForegroundColor Cyan
Write-Host "║  ✅ Observability stack                                   ║" -ForegroundColor Cyan
Write-Host "║  ✅ CI/CD workflows                                       ║" -ForegroundColor Cyan
Write-Host "║  ✅ Quality badges                                        ║" -ForegroundColor Cyan
Write-Host "║  ✅ Long path support                                     ║" -ForegroundColor Cyan
Write-Host "║                                                           ║" -ForegroundColor Cyan
Write-Host "╚═══════════════════════════════════════════════════════════╝" -ForegroundColor Cyan
Write-Host ""

# Validate project name
if ($ProjectName -notmatch '^[a-zA-Z0-9-_]+$') {
    Write-Host "❌ Invalid project name. Use only letters, numbers, hyphens, and underscores." -ForegroundColor Red
    exit 1
}

# Check if project already exists
$fullPath = Join-Path $ProjectPath $ProjectName
if (Test-Path $fullPath) {
    Write-Host "❌ Project already exists at: $fullPath" -ForegroundColor Red
    $overwrite = Read-Host "Overwrite? (yes/no)"
    if ($overwrite -ne "yes") {
        Write-Host "Aborted." -ForegroundColor Yellow
        exit 0
    }
    Remove-Item -Path $fullPath -Recurse -Force
}

Write-Host "📦 Project Name: $ProjectName" -ForegroundColor White
Write-Host "📁 Project Path: $fullPath" -ForegroundColor White
if ($GitHubUser) {
    Write-Host "👤 GitHub User: $GitHubUser" -ForegroundColor White
}
Write-Host "📏 Long Paths: $($EnableLongPaths ? 'Enabled' : 'Disabled')" -ForegroundColor White
Write-Host ""

# Confirm
$confirm = Read-Host "Proceed? (yes/no)"
if ($confirm -ne "yes") {
    Write-Host "Aborted." -ForegroundColor Yellow
    exit 0
}

Write-Host ""
Write-Host "🚀 Starting project generation..." -ForegroundColor Cyan
Write-Host ""

# Get script directory
$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path

# Run Part 1
Write-Host "═══════════════════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host "PART 1: Base Structure & AI Capture Scripts" -ForegroundColor Cyan
Write-Host "═══════════════════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host ""

$part1Script = Join-Path $scriptDir "create-new-project-template.ps1"
if (!(Test-Path $part1Script)) {
    Write-Host "❌ Part 1 script not found: $part1Script" -ForegroundColor Red
    exit 1
}

& $part1Script -ProjectName $ProjectName -ProjectPath $ProjectPath -GitHubUser $GitHubUser -EnableLongPaths:$EnableLongPaths

Write-Host ""

# Run Part 2
Write-Host "═══════════════════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host "PART 2: Documentation, Observability & CI/CD" -ForegroundColor Cyan
Write-Host "═══════════════════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host ""

$part2Script = Join-Path $scriptDir "create-new-project-template-part2.ps1"
if (!(Test-Path $part2Script)) {
    Write-Host "❌ Part 2 script not found: $part2Script" -ForegroundColor Red
    exit 1
}

& $part2Script -BasePath $fullPath

Write-Host ""
Write-Host "═══════════════════════════════════════════════════════════" -ForegroundColor Green
Write-Host "✅ PROJECT TEMPLATE CREATED SUCCESSFULLY!" -ForegroundColor Green
Write-Host "═══════════════════════════════════════════════════════════" -ForegroundColor Green
Write-Host ""

# Summary
Write-Host "📊 Summary:" -ForegroundColor Cyan
Write-Host ""
Write-Host "📂 Project Location:" -ForegroundColor White
Write-Host "   $fullPath" -ForegroundColor Yellow
Write-Host ""
Write-Host "📚 Documentation:" -ForegroundColor White
Write-Host "   EN: $fullPath\docs\en\" -ForegroundColor Yellow
Write-Host "   ES: $fullPath\docs\es\" -ForegroundColor Yellow
Write-Host "   AI Conversations: $fullPath\docs\ai-conversations\" -ForegroundColor Yellow
Write-Host ""
Write-Host "🤖 AI Capture Scripts:" -ForegroundColor White
Write-Host "   $fullPath\scripts\ai-capture\" -ForegroundColor Yellow
Write-Host ""
Write-Host "📊 Observability:" -ForegroundColor White
Write-Host "   $fullPath\observability\" -ForegroundColor Yellow
Write-Host "   docker-compose.observability.yml" -ForegroundColor Yellow
Write-Host ""
Write-Host "⚙️  CI/CD:" -ForegroundColor White
Write-Host "   $fullPath\.github\workflows\" -ForegroundColor Yellow
Write-Host ""

# Quick Start Guide
Write-Host "═══════════════════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host "QUICK START GUIDE" -ForegroundColor Cyan
Write-Host "═══════════════════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host ""

Write-Host "1️⃣  Navigate to project:" -ForegroundColor White
Write-Host "   cd `"$fullPath`"" -ForegroundColor Yellow
Write-Host ""

Write-Host "2️⃣  Customize project files:" -ForegroundColor White
Write-Host "   - Edit README.md (add project description)" -ForegroundColor Gray
Write-Host "   - Edit CLAUDE.md (add project-specific AI rules)" -ForegroundColor Gray
Write-Host "   - Update documentation maps" -ForegroundColor Gray
Write-Host ""

Write-Host "3️⃣  Set up GitHub remote:" -ForegroundColor White
if ($GitHubUser) {
    Write-Host "   git remote add origin https://github.com/$GitHubUser/$ProjectName.git" -ForegroundColor Yellow
    Write-Host "   git push -u origin main" -ForegroundColor Yellow
} else {
    Write-Host "   git remote add origin <your-repo-url>" -ForegroundColor Yellow
    Write-Host "   git push -u origin main" -ForegroundColor Yellow
}
Write-Host ""

Write-Host "4️⃣  Start AI conversation logging:" -ForegroundColor White
Write-Host "   .\scripts\ai-capture\daily-capture-all.ps1" -ForegroundColor Yellow
Write-Host ""
Write-Host "   Or capture individually:" -ForegroundColor Gray
Write-Host "   .\scripts\ai-capture\capture-claude-code.ps1" -ForegroundColor Gray
Write-Host "   .\scripts\ai-capture\capture-chatgpt.ps1 -FromClipboard" -ForegroundColor Gray
Write-Host "   .\scripts\ai-capture\capture-copilot.ps1" -ForegroundColor Gray
Write-Host ""

Write-Host "5️⃣  Start observability stack:" -ForegroundColor White
Write-Host "   docker-compose -f docker-compose.observability.yml up -d" -ForegroundColor Yellow
Write-Host ""
Write-Host "   Access dashboards:" -ForegroundColor Gray
Write-Host "   - Grafana:    http://localhost:3002 (admin/admin)" -ForegroundColor Gray
Write-Host "   - Prometheus: http://localhost:9090" -ForegroundColor Gray
Write-Host "   - Jaeger:     http://localhost:16686" -ForegroundColor Gray
Write-Host ""

Write-Host "6️⃣  Start coding with AI!" -ForegroundColor White
Write-Host "   - Use Claude Code CLI, ChatGPT, or Copilot" -ForegroundColor Gray
Write-Host "   - Capture conversations automatically" -ForegroundColor Gray
Write-Host "   - Commit with conventional commits format" -ForegroundColor Gray
Write-Host ""

Write-Host "═══════════════════════════════════════════════════════════" -ForegroundColor Green
Write-Host ""
Write-Host "📖 Full documentation: docs\en\README.md" -ForegroundColor Cyan
Write-Host ""
Write-Host "🎉 Happy coding! May your AI conversations be well-documented!" -ForegroundColor Green
Write-Host ""

# Open project folder
$openFolder = Read-Host "Open project folder in Explorer? (yes/no)"
if ($openFolder -eq "yes") {
    explorer $fullPath
}
