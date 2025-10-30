# Scrutor - Inyección de Dependencias con Decoradores

Última actualización: 2025-10-30

## ¿Qué es Scrutor?

Scrutor es una biblioteca que extiende el contenedor DI de .NET con características avanzadas:

- **Escaneo de ensamblados**: Registro automático basado en convenciones
- **Decoradores**: Patrón decorador sin código boilerplate
- **Registro basado en atributos**: Anotaciones para auto-registro
- **Forwarding**: Múltiples interfaces en el mismo servicio

**Documentación oficial**: <https://github.com/khellang/Scrutor>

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
// Registrar servicio core
services.AddScoped<IVacationService, VacationService>();

// Decorar con cross-cutting concerns
services.Decorate<IVacationService, ErrorHandlingVacationServiceDecorator>();
services.Decorate<IVacationService, CachingVacationServiceDecorator>();
services.Decorate<IVacationService, MetricsVacationServiceDecorator>();
services.Decorate<IVacationService, LoggingVacationServiceDecorator>();
```

### Ventajas del Enfoque Scrutor

1. **Claridad**: El orden de decoradores es explícito y fácil de leer
2. **Mantenibilidad**: Añadir/eliminar decoradores es trivial
3. **Sin boilerplate**: No se necesitan métodos factory o resolución manual
4. **Testeable**: Fácil inyectar mocks en tests unitarios
5. **Convención sobre configuración**: El orden de llamada define el orden de ejecución

### Orden de Decoradores (De Dentro Hacia Afuera)

```mermaid
graph LR
    Request[🌐 Request] --> Logging[📝 Logging]
    Logging --> Metrics[📊 Metrics]
    Metrics --> Caching[💾 Caching]
    Caching --> ErrorHandling[⚠️ Error Handling]
    ErrorHandling --> Core[⚙️ Core Service]

    Core --> ErrorHandling2[⚠️ Error Handling]
    ErrorHandling2 --> Caching2[💾 Caching]
    Caching2 --> Metrics2[📊 Metrics]
    Metrics2 --> Logging2[📝 Logging]
    Logging2 --> Response[🌐 Response]

    style Request fill:#e1f5ff,stroke:#0078d4,stroke-width:2px
    style Response fill:#e1f5ff,stroke:#0078d4,stroke-width:2px
    style Core fill:#d4edda,stroke:#28a745,stroke-width:3px
    style Logging fill:#fff3cd,stroke:#ffc107,stroke-width:2px
    style Logging2 fill:#fff3cd,stroke:#ffc107,stroke-width:2px
    style Metrics fill:#f8d7da,stroke:#dc3545,stroke-width:2px
    style Metrics2 fill:#f8d7da,stroke:#dc3545,stroke-width:2px
    style Caching fill:#d1ecf1,stroke:#17a2b8,stroke-width:2px
    style Caching2 fill:#d1ecf1,stroke:#17a2b8,stroke-width:2px
    style ErrorHandling fill:#f5c6cb,stroke:#dc3545,stroke-width:2px
    style ErrorHandling2 fill:#f5c6cb,stroke:#dc3545,stroke-width:2px
```

**De dentro hacia afuera significa**:

- El primer `Decorate` registrado envuelve el core
- Cada `Decorate` subsecuente envuelve el anterior
- El último `Decorate` es el decorador más externo (primero en ejecutarse)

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
// Registrar servicios cuyo nombre termina en "Service"
services.Scan(scan => scan
    .FromAssemblyOf<VacationService>()
    .AddClasses(classes => classes.Where(type => type.Name.EndsWith("Service")))
    .AsSelf()
    .WithScopedLifetime());
```

### 3. Decoradores Condicionales

```csharp
// Solo decorar en entornos de desarrollo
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

## Requisitos de Decoradores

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

### Test del Servicio Core (sin decoradores)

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

### Test de Cadena Completa (test de integración)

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
2. ✅ Cambiar `AddScoped<IService>(provider => ...)` a `AddScoped<IService, ServiceImpl>()`
3. ✅ Reemplazar construcción manual de decoradores con `services.Decorate<IService, Decorator>()`
4. ✅ Verificar que el orden de `Decorate` sea correcto (de dentro hacia afuera)
5. ✅ Eliminar código de factory manual
6. ✅ Ejecutar tests para verificar que nada se rompió

## Solución de Problemas

### Error: "No service for type 'IVacationService' has been registered"

**Causa**: Olvidaste registrar el servicio core antes de decorar

**Solución**:

```csharp
services.AddScoped<IVacationService, VacationService>(); // ← ANTES de decorar
services.Decorate<IVacationService, SomeDecorator>();
```

### Error: Constructor con demasiados parámetros no se resuelve

**Causa**: El decorador tiene dependencias que no están registradas en DI

**Solución**: Registrar todas las dependencias:

```csharp
services.AddLogging();
services.AddDistributedMemoryCache();
services.AddScoped<IVacationRepository, VacationRepository>();
```

### Los decoradores están en orden incorrecto

**Causa**: El orden de `Decorate` define la ejecución (de dentro hacia afuera)

**Solución**: Reordenar las llamadas a `Decorate`:

```csharp
// Incorrecto: Logging antes de ErrorHandling
services.Decorate<IVacationService, LoggingDecorator>();
services.Decorate<IVacationService, ErrorHandlingDecorator>();

// Correcto: ErrorHandling captura excepciones antes de logging
services.Decorate<IVacationService, ErrorHandlingDecorator>();
services.Decorate<IVacationService, LoggingDecorator>();
```

## Referencias

- **Scrutor GitHub**: <https://github.com/khellang/Scrutor>
- **Patrón Decorator**: <https://refactoring.guru/design-patterns/decorator>
- **Documentación DI de .NET**: <https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection>
- **Blog Post sobre Scrutor**: <https://andrewlock.net/adding-decorated-classes-to-the-asp.net-core-di-container-using-scrutor/>

## Características Avanzadas - Ejemplos de Código

Los siguientes ejemplos muestran capacidades avanzadas de Scrutor más allá del uso básico de decoradores:

### 1. Escaneo de Ensamblados - Auto-registro Basado en Convenciones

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

- Muchos servicios siguiendo convenciones de nombres
- Evitar registros manuales repetitivos
- Convención sobre configuración

### 2. Decoradores Condicionales por Entorno

```csharp
services.AddScoped<IVacationService, VacationService>();

// Cache solo en Producción
if (env.IsProduction())
{
    services.Decorate<IVacationService, CachingVacationServiceDecorator>();
}

// Logging verboso solo en Desarrollo
if (env.IsDevelopment())
{
    services.Decorate<IVacationService, LoggingVacationServiceDecorator>();
}
```

**Cuándo usar**:

- Comportamiento diferente por entorno
- Decoradores de debug solo en Desarrollo
- Optimizaciones de rendimiento solo en Producción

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

    return inner; // Sin decoración si la característica está deshabilitada
});
```

**Cuándo usar**:

- Feature flags para habilitar/deshabilitar decoradores
- Pruebas A/B de decoradores
- Configuración dinámica

### 4. Auto-registro con Lifetime por Convención

```csharp
services.Scan(scan => scan
    .FromAssemblyOf<VacationService>()

    // Servicios que terminan en "Repository" → Scoped
    .AddClasses(classes => classes.Where(t => t.Name.EndsWith("Repository")))
    .AsImplementedInterfaces()
    .WithScopedLifetime()

    // Servicios que terminan en "Factory" → Transient
    .AddClasses(classes => classes.Where(t => t.Name.EndsWith("Factory")))
    .AsImplementedInterfaces()
    .WithTransientLifetime()

    // Servicios que terminan en "Cache" o "Manager" → Singleton
    .AddClasses(classes => classes.Where(t =>
        t.Name.EndsWith("Cache") || t.Name.EndsWith("Manager")))
    .AsImplementedInterfaces()
    .WithSingletonLifetime());
```

**Cuándo usar**:

- Muchos servicios con lifetimes predecibles
- Convención de nombres para lifetime
- Reduce código de registro manual

### 5. Forwarding de Múltiples Interfaces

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
- No usas decoradores o convenciones
- El equipo no está familiarizado con Scrutor
- Necesitas control muy granular sobre la construcción de objetos

✅ **Usar Scrutor cuando**:

- Usas patrón decorador (simplifica enormemente)
- Tienes muchos servicios con convenciones de nombres
- Quieres auto-registro por escaneo
- Necesitas decoradores condicionales

## Comparación con Otras Bibliotecas

### Scrutor vs Autofac

| Característica | Scrutor | Autofac |
|----------------|---------|---------|
| Decoradores | ✅ Excelente | ✅ Excelente |
| Escaneo de ensamblados | ✅ Sí | ✅ Sí |
| Peso | Ligero (30 KB) | Pesado (500 KB+) |
| Complejidad | Baja | Media-Alta |
| Integración DI de .NET | Nativa | Reemplaza contenedor |

**Recomendación**: Usar Scrutor si solo necesitas decoradores y escaneo. Usar Autofac si necesitas características avanzadas (módulos, custom lifetime scopes, etc.).

### Scrutor vs Lamar

| Característica | Scrutor | Lamar |
|----------------|---------|-------|
| Decoradores | ✅ Excelente | ✅ Excelente |
| Rendimiento | Excelente | Muy bueno |
| Madurez | Estable | Estable |
| Integración DI de .NET | Extiende | Reemplaza contenedor |

**Recomendación**: Usar Scrutor por simplicidad, Lamar para características avanzadas de StructureMap.

## Changelog

- **2025-10-30**: Migración inicial desde factory manual a decoradores Scrutor
- **2025-10-30**: Añadidos ejemplos avanzados (escaneo, condicionales, predicados)
