# Scrutor - Dependency Injection con Decoradores

Last Updated: 2025-10-29

## ¿Qué es Scrutor?

Scrutor es una biblioteca que extiende el contenedor de DI de .NET con características avanzadas:

- **Escaneo de ensamblados**: Registro automático por convención
- **Decoradores**: Patrón decorador sin código boilerplate
- **Registro por atributos**: Anotaciones para auto-registro
- **Forwarding**: Múltiples interfaces en un mismo servicio

**Documentación oficial**: https://github.com/khellang/Scrutor

## Uso en piloto-Net

### Patrón Decorador Simplificado

#### Antes (sin Scrutor) - 25 líneas de código manual

```csharp
services.AddScoped<VacationService>(provider =>
    new VacationService(provider.GetRequiredService<IVacationRepository>()));

services.AddScoped<IVacationService>(provider =>
{
    var core = provider.GetRequiredService<VacationService>();

    var withErrors = new ErrorHandlingVacationServiceDecorator(
        core,
        provider.GetRequiredService<ILogger<ErrorHandlingVacationServiceDecorator>>());

    var withCache = new CachingVacationServiceDecorator(
        withErrors,
        provider.GetRequiredService<IDistributedCache>(),
        provider.GetRequiredService<ILogger<CachingVacationServiceDecorator>>());

    var withMetrics = new MetricsVacationServiceDecorator(withCache);

    return new LoggingVacationServiceDecorator(
        withMetrics,
        provider.GetRequiredService<ILogger<LoggingVacationServiceDecorator>>());
});
```

#### Después (con Scrutor) - 8 líneas declarativas

```csharp
// Register core service
services.AddScoped<IVacationService, VacationService>();

// Decorate with cross-cutting concerns
services.Decorate<IVacationService, ErrorHandlingVacationServiceDecorator>();
services.Decorate<IVacationService, CachingVacationServiceDecorator>();
services.Decorate<IVacationService, MetricsVacationServiceDecorator>();
services.Decorate<IVacationService, LoggingVacationServiceDecorator>();
```

### Ventajas del Enfoque con Scrutor

1. **Claridad**: El orden de decoradores es explícito y fácil de leer
2. **Mantenibilidad**: Agregar/quitar decoradores es trivial
3. **Sin boilerplate**: No necesitas factory methods ni resolución manual
4. **Testeable**: Fácil inyectar mocks en tests unitarios
5. **Convención sobre configuración**: El orden de llamada define el orden de ejecución

### Orden de Decoradores (Inside-Out)

```
Request → Logging → Metrics → Caching → ErrorHandling → Core Service
                                                             ↓
Response ← Logging ← Metrics ← Caching ← ErrorHandling ← Core Service
```

**Inside-out significa**:
- El primer `Decorate` registrado envuelve al core
- Cada `Decorate` subsecuente envuelve al anterior
- El último `Decorate` es el decorador más externo (el primero en ejecutarse)

## Características Avanzadas (No usadas actualmente)

### 1. Escaneo de Ensamblados

```csharp
// Registrar todos los servicios que implementan una interfaz
services.Scan(scan => scan
    .FromAssemblyOf<IVacationService>()
    .AddClasses(classes => classes.AssignableTo<IVacationService>())
    .AsImplementedInterfaces()
    .WithScopedLifetime());
```

### 2. Registro por Convención de Nombres

```csharp
// Registrar servicios cuyo nombre termine en "Service"
services.Scan(scan => scan
    .FromAssemblyOf<VacationService>()
    .AddClasses(classes => classes.Where(type => type.Name.EndsWith("Service")))
    .AsSelf()
    .WithScopedLifetime());
```

### 3. Decoradores Condicionales

```csharp
// Solo decorar en ambientes de desarrollo
if (env.IsDevelopment())
{
    services.Decorate<IVacationService, DebugLoggingDecorator>();
}
```

### 4. Múltiples Interfaces

```csharp
// Un servicio que implementa múltiples interfaces
services.AddScoped<MyService>()
    .Forward<IServiceA, MyService>()
    .Forward<IServiceB, MyService>();
```

## Requisitos de los Decoradores

Para que Scrutor funcione, los decoradores deben:

1. **Implementar la misma interfaz** que el servicio que decoran
2. **Recibir la interfaz en el constructor** (no la implementación concreta)
3. **Tener constructor con inyección de dependencias**

### Ejemplo: Decorador Compatible con Scrutor

```csharp
public class LoggingVacationServiceDecorator : IVacationService
{
    private readonly IVacationService _inner;  // ✅ Interfaz, no VacationService
    private readonly ILogger<LoggingVacationServiceDecorator> _logger;

    public LoggingVacationServiceDecorator(
        IVacationService inner,  // ✅ Scrutor inyectará el servicio decorado
        ILogger<LoggingVacationServiceDecorator> logger)  // ✅ DI normal
    {
        _inner = inner;
        _logger = logger;
    }

    public async Task<Either<Error, AllocationResult>> AllocateDayAsync(...)
    {
        _logger.LogInformation("Allocating day...");
        var result = await _inner.AllocateDayAsync(...);
        _logger.LogInformation("Day allocated");
        return result;
    }
}
```

## Tests con Decoradores

### Test del Core Service (sin decoradores)

```csharp
[Fact]
public async Task CoreService_AllocatesDay_Success()
{
    var mockRepo = new Mock<IVacationRepository>();
    mockRepo.Setup(r => r.TryAllocateSlotAsync(...))
        .ReturnsAsync(Right<Error, int>(123));

    var service = new VacationService(mockRepo.Object);

    var result = await service.AllocateDayAsync(...);

    Assert.True(result.IsRight);
}
```

### Test de Decorador Individual

```csharp
[Fact]
public async Task LoggingDecorator_LogsOperations()
{
    var mockInner = new Mock<IVacationService>();
    var mockLogger = new Mock<ILogger<LoggingVacationServiceDecorator>>();

    var decorator = new LoggingVacationServiceDecorator(
        mockInner.Object,
        mockLogger.Object);

    await decorator.AllocateDayAsync(...);

    mockLogger.Verify(
        x => x.Log(
            LogLevel.Information,
            It.IsAny<EventId>(),
            It.Is<It.IsAnyType>((v, t) => v.ToString().Contains("Allocating")),
            null,
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
        Times.Once);
}
```

### Test de Cadena Completa (integration test)

```csharp
[Fact]
public async Task DecoratorChain_WorksEndToEnd()
{
    var services = new ServiceCollection();
    services.AddLogging();
    services.AddDistributedMemoryCache();

    // Registrar con Scrutor
    services.AddScoped<IVacationRepository, MockVacationRepository>();
    services.AddScoped<IVacationService, VacationService>();
    services.Decorate<IVacationService, ErrorHandlingVacationServiceDecorator>();
    services.Decorate<IVacationService, CachingVacationServiceDecorator>();

    var provider = services.BuildServiceProvider();
    var service = provider.GetRequiredService<IVacationService>();

    // El servicio resuelto tiene TODOS los decoradores
    var result = await service.AllocateDayAsync(...);

    Assert.True(result.IsRight);
}
```

## Migración desde Factory Manual

Si tienes código con factory manual:

1. ✅ Identificar el servicio core y su interfaz
2. ✅ Cambiar `AddScoped<IService>(provider => ...)` por `AddScoped<IService, ServiceImpl>()`
3. ✅ Reemplazar construcción manual de decoradores por `services.Decorate<IService, Decorator>()`
4. ✅ Verificar que el orden de `Decorate` es correcto (inside-out)
5. ✅ Eliminar código de factory manual
6. ✅ Ejecutar tests para verificar que nada se rompió

## Troubleshooting

### Error: "No service for type 'IVacationService' has been registered"

**Causa**: Olvidaste registrar el servicio core antes de decorar

**Solución**:
```csharp
services.AddScoped<IVacationService, VacationService>(); // ← ANTES de decorar
services.Decorate<IVacationService, SomeDecorator>();
```

### Error: Constructor con demasiados parámetros no resuelve

**Causa**: El decorador tiene dependencias que no están registradas en DI

**Solución**: Registrar todas las dependencias:
```csharp
services.AddLogging();
services.AddDistributedMemoryCache();
services.AddScoped<IVacationRepository, VacationRepository>();
```

### Los decoradores están en orden incorrecto

**Causa**: El orden de `Decorate` define la ejecución (inside-out)

**Solución**: Reordenar las llamadas a `Decorate`:
```csharp
// Incorrecto: Logging antes que ErrorHandling
services.Decorate<IVacationService, LoggingDecorator>();
services.Decorate<IVacationService, ErrorHandlingDecorator>();

// Correcto: ErrorHandling captura excepciones antes del logging
services.Decorate<IVacationService, ErrorHandlingDecorator>();
services.Decorate<IVacationService, LoggingDecorator>();
```

## Referencias

- **Scrutor GitHub**: https://github.com/khellang/Scrutor
- **Decorator Pattern**: https://refactoring.guru/design-patterns/decorator
- **.NET DI Documentation**: https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection
- **Blog Post sobre Scrutor**: https://andrewlock.net/adding-decorated-classes-to-the-asp.net-core-di-container-using-scrutor/

## Características Avanzadas - Ejemplos de Código

Los siguientes ejemplos muestran capacidades avanzadas de Scrutor más allá del uso básico de decoradores:

### 1. Assembly Scanning - Auto-registro por Convención

```csharp
services.Scan(scan => scan
    .FromAssemblyOf<VacationService>()
    .AddClasses(classes => classes.Where(type =>
        type.Name.EndsWith("Service") &&
        !type.Name.Contains("Decorator")))
    .AsSelf()
    .WithScopedLifetime());
```

**Cuándo usar**:
- Muchos servicios que siguen convención de nombres
- Evitar registros manuales repetitivos
- Convention over configuration

### 2. Decoradores Condicionales por Ambiente

```csharp
services.AddScoped<IVacationService, VacationService>();

// Cache solo en Production
if (env.IsProduction())
{
    services.Decorate<IVacationService, CachingVacationServiceDecorator>();
}

// Logging verbose solo en Development
if (env.IsDevelopment())
{
    services.Decorate<IVacationService, LoggingVacationServiceDecorator>();
}
```

**Cuándo usar**:
- Comportamiento diferente por ambiente
- Debug decorators solo en Development
- Performance optimizations solo en Production

### 3. Decoradores con Predicados (Feature Flags)

```csharp
services.Decorate<IVacationService>((inner, provider) =>
{
    var config = provider.GetRequiredService<IConfiguration>();
    var enableCaching = config.GetValue<bool>("Features:EnableCaching", true);

    if (enableCaching)
    {
        var cache = provider.GetRequiredService<IDistributedCache>();
        var logger = provider.GetRequiredService<ILogger<CachingVacationServiceDecorator>>();
        return new CachingVacationServiceDecorator(inner, cache, logger);
    }

    return inner; // No decoration si feature deshabilitado
});
```

**Cuándo usar**:
- Feature flags para habilitar/deshabilitar decoradores
- A/B testing de decoradores
- Configuración dinámica

### 4. Auto-registro con Lifetime por Convención

```csharp
services.Scan(scan => scan
    .FromAssemblyOf<VacationService>()

    // Services ending in "Repository" → Scoped
    .AddClasses(classes => classes.Where(t => t.Name.EndsWith("Repository")))
    .AsImplementedInterfaces()
    .WithScopedLifetime()

    // Services ending in "Factory" → Transient
    .AddClasses(classes => classes.Where(t => t.Name.EndsWith("Factory")))
    .AsImplementedInterfaces()
    .WithTransientLifetime()

    // Services ending in "Cache" or "Manager" → Singleton
    .AddClasses(classes => classes.Where(t =>
        t.Name.EndsWith("Cache") || t.Name.EndsWith("Manager")))
    .AsImplementedInterfaces()
    .WithSingletonLifetime());
```

**Cuándo usar**:
- Muchos servicios con lifetimes predecibles
- Convención de nombres para lifetime
- Reduce código de registro manual

### 5. Multiple Interface Forwarding

```csharp
// Si un servicio implementa múltiples interfaces
services.AddScoped<VacationService>()
    .Forward<IVacationService, VacationService>()
    .Forward<IAdminService, VacationService>();

// Ambas interfaces resuelven la misma instancia
```

**Cuándo usar**:
- Un servicio implementa múltiples interfaces públicas
- Quieres que DI resuelva la misma instancia por cualquier interfaz
- Evitar registros duplicados

## Cuándo NO Usar Scrutor

❌ **Evitar Scrutor cuando**:
- El proyecto tiene pocos servicios (< 10)
- No usas decoradores ni convenciones
- El equipo no está familiarizado con Scrutor
- Necesitas control muy granular sobre construcción de objetos

✅ **Usar Scrutor cuando**:
- Usas patrón decorador (simplifica enormemente)
- Tienes muchos servicios con convenciones de nombres
- Quieres auto-registro por scanning
- Necesitas decoradores condicionales

## Comparación con Otras Bibliotecas

### Scrutor vs Autofac

| Característica | Scrutor | Autofac |
|----------------|---------|---------|
| Decoradores | ✅ Excelente | ✅ Excelente |
| Assembly scanning | ✅ Sí | ✅ Sí |
| Peso | Ligero (30 KB) | Pesado (500 KB+) |
| Complejidad | Baja | Media-Alta |
| Integración .NET DI | Nativa | Reemplaza contenedor |

**Recomendación**: Usar Scrutor si solo necesitas decoradores y scanning. Usar Autofac si necesitas features avanzadas (modules, lifetime scopes personalizados, etc.).

### Scrutor vs Lamar

| Característica | Scrutor | Lamar |
|----------------|---------|-------|
| Decoradores | ✅ Excelente | ✅ Excelente |
| Performance | Excelente | Muy buena |
| Madurez | Estable | Estable |
| Integración .NET DI | Extiende | Reemplaza contenedor |

**Recomendación**: Usar Scrutor para simplicidad, Lamar para features avanzadas de StructureMap.

## Changelog

- **2025-10-29**: Migración inicial de factory manual a Scrutor decorators
- **2025-10-29**: Añadidos ejemplos avanzados (scanning, condicionales, predicados)
