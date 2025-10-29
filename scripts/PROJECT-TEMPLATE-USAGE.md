# Project Template Generator - Usage Guide

Last Updated: 2025-10-13

## Quick Start

Create a new project with all best practices from vacations-pilot:

```powershell
# Navigate to where you want to create the new project
cd D:\Proyectos

# Run the template generator
.\Vacaciones\vacations-pilot\scripts\NEW-PROJECT.ps1 `
    -ProjectName "my-awesome-project" `
    -GitHubUser "your-github-username"
```

## What Gets Created

### 1. Directory Structure

```
my-awesome-project/
├── .github/
│   ├── workflows/              # CI/CD workflows
│   │   └── markdownlint.yml
│   └── dependabot.yml          # Dependency updates
├── docs/
│   ├── en/                     # English documentation
│   │   ├── architecture/
│   │   ├── guides/
│   │   ├── benchmarks/
│   │   ├── executive/
│   │   ├── standards/
│   │   ├── observability/
│   │   ├── maps/
│   │   └── provenance/
│   ├── es/                     # Spanish documentation (mirror)
│   │   └── [same structure]
│   └── ai-conversations/       # AI session logs
│       ├── claude-code/
│       ├── chatgpt/
│       ├── copilot/
│       ├── summaries/
│       ├── logs/
│       ├── TEMPLATE.md
│       └── README.md
├── scripts/
│   └── ai-capture/             # AI conversation capture scripts
│       ├── capture-claude-code.ps1
│       ├── capture-chatgpt.ps1
│       ├── capture-copilot.ps1
│       └── daily-capture-all.ps1
├── observability/              # Monitoring stack
│   ├── prometheus/
│   ├── grafana/
│   ├── loki/
│   └── jaeger/
├── src/                        # Your source code
├── tests/                      # Your tests
├── .gitignore
├── .gitattributes
├── CLAUDE.md                   # AI collaboration guide
├── README.md
├── LICENSE (MIT)
└── docker-compose.observability.yml
```

### 2. Features Included

✅ **Bilingual Documentation** (EN/ES)

- Complete parallel structure
- Documentation maps with cross-references
- Executive summaries, architecture, guides

✅ **AI Conversation Logging**

- Automated capture for Claude Code CLI
- Clipboard capture for ChatGPT
- IDE capture for GitHub Copilot
- Daily batch capture script
- Templates and README

✅ **Observability Stack**

- Prometheus (metrics)
- Grafana (dashboards)
- Loki + Promtail (logs)
- Jaeger (distributed tracing)
- Ready-to-use docker-compose

✅ **Quality Tools**

- Dependabot (npm, nuget, github-actions)
- markdownlint workflow
- Conventional commits badge
- MIT license

✅ **Windows Long Path Support**

- Registry key (if admin)
- Git config (always)

## Parameters

### Required

- **`-ProjectName`**: Name of the project (letters, numbers, hyphens, underscores only)

### Optional

- **`-ProjectPath`**: Where to create the project (default: `D:\Proyectos`)
- **`-GitHubUser`**: Your GitHub username (for badges and links)
- **`-EnableLongPaths`**: Enable Windows long path support (default: `$true`)

## Usage Examples

### Basic Usage (Minimal)

```powershell
.\scripts\NEW-PROJECT.ps1 -ProjectName "my-project"
```

### Full Usage (Recommended)

```powershell
.\scripts\NEW-PROJECT.ps1 `
    -ProjectName "vacation-manager" `
    -ProjectPath "D:\Projects" `
    -GitHubUser "johndoe" `
    -EnableLongPaths
```

### Different Location

```powershell
.\scripts\NEW-PROJECT.ps1 `
    -ProjectName "api-gateway" `
    -ProjectPath "C:\Users\John\Dev"
```

### Without Long Path Support

```powershell
.\scripts\NEW-PROJECT.ps1 `
    -ProjectName "simple-app" `
    -EnableLongPaths:$false
```

## After Creation

The script will show you a comprehensive guide with next steps:

### 1. Customize Project Files

- Edit `README.md` (add project description)
- Edit `CLAUDE.md` (add project-specific AI rules)
- Update documentation maps

### 2. Set Up GitHub Remote

```bash
git remote add origin https://github.com/your-username/project-name.git
git push -u origin main
```

### 3. Start AI Conversation Logging

```powershell
# Daily capture all AIs
.\scripts\ai-capture\daily-capture-all.ps1

# Or capture individually
.\scripts\ai-capture\capture-claude-code.ps1
.\scripts\ai-capture\capture-chatgpt.ps1 -FromClipboard
.\scripts\ai-capture\capture-copilot.ps1
```

### 4. Start Observability Stack

```bash
docker-compose -f docker-compose.observability.yml up -d
```

Access dashboards:

- **Grafana**: <http://localhost:3002> (admin/admin)
- **Prometheus**: <http://localhost:9090>
- **Jaeger**: <http://localhost:16686>

### 5. Start Coding with AI

Use Claude Code CLI, ChatGPT, or Copilot. Conversations are captured automatically.

## AI Capture Scripts

### Claude Code CLI (Automated)

```powershell
.\scripts\ai-capture\capture-claude-code.ps1 -SessionName "architecture-setup"
```

- Reads logs from `%APPDATA%\Claude Code\logs`
- Creates markdown in `docs/ai-conversations/claude-code/`
- Fully automated

### ChatGPT Desktop (Clipboard)

```powershell
# Step 1: Copy conversation in ChatGPT (Ctrl+A, Ctrl+C)
# Step 2: Run script
.\scripts\ai-capture\capture-chatgpt.ps1 -SessionName "ui-design" -FromClipboard
```

- Gets text from Windows clipboard
- Creates markdown in `docs/ai-conversations/chatgpt/`
- Semi-automated

### GitHub Copilot (IDE)

```powershell
.\scripts\ai-capture\capture-copilot.ps1 -SessionName "api-impl" -IDE vscode
```

- Attempts to find chat history files
- Creates markdown in `docs/ai-conversations/copilot/`
- Fallback to manual capture

### Daily Batch Capture

```powershell
.\scripts\ai-capture\daily-capture-all.ps1
```

- Runs all three capture scripts
- Uses today's date as session name
- Prompts for ChatGPT clipboard when ready

## Troubleshooting

### "Dependabot couldn't find a Dockerfile"

If you add Dockerfiles later, update `.github/dependabot.yml`:

```yaml
  - package-ecosystem: "docker"
    directory: "/path/to/dockerfile"
    schedule:
      interval: "weekly"
```

### Long Path Issues

If you get "path too long" errors:

1. **Run PowerShell as Administrator**
2. **Set Registry key**:

   ```powershell
   Set-ItemProperty -Path "HKLM:\SYSTEM\CurrentControlSet\Control\FileSystem" -Name "LongPathsEnabled" -Value 1 -Type DWord
   ```

3. **Restart computer**
4. **Verify Git config**:

   ```bash
   git config --global core.longpaths true
   ```

### Claude Code Logs Not Found

Ensure Claude Code CLI has been run at least once. Logs location:

```
%APPDATA%\Claude Code\logs
```

Example: `C:\Users\YourName\AppData\Roaming\Claude Code\logs`

### ChatGPT Clipboard Empty

Make sure to:

1. Select all conversation (Ctrl+A) in ChatGPT
2. Copy to clipboard (Ctrl+C)
3. **Then** run the script with `-FromClipboard`

## Customization

### Change Observability Ports

Edit `docker-compose.observability.yml`:

```yaml
services:
  grafana:
    ports:
      - "3003:3000"  # Change from 3002 to 3003
```

### Add More Documentation Sections

Create new folders under `docs/en/` and `docs/es/`, then update documentation maps.

### Disable AI Logging

Delete `scripts/ai-capture/` folder and `docs/ai-conversations/` folder.

## Integration with Existing Projects

To add these features to an existing project:

```powershell
# 1. Run template generator in temporary location
.\scripts\NEW-PROJECT.ps1 -ProjectName "temp-template" -ProjectPath "C:\Temp"

# 2. Copy desired folders to your project
Copy-Item "C:\Temp\temp-template\scripts\ai-capture" -Destination ".\scripts\" -Recurse
Copy-Item "C:\Temp\temp-template\docs\ai-conversations" -Destination ".\docs\" -Recurse
Copy-Item "C:\Temp\temp-template\observability" -Destination ".\" -Recurse

# 3. Merge configuration files
# - .gitignore
# - .gitattributes
# - docker-compose.observability.yml
# - CLAUDE.md

# 4. Clean up
Remove-Item "C:\Temp\temp-template" -Recurse -Force
```

## File Locations Reference

| Component | Location |
|-----------|----------|
| Main script | `scripts/NEW-PROJECT.ps1` |
| Part 1 | `scripts/create-new-project-template.ps1` |
| Part 2 | `scripts/create-new-project-template-part2.ps1` |
| AI capture scripts | `scripts/ai-capture/*.ps1` |
| Documentation maps | `docs/{en,es}/maps/*.md` |
| Observability config | `observability/` + `docker-compose.observability.yml` |

## Best Practices

### AI Conversation Logging

1. **Capture daily**: Run `daily-capture-all.ps1` at end of day
2. **Review before commit**: Remove sensitive info, clean up formatting
3. **Add Key Decisions**: Manually add important decisions section
4. **Update index**: Update `docs/ai-conversations/README.md` table
5. **Use conventional commits**: `docs(ai): add Claude session architecture-setup`

### Bilingual Documentation

1. **Maintain parity**: Update both EN and ES versions
2. **Use relative links**: `../architecture/OVERVIEW.md` not absolute paths
3. **Update maps**: Keep documentation maps synchronized
4. **Same structure**: Mirror folder structure exactly

### Observability

1. **Start with project**: `docker-compose -f docker-compose.observability.yml up -d`
2. **Configure datasources**: Add your service endpoints to `observability/prometheus/prometheus.yml`
3. **Create dashboards**: Add Grafana dashboards to `observability/grafana/dashboards/`
4. **Export metrics**: Ensure your app exposes `/metrics` endpoint

## Support

For issues with the template generator itself:

- Check this guide first
- Review script output for errors
- Verify prerequisites (PowerShell 5.1+, Git)

For project-specific issues:

- See your project's documentation
- Check `docs/ai-conversations/` for context

---

**Generated by**: vacations-pilot project template generator
**Last Updated**: 2025-10-13
**Version**: 1.0
