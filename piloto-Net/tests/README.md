# Tests - piloto-Net

## Estructura de Directorios

```
tests/
├── Contracts/           # Contract tests para decoradores
├── Decorators/          # Tests unitarios de decoradores
├── Domain/              # Tests de lógica de dominio
├── Services/            # Tests de servicios
├── Snapshots/           # Snapshots para Verify tests
├── Properties/          # Property-based tests (si aplica)
├── TestResults/         # XMLs de cobertura (temporal, git-ignored)
└── coverage-report/     # Reportes HTML de cobertura (temporal, git-ignored)
    └── Summary.txt      # Resumen de cobertura (tracked en git)
```

## Ejecutar Tests

### Tests unitarios
```bash
cd tests
dotnet test
```

### Tests con cobertura
```bash
cd tests
dotnet test --collect:"XPlat Code Coverage"
```

### Generar reporte HTML de cobertura
```bash
cd tests
dotnet test --collect:"XPlat Code Coverage"
reportgenerator -reports:"TestResults/*/coverage.cobertura.xml" \
                -targetdir:"coverage-report" \
                -reporttypes:"Html;TextSummary;Badges"
```

Luego abrir: `coverage-report/index.html`

### Ver resumen de cobertura
```bash
cat coverage-report/Summary.txt
```

## Cobertura Actual

Ver `coverage-report/Summary.txt` para métricas actualizadas.

**Última actualización**: 2025-10-31
- **Line coverage**: 84.1%
- **Branch coverage**: 82.1%
- **Method coverage**: 80.8%
- **Total tests**: 258

## Estructura de Tests por Componente

### Decorators/ (55 tests)
- `AuditingDecoratorTests.cs` - 12 tests - Auditoría de operaciones
- `ValidationDecoratorTests.cs` - 25 tests - Validación de inputs
- `RetryDecoratorTests.cs` - 9 tests - Lógica de reintentos
- `RateLimitingDecoratorTests.cs` - 9 tests - Rate limiting

### Services/ (15 tests)
- `VacationErrorTests.cs` - 15 tests - Factory de errores

### Contracts/ (tests de contrato)
- Verifican que decoradores mantienen el contrato de `IVacationService`

### Integration tests
- Tests end-to-end de la API con base de datos en memoria

## Notas

- Los directorios `TestResults/` y `coverage-report/` son temporales y se regeneran en cada ejecución
- Solo `coverage-report/Summary.txt` se trackea en git para seguimiento histórico
- El reporte HTML completo está disponible localmente después de ejecutar tests con cobertura
