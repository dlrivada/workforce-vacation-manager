# Project Template Enhancements - Proposed Additions

**Date**: 2025-10-13
**Purpose**: Document all best practices from vacations-pilot to export to project template

## Overview

Este documento lista todas las buenas prácticas identificadas en el proyecto vacations-pilot que se deben añadir al template de nuevos proyectos.

---

## ✅ Already Implemented

1. **Bilingual Documentation** (EN/ES parallel structure)
2. **AI Conversation Logging** (automated scripts)
3. **Observability Stack** (Prometheus, Grafana, Loki, Jaeger)
4. **CI/CD Workflows** (Dependabot, markdownlint)
5. **Git Long Path Support** (Registry + Git config)
6. **Basic CLAUDE.md** (minimal version)
7. **.gitignore** (comprehensive)
8. **.gitattributes** (language statistics control)
9. **MIT License**
10. **Documentation Maps** (EN/ES cross-referenced)

---

## 🚀 Proposed Additions

### 1. Enhanced CLAUDE.md

**What**: Comprehensive AI collaboration guide based on vacations-pilot/CLAUDE.md

**Why**:

- Provides clear rules for AI (Claude, ChatGPT, Copilot)
- Documents testing requirements
- Establishes coding conventions
- Defines documentation structure

**Implementation**:

```powershell
# In create-new-project-template-part2.ps1
# Replace current $claudeMd with enhanced version including:
- Testing requirements (unit, integration, coverage)
- API documentation standards (OpenAPI, .http files)
- Code quality tools (ESLint, Prettier)
- Troubleshooting common issues
- Workflow guidelines (add feature, debug, refactor)
```

**Sections to include**:

- Objetivo
- Principios clave
- Estructura de documentación
- Linting de documentación
- Reglas de programación y arquitectura
- Testing y calidad
- Documentación de API
- Observabilidad y monitoreo
- Flujo de trabajo con IA
- Troubleshooting común
- Mantenimiento

**Compatible with**: Claude Code, ChatGPT, GitHub Copilot (same file for all)

---

### 2. Testing Configuration Files

**What**: Pre-configured testing setup for multiple frameworks

#### A) Jest Configuration (Node.js/TypeScript)

**File**: `jest.config.js` (template)

```javascript
export default {
  preset: 'ts-jest',
  testEnvironment: 'node',
  roots: ['<rootDir>/src', '<rootDir>/tests'],
  testMatch: ['**/__tests__/**/*.ts', '**/?(*.)+(spec|test).ts'],
  transform: {
    '^.+\\.ts$': 'ts-jest',
  },
  collectCoverageFrom: [
    'src/**/*.ts',
    '!src/**/*.d.ts',
    '!src/index.ts', // Entry point
    '!src/**/index.ts', // Barrel files
  ],
  coverageThreshold: {
    global: {
      branches: 80,
      functions: 80,
      lines: 80,
      statements: 80,
    },
  },
  coverageReporters: ['text', 'lcov', 'html'],
  verbose: true,
  forceExit: true,
  detectOpenHandles: true,
};
```

**File**: `package.json` (testing scripts)

```json
{
  "scripts": {
    "test": "jest",
    "test:unit": "jest --testPathIgnorePatterns=tests/integration",
    "test:integration": "jest --testPathPattern=tests/integration",
    "test:watch": "jest --watch",
    "test:coverage": "jest --coverage"
  },
  "devDependencies": {
    "@types/jest": "^29.5.12",
    "@types/supertest": "^6.0.2",
    "jest": "^29.7.0",
    "supertest": "^7.0.0",
    "ts-jest": "^29.2.5",
    "cross-env": "^7.0.3"
  }
}
```

#### B) xUnit Configuration (.NET/C#)

**File**: `tests/Tests.csproj` (template)

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
    <IsPackable>false</IsPackable>
    <Nullable>enable</Nullable>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="xunit" Version="2.9.0" />
    <PackageReference Include="xunit.runner.visualstudio" Version="2.8.2" />
    <PackageReference Include="coverlet.collector" Version="6.0.2" />
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.11.1" />
  </ItemGroup>

  <ItemGroup>
    <ProjectReference Include="../src/YourProject.csproj" />
  </ItemGroup>
</Project>
```

**File**: `Directory.Build.props` (coverage configuration)

```xml
<Project>
  <PropertyGroup>
    <CollectCoverage>true</CollectCoverage>
    <CoverletOutputFormat>cobertura,lcov</CoverletOutputFormat>
    <CoverletOutput>./TestResults/</CoverletOutput>
    <ExcludeByFile>**/Program.cs,**/Startup.cs</ExcludeByFile>
    <ExcludeByAttribute>GeneratedCodeAttribute,CompilerGeneratedAttribute</ExcludeByAttribute>
  </PropertyGroup>
</Project>
```

#### C) Artillery Configuration (Load Testing)

**File**: `tests/artillery/stress-test.yml` (template)

```yaml
config:
  target: "http://localhost:8080"
  phases:
    - duration: 60
      arrivalRate: 10
      name: "Warm up"
    - duration: 120
      arrivalRate: 50
      name: "Sustained load"
    - duration: 60
      arrivalRate: 100
      name: "Peak load"
  plugins:
    expect: {}
  processor: "./helpers.js"

scenarios:
  - name: "Health Check"
    flow:
      - get:
          url: "/health"
          expect:
            - statusCode: 200

  - name: "API Endpoint Test"
    weight: 70
    flow:
      - post:
          url: "/api/endpoint"
          json:
            key: "value"
          expect:
            - statusCode: [200, 201]
            - contentType: json
```

**Scripts**:

```powershell
# scripts/test-api.ps1 (template)
# scripts/run-load-tests.ps1 (template)
```

---

### 3. API Documentation Files

#### A) OpenAPI Specification

**File**: `api-specification.json` (template)

```json
{
  "openapi": "3.0.3",
  "info": {
    "title": "Your API",
    "description": "API description",
    "version": "1.0.0",
    "contact": {
      "name": "Your Name",
      "email": "your@email.com"
    },
    "license": {
      "name": "MIT",
      "url": "https://opensource.org/licenses/MIT"
    }
  },
  "servers": [
    {
      "url": "http://localhost:8080",
      "description": "Development server"
    }
  ],
  "paths": {
    "/health": {
      "get": {
        "summary": "Health check endpoint",
        "operationId": "getHealth",
        "tags": ["System"],
        "responses": {
          "200": {
            "description": "API is healthy",
            "content": {
              "application/json": {
                "schema": {
                  "type": "object",
                  "properties": {
                    "status": { "type": "string", "example": "ok" }
                  }
                }
              }
            }
          }
        }
      }
    }
  },
  "components": {
    "schemas": {},
    "responses": {},
    "parameters": {},
    "examples": {},
    "securitySchemes": {}
  }
}
```

#### B) HTTP Request File

**File**: `api-requests.http` (template)

```http
### Variables
@baseUrl = http://localhost:8080
@contentType = application/json

### Health Check
GET {{baseUrl}}/health

### Example POST request
# @name createResource
POST {{baseUrl}}/api/resource
Content-Type: {{contentType}}

{
  "name": "Example",
  "description": "Example resource"
}

### Example GET request using previous response
# Use {{createResource.response.body.id}} if needed
GET {{baseUrl}}/api/resource/123

### Example PUT request
PUT {{baseUrl}}/api/resource/123
Content-Type: {{contentType}}

{
  "name": "Updated Example",
  "description": "Updated resource"
}

### Example DELETE request
DELETE {{baseUrl}}/api/resource/123
```

**Documentation**:

- Create `docs/en/guides/API_DOCUMENTATION.md`
- Create `docs/es/guides/DOCUMENTACION_API.md`

---

### 4. Code Quality Tools Configuration

#### A) ESLint Configuration (Node.js/TypeScript)

**File**: `eslint.config.js` (template)

```javascript
import js from '@eslint/js';
import typescript from '@typescript-eslint/eslint-plugin';
import typescriptParser from '@typescript-eslint/parser';
import prettier from 'eslint-plugin-prettier';
import security from 'eslint-plugin-security';
import noSecrets from 'eslint-plugin-no-secrets';

export default [
  js.configs.recommended,
  {
    files: ['**/*.ts', '**/*.tsx'],
    languageOptions: {
      parser: typescriptParser,
      parserOptions: {
        ecmaVersion: 'latest',
        sourceType: 'module',
      },
    },
    plugins: {
      '@typescript-eslint': typescript,
      prettier: prettier,
      security: security,
      'no-secrets': noSecrets,
    },
    rules: {
      ...typescript.configs.recommended.rules,
      ...prettier.configs.recommended.rules,
      'no-secrets/no-secrets': 'error',
      'security/detect-object-injection': 'warn',
      'security/detect-non-literal-regexp': 'warn',
      'no-console': 'warn',
      '@typescript-eslint/no-unused-vars': [
        'error',
        { argsIgnorePattern: '^_' },
      ],
    },
  },
  {
    ignores: [
      'node_modules/**',
      'dist/**',
      'build/**',
      'coverage/**',
      '*.config.js',
    ],
  },
];
```

**File**: `package.json` (lint scripts)

```json
{
  "scripts": {
    "lint": "eslint . --ext .ts,.js",
    "lint:fix": "npm run lint -- --fix",
    "format": "prettier --write .",
    "format:check": "prettier --check ."
  },
  "devDependencies": {
    "@typescript-eslint/eslint-plugin": "^8.10.0",
    "@typescript-eslint/parser": "^8.10.0",
    "eslint": "^9.13.0",
    "eslint-config-prettier": "^9.1.0",
    "eslint-plugin-prettier": "^5.2.1",
    "eslint-plugin-security": "^3.0.1",
    "eslint-plugin-no-secrets": "^0.8.9",
    "prettier": "^3.3.3"
  }
}
```

#### B) Prettier Configuration

**File**: `.prettierrc` (template)

```json
{
  "semi": true,
  "trailingComma": "es5",
  "singleQuote": true,
  "printWidth": 80,
  "tabWidth": 2,
  "useTabs": false,
  "arrowParens": "avoid",
  "endOfLine": "lf"
}
```

**File**: `.prettierignore`

```
node_modules
dist
build
coverage
*.min.js
package-lock.json
pnpm-lock.yaml
```

#### C) markdownlint Configuration

**File**: `.markdownlint.json` (template)

```json
{
  "default": true,
  "MD001": true,
  "MD003": { "style": "atx" },
  "MD004": { "style": "dash" },
  "MD007": { "indent": 2 },
  "MD013": false,
  "MD024": { "siblings_only": true },
  "MD025": true,
  "MD026": { "punctuation": ".,;:" },
  "MD029": { "style": "ordered" },
  "MD031": true,
  "MD032": true,
  "MD033": { "allowed_elements": ["br", "details", "summary"] },
  "MD034": false,
  "MD041": false
}
```

#### D) EditorConfig (optional but recommended)

**File**: `.editorconfig` (template)

```ini
root = true

[*]
charset = utf-8
end_of_line = lf
indent_style = space
indent_size = 2
insert_final_newline = true
trim_trailing_whitespace = true

[*.md]
trim_trailing_whitespace = false
max_line_length = off

[*.{yml,yaml}]
indent_size = 2

[*.{cs,csproj}]
indent_size = 4

[Makefile]
indent_style = tab
```

---

### 5. Enhanced README with Badges

**What**: Add comprehensive badge section to README template

**Sections**:

1. **Tech Stack Badges**
   - Languages (Node.js, TypeScript, .NET, C#, etc.)
   - Frameworks (Express, React, ASP.NET Core, etc.)
   - Databases (MySQL, PostgreSQL, MongoDB, Redis, etc.)

2. **Observability Badges**
   - OpenTelemetry, Prometheus, Grafana, Loki, Jaeger

3. **DevOps / CI / Security Badges**
   - Docker, CodeQL, SBOM, Dependabot

4. **Quality / Governance Badges**
   - CodeFactor
   - Test status (xUnit, Jest, Artillery)
   - Coverage badges
   - ESLint, Prettier
   - Conventional Commits
   - License (MIT)
   - Repository status (Private/Public)

**Example**:

```markdown
[![Node.js](https://img.shields.io/badge/Node.js-20.x-339933?logo=node.js&logoColor=white)](https://nodejs.org/)
[![TypeScript](https://img.shields.io/badge/TypeScript-5.x-3178C6?logo=typescript&logoColor=white)](https://www.typescriptlang.org/)
[![ESLint](https://img.shields.io/badge/Lint-ESLint-4B32C3?logo=eslint&logoColor=white)](https://eslint.org/)
[![Prettier](https://img.shields.io/badge/Format-Prettier-F7B93E?logo=prettier&logoColor=000)](https://prettier.io/)
[![Conventional Commits](https://img.shields.io/badge/Conventional%20Commits-1.0.0-FE5196)](https://www.conventionalcommits.org/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](./LICENSE)
```

---

### 6. Testing Documentation

**What**: Comprehensive testing guide

**Files to create**:

- `docs/en/guides/TESTING.md`
- `docs/es/guides/TESTING.md`

**Sections**:

1. Testing Philosophy
   - What to test (business logic)
   - What NOT to test (boilerplate, configuration)
2. Unit Tests
   - Framework setup
   - Writing tests
   - Running tests
   - Coverage requirements
3. Integration Tests
   - Database setup
   - API tests
   - End-to-end tests
4. Load Tests
   - Artillery setup
   - Scenarios
   - Performance metrics
5. Test Scripts
   - PowerShell automation
   - CI/CD integration

---

### 7. API Documentation Guide

**What**: Guide for maintaining API documentation

**Files to create**:

- `docs/en/guides/API_DOCUMENTATION.md`
- `docs/es/guides/DOCUMENTACION_API.md`

**Sections**:

1. OpenAPI Specification
   - Structure
   - How to update
   - Validation
2. HTTP Request Files
   - Format
   - Variables
   - Request chaining
3. Swagger UI
   - Auto-generation
   - Customization
4. Keeping in Sync
   - Code ↔ Spec ↔ .http
   - Checklist for new endpoints

---

### 8. Code Quality Guide

**What**: Guide for maintaining code quality

**Files to create**:

- `docs/en/standards/CODE_QUALITY.md`
- `docs/es/standards/CALIDAD_CODIGO.md`

**Sections**:

1. Linting (ESLint)
2. Formatting (Prettier)
3. Security Scanning (eslint-plugin-security, no-secrets)
4. Code Reviews
5. Pre-commit Hooks (optional)
6. CI/CD Quality Gates

---

### 9. Conventional Commits Guide

**What**: Enforce conventional commits

**Files to add**:

- `.github/workflows/conventional-commits.yml` (CI check)
- `docs/en/standards/COMMIT_CONVENTIONS.md`
- `docs/es/standards/CONVENCIONES_COMMITS.md`

**Workflow** (optional):

```yaml
name: Conventional Commits

on:
  pull_request:
    types: [opened, edited, synchronize]

jobs:
  check:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v4
      - uses: wagoid/commitlint-github-action@v5
```

---

### 10. CodeFactor Integration

**What**: Instructions for connecting CodeFactor

**File**: `docs/en/guides/CODE_QUALITY_INTEGRATION.md`

**Content**:

1. Create account at codefactor.io
2. Connect GitHub repository
3. Add badge to README
4. Configure exclusions (if needed)

---

## 📝 Implementation Plan

### Phase 1: Core Enhancements (Priority 1)

1. ✅ Enhanced CLAUDE.md with full guidelines
2. ✅ Testing configuration files (Jest, xUnit, Artillery)
3. ✅ API documentation templates (OpenAPI, .http)

### Phase 2: Code Quality (Priority 2)

4. ✅ ESLint, Prettier, markdownlint configs
5. ✅ EditorConfig
6. ✅ Enhanced README with all badges

### Phase 3: Documentation (Priority 3)

7. ✅ Testing guide (EN/ES)
8. ✅ API documentation guide (EN/ES)
9. ✅ Code quality guide (EN/ES)
10. ✅ Conventional commits guide (EN/ES)

### Phase 4: Automation (Priority 4)

11. ⚠️  PowerShell test scripts (optional, project-specific)
12. ⚠️  Coverage badge generation (optional, requires setup)
13. ⚠️  Pre-commit hooks (optional, can be intrusive)

---

## 🔄 Changes to Scripts

### `create-new-project-template.ps1`

- Add creation of `.editorconfig`
- Add creation of `.prettierrc` and `.prettierignore`
- Add creation of `eslint.config.js`
- Add creation of `.markdownlint.json`
- Add creation of `jest.config.js` (if Node.js project)
- Add creation of `tests/artillery/` with example files

### `create-new-project-template-part2.ps1`

- Replace basic `$claudeMd` with full enhanced version
- Add creation of testing documentation
- Add creation of API documentation guide
- Add creation of code quality guide
- Update README template with all badges

### `NEW-PROJECT.ps1`

- Add prompts for project type (Node.js, .NET, or both)
- Add prompts for enabling specific features:
  - ESLint/Prettier
  - Jest/xUnit
  - Artillery
  - CodeFactor integration

---

## ✅ Acceptance Criteria

Template should generate a project with:

1. **Complete CLAUDE.md** with all guidelines from vacations-pilot
2. **Testing setup** for chosen framework (Jest or xUnit)
3. **API documentation** (OpenAPI + .http files)
4. **Code quality tools** (ESLint, Prettier, markdownlint)
5. **Comprehensive README** with all relevant badges
6. **Testing guide** in both EN and ES
7. **API documentation guide** in both EN and ES
8. **Code quality guide** in both EN and ES

All files should be:

- ✅ Ready to use immediately
- ✅ Well-documented with comments
- ✅ Customizable via parameters
- ✅ Following best practices from vacations-pilot

---

## 🚫 Explicitly NOT Included

These are project-specific and should NOT be in template:

1. **Specific business logic** (vacation slots, etc.)
2. **Database schemas** (project-specific)
3. **Specific endpoints** (beyond health check example)
4. **Performance benchmarks** (project-specific)
5. **Domain-specific documentation** (architecture patterns specific to vacation system)

---

## 📚 References

- vacations-pilot/CLAUDE.md
- vacations-pilot/piloto-NodeJs/api/package.json
- vacations-pilot/piloto-NodeJs/api/jest.config.js
- vacations-pilot/piloto-Net/tests/Tests.csproj
- vacations-pilot/piloto-*/api-specification.json
- vacations-pilot/piloto-*/api-requests.http
- vacations-pilot/README.md (badges)
- vacations-pilot/.markdownlint.json
- vacations-pilot/.gitattributes

---

**Next Steps**: Review and approve these enhancements, then implement in phases.
