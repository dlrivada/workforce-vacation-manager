# Project Template Generator with AI Conversation Logging
#
# Creates a complete project structure with:
# - Bilingual documentation (EN/ES)
# - AI conversation logging (Claude Code, ChatGPT, Copilot)
# - Observability setup
# - CI/CD workflows
# - Quality badges
# - Long path support

param(
    [Parameter(Mandatory=$true)]
    [string]$ProjectName,

    [Parameter(Mandatory=$true)]
    [string]$ProjectPath,

    [Parameter(Mandatory=$false)]
    [string]$GitHubUser = "",

    [Parameter(Mandatory=$false)]
    [switch]$EnableLongPaths
)

$ErrorActionPreference = "Stop"

Write-Host "🚀 Initializing Project Template: $ProjectName" -ForegroundColor Cyan
Write-Host ""

# ============================================================================
# STEP 1: Enable Long Path Support (Windows)
# ============================================================================

if ($EnableLongPaths) {
    Write-Host "📏 Enabling Windows Long Path Support..." -ForegroundColor Yellow

    # Check if running as Administrator
    $isAdmin = ([Security.Principal.WindowsPrincipal] [Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsIdentity] 'BUILTIN\Administrators')

    if ($isAdmin) {
        # Enable via Registry (requires admin)
        Set-ItemProperty -Path "HKLM:\SYSTEM\CurrentControlSet\Control\FileSystem" -Name "LongPathsEnabled" -Value 1 -Type DWord
        Write-Host "   ✅ Registry key set (requires restart)" -ForegroundColor Green
    } else {
        Write-Host "   ⚠️  Run as Administrator to enable globally via Registry" -ForegroundColor Yellow
    }

    # Enable for Git (no admin needed)
    git config --global core.longpaths true
    Write-Host "   ✅ Git long paths enabled" -ForegroundColor Green

    Write-Host ""
}

# ============================================================================
# STEP 2: Create Base Directory Structure
# ============================================================================

Write-Host "📁 Creating directory structure..." -ForegroundColor Yellow

$basePath = Join-Path $ProjectPath $ProjectName

# Create main directories
$directories = @(
    # Root
    "$basePath",
    "$basePath\.github\workflows",
    "$basePath\.github\ISSUE_TEMPLATE",
    "$basePath\scripts",
    "$basePath\scripts\ai-capture",

    # Documentation (Bilingual)
    "$basePath\docs\en\architecture",
    "$basePath\docs\en\guides",
    "$basePath\docs\en\benchmarks",
    "$basePath\docs\en\executive",
    "$basePath\docs\en\standards",
    "$basePath\docs\en\observability",
    "$basePath\docs\en\maps",
    "$basePath\docs\en\provenance",

    "$basePath\docs\es\architecture",
    "$basePath\docs\es\guides",
    "$basePath\docs\es\benchmarks",
    "$basePath\docs\es\executive",
    "$basePath\docs\es\standards",
    "$basePath\docs\es\observability",
    "$basePath\docs\es\maps",
    "$basePath\docs\es\provenance",

    # AI Conversations
    "$basePath\docs\ai-conversations\claude-code",
    "$basePath\docs\ai-conversations\chatgpt",
    "$basePath\docs\ai-conversations\copilot",
    "$basePath\docs\ai-conversations\summaries",
    "$basePath\docs\ai-conversations\logs",

    # Observability
    "$basePath\observability\prometheus",
    "$basePath\observability\grafana\dashboards",
    "$basePath\observability\grafana\provisioning\datasources",
    "$basePath\observability\grafana\provisioning\dashboards",
    "$basePath\observability\loki",
    "$basePath\observability\jaeger",

    # Source code (placeholder)
    "$basePath\src",
    "$basePath\tests"
)

foreach ($dir in $directories) {
    if (!(Test-Path $dir)) {
        New-Item -ItemType Directory -Path $dir -Force | Out-Null
        Write-Host "   ✅ $($dir.Replace($basePath, '.'))" -ForegroundColor Green
    }
}

Write-Host ""

# ============================================================================
# STEP 3: Create AI Conversation Capture Scripts
# ============================================================================

Write-Host "🤖 Creating AI conversation capture scripts..." -ForegroundColor Yellow

# --- Claude Code Capture Script ---
$claudeCodeCapture = @'
# AI Conversation Capture - Claude Code (CLI)
#
# Automatically captures Claude Code CLI logs and formats them

param(
    [Parameter(Mandatory=$false)]
    [string]$SessionName = (Get-Date -Format "yyyy-MM-dd-HHmm")
)

$ErrorActionPreference = "Stop"

# Claude Code stores logs in AppData
$claudeLogDir = "$env:APPDATA\Claude Code\logs"
$outputDir = ".\docs\ai-conversations\claude-code"
$outputFile = "$outputDir\$SessionName.md"

if (!(Test-Path $claudeLogDir)) {
    Write-Host "❌ Claude Code logs not found at: $claudeLogDir" -ForegroundColor Red
    Write-Host "   Make sure Claude Code CLI has been run at least once." -ForegroundColor Yellow
    exit 1
}

Write-Host "📝 Capturing Claude Code session: $SessionName" -ForegroundColor Cyan

# Create output directory if needed
if (!(Test-Path $outputDir)) {
    New-Item -ItemType Directory -Path $outputDir -Force | Out-Null
}

# Copy latest log files
$logFiles = Get-ChildItem -Path $claudeLogDir -Filter "*.log" | Sort-Object LastWriteTime -Descending | Select-Object -First 5

if ($logFiles.Count -eq 0) {
    Write-Host "❌ No log files found" -ForegroundColor Red
    exit 1
}

# Create markdown header
$header = @"
# AI Conversation - Claude Code - $SessionName

**Project**: $(Split-Path -Leaf (Get-Location))
**Date**: $(Get-Date -Format "yyyy-MM-dd HH:mm:ss")
**Tool**: Claude Code CLI
**Session ID**: $SessionName

---

## Conversation Log

"@

$header | Out-File -FilePath $outputFile -Encoding UTF8

# Append log contents
foreach ($log in $logFiles) {
    "### Log: $($log.Name)" | Out-File -FilePath $outputFile -Append -Encoding UTF8
    "" | Out-File -FilePath $outputFile -Append -Encoding UTF8
    "```" | Out-File -FilePath $outputFile -Append -Encoding UTF8
    Get-Content $log.FullName | Out-File -FilePath $outputFile -Append -Encoding UTF8
    "```" | Out-File -FilePath $outputFile -Append -Encoding UTF8
    "" | Out-File -FilePath $outputFile -Append -Encoding UTF8
}

Write-Host "✅ Captured to: $outputFile" -ForegroundColor Green
Write-Host ""
Write-Host "Next steps:" -ForegroundColor Yellow
Write-Host "  1. Review and clean up the log file"
Write-Host "  2. Add Key Decisions section manually"
Write-Host "  3. Commit: git add docs/ai-conversations && git commit -m 'docs(ai): add Claude session $SessionName'"
'@

$claudeCodeCapture | Out-File -FilePath "$basePath\scripts\ai-capture\capture-claude-code.ps1" -Encoding UTF8
Write-Host "   ✅ capture-claude-code.ps1" -ForegroundColor Green

# --- ChatGPT Capture Script ---
$chatgptCapture = @'
# AI Conversation Capture - ChatGPT Desktop App
#
# Automatically captures ChatGPT conversations via Windows clipboard

param(
    [Parameter(Mandatory=$false)]
    [string]$SessionName = (Get-Date -Format "yyyy-MM-dd-HHmm"),

    [Parameter(Mandatory=$false)]
    [switch]$FromClipboard
)

$ErrorActionPreference = "Stop"

$outputDir = ".\docs\ai-conversations\chatgpt"
$outputFile = "$outputDir\$SessionName.md"

Write-Host "📝 Capturing ChatGPT session: $SessionName" -ForegroundColor Cyan

# Create output directory if needed
if (!(Test-Path $outputDir)) {
    New-Item -ItemType Directory -Path $outputDir -Force | Out-Null
}

# Create markdown header
$header = @"
# AI Conversation - ChatGPT - $SessionName

**Project**: $(Split-Path -Leaf (Get-Location))
**Date**: $(Get-Date -Format "yyyy-MM-dd HH:mm:ss")
**Tool**: ChatGPT Desktop App
**Session ID**: $SessionName

---

## Instructions for Manual Capture

1. In ChatGPT Desktop App, select all conversation text (Ctrl+A)
2. Copy to clipboard (Ctrl+C)
3. Run this script with -FromClipboard flag

OR

Use ChatGPT's built-in export:
- Click "..." menu → Share → Copy link
- Paste link here for future reference

---

## Conversation Log

"@

$header | Out-File -FilePath $outputFile -Encoding UTF8

if ($FromClipboard) {
    # Get clipboard content
    Add-Type -AssemblyName System.Windows.Forms
    $clipboard = [System.Windows.Forms.Clipboard]::GetText()

    if ([string]::IsNullOrWhiteSpace($clipboard)) {
        Write-Host "❌ Clipboard is empty" -ForegroundColor Red
        exit 1
    }

    # Append clipboard content
    "" | Out-File -FilePath $outputFile -Append -Encoding UTF8
    $clipboard | Out-File -FilePath $outputFile -Append -Encoding UTF8

    Write-Host "✅ Captured from clipboard to: $outputFile" -ForegroundColor Green
} else {
    Write-Host "ℹ️  Template created. Run with -FromClipboard after copying conversation." -ForegroundColor Yellow
}

Write-Host ""
Write-Host "Next steps:" -ForegroundColor Yellow
Write-Host "  1. Copy conversation in ChatGPT (Ctrl+A, Ctrl+C)"
Write-Host "  2. Run: .\scripts\ai-capture\capture-chatgpt.ps1 -FromClipboard"
Write-Host "  3. Review and clean up the file"
Write-Host "  4. Commit: git add docs/ai-conversations && git commit -m 'docs(ai): add ChatGPT session $SessionName'"
'@

$chatgptCapture | Out-File -FilePath "$basePath\scripts\ai-capture\capture-chatgpt.ps1" -Encoding UTF8
Write-Host "   ✅ capture-chatgpt.ps1" -ForegroundColor Green

# --- GitHub Copilot Capture Script ---
$copilotCapture = @'
# AI Conversation Capture - GitHub Copilot Agent Mode
#
# Captures Copilot conversations from VS Code/Visual Studio

param(
    [Parameter(Mandatory=$false)]
    [string]$SessionName = (Get-Date -Format "yyyy-MM-dd-HHmm"),

    [Parameter(Mandatory=$false)]
    [ValidateSet("vscode", "vscode-insiders", "vs2022")]
    [string]$IDE = "vscode"
)

$ErrorActionPreference = "Stop"

$outputDir = ".\docs\ai-conversations\copilot"
$outputFile = "$outputDir\$SessionName.md"

Write-Host "📝 Capturing Copilot session from $IDE : $SessionName" -ForegroundColor Cyan

# Create output directory if needed
if (!(Test-Path $outputDir)) {
    New-Item -ItemType Directory -Path $outputDir -Force | Out-Null
}

# Copilot chat history locations
$copilotPaths = @{
    "vscode" = "$env:APPDATA\Code\User\globalStorage\github.copilot-chat\sessions"
    "vscode-insiders" = "$env:APPDATA\Code - Insiders\User\globalStorage\github.copilot-chat\sessions"
    "vs2022" = "$env:LOCALAPPDATA\Microsoft\VisualStudio\17.0_*\Extensions\*\GitHub.Copilot.VSWindows*\chat-history"
}

$sourcePath = $copilotPaths[$IDE]

# Try to find Copilot chat files
$chatFiles = $null
if (Test-Path $sourcePath -ErrorAction SilentlyContinue) {
    $chatFiles = Get-ChildItem -Path $sourcePath -File -Recurse | Sort-Object LastWriteTime -Descending | Select-Object -First 1
}

# Create markdown header
$header = @"
# AI Conversation - GitHub Copilot - $SessionName

**Project**: $(Split-Path -Leaf (Get-Location))
**Date**: $(Get-Date -Format "yyyy-MM-dd HH:mm:ss")
**Tool**: GitHub Copilot ($IDE)
**Session ID**: $SessionName

---

## Instructions for Manual Capture

GitHub Copilot doesn't expose chat history directly. Options:

### Option 1: VS Code Copilot Chat Extension
1. Open Copilot Chat panel
2. Click "..." → Export Chat
3. Save to this location

### Option 2: Manual Copy
1. Select all text in Copilot Chat
2. Copy (Ctrl+C)
3. Paste below

---

## Conversation Log

"@

$header | Out-File -FilePath $outputFile -Encoding UTF8

if ($chatFiles) {
    # Try to parse chat file (usually JSON)
    try {
        $chatContent = Get-Content $chatFiles.FullName -Raw | ConvertFrom-Json

        "" | Out-File -FilePath $outputFile -Append -Encoding UTF8
        "```json" | Out-File -FilePath $outputFile -Append -Encoding UTF8
        $chatContent | ConvertTo-Json -Depth 10 | Out-File -FilePath $outputFile -Append -Encoding UTF8
        "```" | Out-File -FilePath $outputFile -Append -Encoding UTF8

        Write-Host "✅ Captured from $($chatFiles.FullName) to: $outputFile" -ForegroundColor Green
    } catch {
        Write-Host "⚠️  Found chat file but couldn't parse. Manual capture needed." -ForegroundColor Yellow
    }
} else {
    Write-Host "ℹ️  Template created. Manual capture needed." -ForegroundColor Yellow
}

Write-Host ""
Write-Host "Next steps:" -ForegroundColor Yellow
Write-Host "  1. Export or copy Copilot conversation"
Write-Host "  2. Paste into: $outputFile"
Write-Host "  3. Review and format"
Write-Host "  4. Commit: git add docs/ai-conversations && git commit -m 'docs(ai): add Copilot session $SessionName'"
'@

$copilotCapture | Out-File -FilePath "$basePath\scripts\ai-capture\capture-copilot.ps1" -Encoding UTF8
Write-Host "   ✅ capture-copilot.ps1" -ForegroundColor Green

# --- Daily Capture All Script ---
$dailyCaptureAll = @'
# Daily AI Conversation Capture - All Tools
#
# Runs all capture scripts at once

$ErrorActionPreference = "Stop"

$sessionName = Get-Date -Format "yyyy-MM-dd"

Write-Host "🤖 Daily AI Conversation Capture" -ForegroundColor Cyan
Write-Host "=================================" -ForegroundColor Cyan
Write-Host ""

# Capture Claude Code
Write-Host "1️⃣  Claude Code CLI..." -ForegroundColor Yellow
if (Test-Path ".\scripts\ai-capture\capture-claude-code.ps1") {
    & ".\scripts\ai-capture\capture-claude-code.ps1" -SessionName "$sessionName-claude"
} else {
    Write-Host "   ⚠️  Script not found" -ForegroundColor Yellow
}

Write-Host ""

# Capture ChatGPT
Write-Host "2️⃣  ChatGPT Desktop..." -ForegroundColor Yellow
Write-Host "   ℹ️  Copy ChatGPT conversation to clipboard, then press Enter..." -ForegroundColor Cyan
Read-Host

if (Test-Path ".\scripts\ai-capture\capture-chatgpt.ps1") {
    & ".\scripts\ai-capture\capture-chatgpt.ps1" -SessionName "$sessionName-chatgpt" -FromClipboard
} else {
    Write-Host "   ⚠️  Script not found" -ForegroundColor Yellow
}

Write-Host ""

# Capture Copilot
Write-Host "3️⃣  GitHub Copilot..." -ForegroundColor Yellow
if (Test-Path ".\scripts\ai-capture\capture-copilot.ps1") {
    & ".\scripts\ai-capture\capture-copilot.ps1" -SessionName "$sessionName-copilot"
} else {
    Write-Host "   ⚠️  Script not found" -ForegroundColor Yellow
}

Write-Host ""
Write-Host "✅ Daily capture complete!" -ForegroundColor Green
Write-Host ""
Write-Host "Review captured files in: .\docs\ai-conversations\" -ForegroundColor Cyan
Write-Host ""
Write-Host "To commit:" -ForegroundColor Yellow
Write-Host "  git add docs/ai-conversations"
Write-Host "  git commit -m 'docs(ai): daily conversation capture $sessionName'"
Write-Host "  git push"
'@

$dailyCaptureAll | Out-File -FilePath "$basePath\scripts\ai-capture\daily-capture-all.ps1" -Encoding UTF8
Write-Host "   ✅ daily-capture-all.ps1" -ForegroundColor Green

Write-Host ""

# ============================================================================
# STEP 4: Create AI Conversation Templates and README
# ============================================================================

Write-Host "📝 Creating AI conversation templates..." -ForegroundColor Yellow

$aiConversationTemplate = @'
# AI Conversation - [AI Name] - [Session Name]

**Project**: [Project Name]
**Session**: [Session Number]
**Date**: YYYY-MM-DD HH:MM
**Duration**: ~X hours
**AI Tool**: [Claude Code | ChatGPT | GitHub Copilot]
**Topics**: [List of topics covered]

---

## Context / Initial Request

[Your initial question or request to the AI]

---

## Conversation

### User:
[Your message]

### AI:
[AI response]

[... repeat ...]

---

## Key Decisions Made

1. **Decision 1**: [Description]
   - **Rationale**: [Why this decision was made]
   - **Alternatives considered**: [Other options]
   - **Impact**: [What this affects]

2. **Decision 2**: [Description]

---

## Code Generated / Modified

### Files Created
- `path/to/new/file1.ext` - [Purpose]
- `path/to/new/file2.ext` - [Purpose]

### Files Modified
- `path/to/existing/file1.ext` - [What changed]
  ```diff
  - old code
  + new code
  ```

---

## Action Items

- [ ] Action item 1
- [ ] Action item 2
- [ ] Action item 3

---

## Follow-up Questions

1. Question 1 for next session
2. Question 2 for next session

---

## Next Session Topics

- Topic 1
- Topic 2

---

## Metadata

**Git Commit**: [Link to commit after pushing]
**Related Docs**:
- [Link to architecture doc]
- [Link to related conversation]

**Tags**: #architecture #backend #frontend #database #api #testing
'@

$aiConversationTemplate | Out-File -FilePath "$basePath\docs\ai-conversations\TEMPLATE.md" -Encoding UTF8
Write-Host "   ✅ TEMPLATE.md" -ForegroundColor Green

$aiConversationReadme = @"
# AI Conversation Logs

This directory contains **complete transcriptions** of all AI-assisted development sessions for this project, demonstrating **clean-room development** and full **provenance tracking**.

## 📋 Purpose

- **Transparency**: Every AI interaction is documented
- **Provenance**: Full development history with reasoning
- **Learning**: Shows thought process and architectural decisions
- **Compliance**: Proves originality of code (clean-room development)

## 📁 Structure

``````
ai-conversations/
├── claude-code/      # Claude Code CLI sessions (architecture, backend)
├── chatgpt/          # ChatGPT Desktop App sessions (design, documentation)
├── copilot/          # GitHub Copilot Agent sessions (code implementation)
├── summaries/        # Weekly/monthly summaries of decisions
├── logs/             # Raw logs (automated captures)
├── TEMPLATE.md       # Template for manual conversations
└── README.md         # This file
``````

## 🤖 AI Tools Used

| Tool | Usage | Capture Method |
|------|-------|---------------|
| **Claude Code CLI** | Architecture, backend logic, complex problems | Automated log capture |
| **ChatGPT Desktop** | UI/UX design, documentation, brainstorming | Manual clipboard capture |
| **GitHub Copilot** | Code completion, refactoring, unit tests | Manual export from IDE |

## 📝 How to Capture Conversations

### Automated (Recommended)

Run daily capture script:
``````powershell
.\scripts\ai-capture\daily-capture-all.ps1
``````

### Manual Per Tool

#### Claude Code
``````powershell
.\scripts\ai-capture\capture-claude-code.ps1 -SessionName "architecture-setup"
``````

#### ChatGPT
1. Copy conversation in ChatGPT (Ctrl+A, Ctrl+C)
2. Run:
``````powershell
.\scripts\ai-capture\capture-chatgpt.ps1 -SessionName "ui-design" -FromClipboard
``````

#### GitHub Copilot
``````powershell
.\scripts\ai-capture\capture-copilot.ps1 -SessionName "api-implementation" -IDE vscode
``````

## 📖 How to Read

### By Date
Sessions are named `YYYY-MM-DD-topic.md` or `YYYY-MM-DD-HHmm.md`

### By Topic
Use `grep` or IDE search:
``````bash
# Find all architecture discussions
grep -r "architecture" docs/ai-conversations/

# Find specific decision
grep -r "database selection" docs/ai-conversations/
``````

### By Summary
Weekly summaries provide high-level overview:
- `summaries/week-01-summary.md`
- `summaries/week-02-summary.md`

## 📊 Key Conversations Index

| Date | AI | Topic | Key Decision | Link |
|------|-----|-------|-------------|------|
| 2025-10-14 | Claude | Initial architecture | Chose .NET + React | [Link](./claude-code/2025-10-14-architecture.md) |
| 2025-10-15 | ChatGPT | Frontend design | Component structure | [Link](./chatgpt/2025-10-15-ui-design.md) |

*(Update this table as conversations are added)*

## ✅ Verification & Compliance

All conversations are:
- ✅ **Timestamped** in Git commits
- ✅ **Cross-referenced** with code changes
- ✅ **Summarized** in weekly reports
- ✅ **Tagged** for easy search
- ✅ **Committed** with descriptive messages

### Git Commit Convention

``````bash
git commit -m "docs(ai): add [AI tool] session [topic]

- [Key decision 1]
- [Key decision 2]
- [Files affected]"
``````

### Example Git Log

``````bash
git log --all --grep="docs(ai)" --oneline
``````

## 🔒 Privacy & Confidentiality

- ⚠️ **Do NOT commit** conversations containing:
  - Passwords, API keys, secrets
  - Proprietary company information (if working for a client)
  - Personal identifiable information (PII)

- ✅ **Safe to commit**:
  - Technical discussions
  - Architecture decisions
  - Code snippets (if original)
  - Design rationale

## 📈 Statistics

- **Total Sessions**: [Update this]
- **Total Tokens Used**: [If tracking]
- **Primary AI**: Claude Code (60%), ChatGPT (30%), Copilot (10%)
- **Most Discussed Topics**: Architecture, Backend, Database

## 🚀 Next Steps

After each session:
1. Run capture script
2. Review and clean up captured text
3. Add "Key Decisions" section manually
4. Update index table above
5. Commit with descriptive message
6. Weekly: Create summary in `summaries/`

---

**Last Updated**: $(Get-Date -Format "yyyy-MM-dd")
**Maintained By**: Project Owner
"@

$aiConversationReadme | Out-File -FilePath "$basePath\docs\ai-conversations\README.md" -Encoding UTF8
Write-Host "   ✅ README.md" -ForegroundColor Green

Write-Host ""

# ============================================================================
# STEP 5: Create Root Files (.gitignore, .gitattributes, README, LICENSE)
# ============================================================================

Write-Host "📄 Creating root configuration files..." -ForegroundColor Yellow

# .gitignore
$gitignore = @'
# Build outputs
dist/
build/
*.js
*.js.map
!*.config.js

# Dependencies
node_modules/
**/node_modules/

# .NET
bin/
obj/
**/bin/
**/obj/
*.user
*.suo
*.userosscache
*.sln.docstates

# Test coverage
coverage/
coveragereport-local/
.nyc_output/
TestResults/
test-report/
**/TestResults/
**/test-report/
**/lcov-report/

# Environment variables
.env
.env.local
.env.*.local
*.env

# IDE
.vscode/
.vs/
.idea/
*.swp
*.swo
*~

# OS
.DS_Store
Thumbs.db
desktop.ini

# Logs
*.log
npm-debug.log*
yarn-debug.log*
yarn-error.log*

# AI Conversations - Raw Logs (keep formatted .md files)
docs/ai-conversations/logs/*.log
docs/ai-conversations/**/*.tmp

# Temporary files
*.tmp
*.temp
.backup/

# Docker
docker-compose.override.yml
'@

$gitignore | Out-File -FilePath "$basePath\.gitignore" -Encoding UTF8
Write-Host "   ✅ .gitignore" -ForegroundColor Green

# .gitattributes
$gitattributes = @'
# Language Statistics Configuration
# Exclude frontend assets, configuration files, and infrastructure from language statistics

# Templates - Exclude from statistics
*.pug linguist-vendored=true
*.ejs linguist-vendored=true
*.hbs linguist-vendored=true
*.handlebars linguist-vendored=true

# Frontend assets - Exclude from statistics
*.html linguist-vendored=true
*.css linguist-vendored=true
*.scss linguist-vendored=true
*.sass linguist-vendored=true
*.less linguist-vendored=true

# API specifications and configuration files
*.json linguist-vendored=true
*.yaml linguist-vendored=true
*.yml linguist-vendored=true
*.xml linguist-vendored=true

# Build output directories
**/coveragereport-local/** linguist-generated=true
**/lcov-report/** linguist-generated=true

# Docker files - Infrastructure
Dockerfile* linguist-vendored=true
docker-compose*.yml linguist-vendored=true
docker-compose*.yaml linguist-vendored=true
.dockerignore linguist-vendored=true

# Helper scripts
scripts/update_dashboards.py linguist-vendored=true

# Frontend directories (if applicable)
**/front/** linguist-vendored=true

# Observability
observability/** linguist-vendored=true

# Line endings
* text=auto
*.sh text eol=lf
*.ps1 text eol=crlf
'@

$gitattributes | Out-File -FilePath "$basePath\.gitattributes" -Encoding UTF8
Write-Host "   ✅ .gitattributes" -ForegroundColor Green

# Main README.md
$readmeContent = @"
# $ProjectName

[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](https://opensource.org/licenses/MIT)
[![Private Repository](https://img.shields.io/badge/Repository-Private-red)]($( if ($GitHubUser) { "https://github.com/$GitHubUser/$ProjectName" } else { "#" } ))
[![Conventional Commits](https://img.shields.io/badge/Conventional%20Commits-1.0.0-yellow.svg)](https://conventionalcommits.org)
[![Windows](https://img.shields.io/badge/Windows-Required-0078D6?logo=windows&logoColor=white)](#requirements)
[![Docker](https://img.shields.io/badge/Docker-Linux%20Containers-2496ED?logo=docker&logoColor=white)](https://docs.docker.com/)

**[Project tagline - one sentence description]**

---

## 📋 Overview

[Brief description of the project, the problem it solves, and why it exists]

### Key Features

- ✅ Feature 1
- ✅ Feature 2
- ✅ Feature 3

### Problem Category

This project demonstrates solutions for: **[General problem category]**

[Brief explanation of the general problem and real-world applications]

---

## 🏗️ Architecture

[High-level architecture overview]

**See**: [Architecture Documentation](./docs/en/architecture/OVERVIEW.md)

---

## 🚀 Getting Started

### Requirements

#### System Requirements
- **Operating System**: Windows 10/11 (required for PowerShell scripts)
- **Docker Desktop**: For running containers
- **PowerShell**: 5.1+ or PowerShell Core 7+
- **Git**: For cloning the repository
- **.NET SDK**: [Version] (if applicable)
- **Node.js**: [Version] (if applicable)

#### Why Windows?
This project includes PowerShell scripts for:
- Benchmarking
- Load testing
- Data management
- Coverage reporting

**Alternative**: Linux/macOS with PowerShell Core 7+

### Quick Start

``````bash
# Clone repository
git clone $( if ($GitHubUser) { "https://github.com/$GitHubUser/$ProjectName.git" } else { "[REPO_URL]" } )
cd $ProjectName

# [Add specific setup steps]

# Start services
docker-compose up -d

# Run tests
[test command]
``````

**Full Guide**: [Deployment Guide](./docs/en/guides/DEPLOYMENT.md)

---

## 📚 Documentation

### English
- [Executive Summary](./docs/en/executive/EXECUTIVE_SUMMARY.md) - High-level overview for decision makers
- [Architecture Overview](./docs/en/architecture/OVERVIEW.md) - Complete system architecture
- [Deployment Guide](./docs/en/guides/DEPLOYMENT.md) - Setup and deployment instructions
- [Testing Guide](./docs/en/guides/TESTING.md) - Running tests and quality checks

**Full Documentation Map**: [Documentation Map](./docs/en/maps/DOCUMENTATION_MAP.md)

### Español
- [Resumen Ejecutivo](./docs/es/executive/RESUMEN_EJECUTIVO.md)
- [Arquitectura General](./docs/es/architecture/OVERVIEW.md)
- [Guía de Despliegue](./docs/es/guides/DEPLOYMENT.md)
- [Guía de Pruebas](./docs/es/guides/TESTING.md)

**Mapa Completo**: [Mapa de Documentación](./docs/es/maps/MAPA_DOCUMENTACION.md)

---

## 🤖 AI-Assisted Development

This project was developed with AI assistance (Claude, ChatGPT, GitHub Copilot). All conversations are documented for transparency and provenance tracking.

**See**: [AI Conversation Logs](./docs/ai-conversations/README.md)

---

## 🧪 Testing & Quality

[Test coverage badges]

**Run tests**:
``````bash
# [Test commands]
``````

**See**: [Testing Guide](./docs/en/guides/TESTING.md)

---

## 📊 Observability

[Observability stack description]

**Dashboards**: http://localhost:3002 (Grafana)

**See**: [Observability Guide](./docs/en/observability/overview.md)

---

## 📈 Performance

[Performance highlights]

**See**: [Performance Results](./docs/en/benchmarks/PERFORMANCE_RESULTS.md)

---

## 🤝 Contributing

This is a **private repository** for educational and portfolio purposes. Collaborators have **read-only access**.

- **Owner**: Sole contributor
- **Collaborators**: Read-only access for review and learning
- **Pull Requests**: Not accepted

---

## 📄 License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

---

## 📞 Contact

- **GitHub**: $( if ($GitHubUser) { "[@$GitHubUser](https://github.com/$GitHubUser)" } else { "[Your GitHub]" } )
- **LinkedIn**: [Your LinkedIn]
- **Email**: [Your Email]

---

**Last Updated**: $(Get-Date -Format "yyyy-MM-dd")
"@

$readmeContent | Out-File -FilePath "$basePath\README.md" -Encoding UTF8
Write-Host "   ✅ README.md" -ForegroundColor Green

# LICENSE (MIT)
$license = @"
MIT License

Copyright (c) $(Get-Date -Format "yyyy") [Your Name]

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
"@

$license | Out-File -FilePath "$basePath\LICENSE" -Encoding UTF8
Write-Host "   ✅ LICENSE" -ForegroundColor Green

Write-Host ""

# ============================================================================
# CONTINUE IN NEXT PART...
# ============================================================================

Write-Host "⏭️  Part 1 complete. Continuing with documentation structure..." -ForegroundColor Cyan
Write-Host ""
