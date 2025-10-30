# Scrutor - Dependency Injection with Decorators

Last Updated: 2025-10-30

## What is Scrutor?

Scrutor is a library that extends .NET's DI container with advanced features:

- **Assembly scanning**: Convention-based automatic registration
- **Decorators**: Decorator pattern without boilerplate code
- **Attribute-based registration**: Annotations for auto-registration
- **Forwarding**: Multiple interfaces in the same service

**Official documentation**: <https://github.com/khellang/Scrutor>

## Usage in piloto-Net

### Simplified Decorator Pattern

#### Before (without Scrutor) - 25 lines of manual code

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

#### After (with Scrutor) - 8 declarative lines

```csharp
// Register core service
services.AddScoped<IVacationService, VacationService>();

// Decorate with cross-cutting concerns
services.Decorate<IVacationService, ErrorHandlingVacationServiceDecorator>();
services.Decorate<IVacationService, CachingVacationServiceDecorator>();
services.Decorate<IVacationService, MetricsVacationServiceDecorator>();
services.Decorate<IVacationService, LoggingVacationServiceDecorator>();
```

### Advantages of Scrutor Approach

1. **Clarity**: Decorator order is explicit and easy to read
2. **Maintainability**: Adding/removing decorators is trivial
3. **No boilerplate**: No factory methods or manual resolution needed
4. **Testable**: Easy to inject mocks in unit tests
5. **Convention over configuration**: Call order defines execution order

### Decorator Order (Inside-Out)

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

**Inside-out means**:

- The first `Decorate` registered wraps the core
- Each subsequent `Decorate` wraps the previous one
- The last `Decorate` is the outermost decorator (first to execute)

## Advanced Features (Not currently used)

### 1. Assembly Scanning

```csharp
// Register all services that implement an interface
services.Scan(scan => scan
    .FromAssemblyOf<IVacationService>()
    .AddClasses(classes => classes.AssignableTo<IVacationService>())
    .AsImplementedInterfaces()
    .WithScopedLifetime());
```

### 2. Registration by Naming Convention

```csharp
// Register services whose name ends in "Service"
services.Scan(scan => scan
    .FromAssemblyOf<VacationService>()
    .AddClasses(classes => classes.Where(type => type.Name.EndsWith("Service")))
    .AsSelf()
    .WithScopedLifetime());
```

### 3. Conditional Decorators

```csharp
// Only decorate in development environments
if (env.IsDevelopment())
{
    services.Decorate<IVacationService, DebugLoggingDecorator>();
}
```

### 4. Multiple Interfaces

```csharp
// A service that implements multiple interfaces
services.AddScoped<MyService>()
    .Forward<IServiceA, MyService>()
    .Forward<IServiceB, MyService>();
```

## Decorator Requirements

For Scrutor to work, decorators must:

1. **Implement the same interface** as the service they decorate
2. **Receive the interface in the constructor** (not the concrete implementation)
3. **Have constructor with dependency injection**

### Example: Scrutor-Compatible Decorator

```csharp
public class LoggingVacationServiceDecorator : IVacationService
{
    private readonly IVacationService _inner;  // ✅ Interface, not VacationService
    private readonly ILogger<LoggingVacationServiceDecorator> _logger;

    public LoggingVacationServiceDecorator(
        IVacationService inner,  // ✅ Scrutor will inject the decorated service
        ILogger<LoggingVacationServiceDecorator> logger)  // ✅ Normal DI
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

## Tests with Decorators

### Core Service Test (without decorators)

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

### Individual Decorator Test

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

### Full Chain Test (integration test)

```csharp
[Fact]
public async Task DecoratorChain_WorksEndToEnd()
{
    var services = new ServiceCollection();
    services.AddLogging();
    services.AddDistributedMemoryCache();

    // Register with Scrutor
    services.AddScoped<IVacationRepository, MockVacationRepository>();
    services.AddScoped<IVacationService, VacationService>();
    services.Decorate<IVacationService, ErrorHandlingVacationServiceDecorator>();
    services.Decorate<IVacationService, CachingVacationServiceDecorator>();

    var provider = services.BuildServiceProvider();
    var service = provider.GetRequiredService<IVacationService>();

    // The resolved service has ALL decorators
    var result = await service.AllocateDayAsync(...);

    Assert.True(result.IsRight);
}
```

## Migration from Manual Factory

If you have code with manual factory:

1. ✅ Identify the core service and its interface
2. ✅ Change `AddScoped<IService>(provider => ...)` to `AddScoped<IService, ServiceImpl>()`
3. ✅ Replace manual decorator construction with `services.Decorate<IService, Decorator>()`
4. ✅ Verify that `Decorate` order is correct (inside-out)
5. ✅ Remove manual factory code
6. ✅ Run tests to verify nothing broke

## Troubleshooting

### Error: "No service for type 'IVacationService' has been registered"

**Cause**: Forgot to register the core service before decorating

**Solution**:

```csharp
services.AddScoped<IVacationService, VacationService>(); // ← BEFORE decorating
services.Decorate<IVacationService, SomeDecorator>();
```

### Error: Constructor with too many parameters doesn't resolve

**Cause**: Decorator has dependencies that are not registered in DI

**Solution**: Register all dependencies:

```csharp
services.AddLogging();
services.AddDistributedMemoryCache();
services.AddScoped<IVacationRepository, VacationRepository>();
```

### Decorators are in wrong order

**Cause**: `Decorate` order defines execution (inside-out)

**Solution**: Reorder `Decorate` calls:

```csharp
// Incorrect: Logging before ErrorHandling
services.Decorate<IVacationService, LoggingDecorator>();
services.Decorate<IVacationService, ErrorHandlingDecorator>();

// Correct: ErrorHandling captures exceptions before logging
services.Decorate<IVacationService, ErrorHandlingDecorator>();
services.Decorate<IVacationService, LoggingDecorator>();
```

## References

- **Scrutor GitHub**: <https://github.com/khellang/Scrutor>
- **Decorator Pattern**: <https://refactoring.guru/design-patterns/decorator>
- **.NET DI Documentation**: <https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection>
- **Blog Post about Scrutor**: <https://andrewlock.net/adding-decorated-classes-to-the-asp.net-core-di-container-using-scrutor/>

## Advanced Features - Code Examples

The following examples show advanced Scrutor capabilities beyond basic decorator usage:

### 1. Assembly Scanning - Convention-Based Auto-registration

```csharp
services.Scan(scan => scan
    .FromAssemblyOf<VacationService>()
    .AddClasses(classes => classes.Where(type =>
        type.Name.EndsWith("Service") &&
        !type.Name.Contains("Decorator")))
    .AsSelf()
    .WithScopedLifetime());
```

**When to use**:

- Many services following naming conventions
- Avoid repetitive manual registrations
- Convention over configuration

### 2. Conditional Decorators by Environment

```csharp
services.AddScoped<IVacationService, VacationService>();

// Cache only in Production
if (env.IsProduction())
{
    services.Decorate<IVacationService, CachingVacationServiceDecorator>();
}

// Verbose logging only in Development
if (env.IsDevelopment())
{
    services.Decorate<IVacationService, LoggingVacationServiceDecorator>();
}
```

**When to use**:

- Different behavior per environment
- Debug decorators only in Development
- Performance optimizations only in Production

### 3. Decorators with Predicates (Feature Flags)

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

    return inner; // No decoration if feature disabled
});
```

**When to use**:

- Feature flags to enable/disable decorators
- A/B testing of decorators
- Dynamic configuration

### 4. Auto-registration with Lifetime by Convention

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

**When to use**:

- Many services with predictable lifetimes
- Naming convention for lifetime
- Reduces manual registration code

### 5. Multiple Interface Forwarding

```csharp
// If a service implements multiple interfaces
services.AddScoped<VacationService>()
    .Forward<IVacationService, VacationService>()
    .Forward<IAdminService, VacationService>();

// Both interfaces resolve the same instance
```

**When to use**:

- A service implements multiple public interfaces
- You want DI to resolve the same instance by any interface
- Avoid duplicate registrations

## When NOT to Use Scrutor

❌ **Avoid Scrutor when**:

- The project has few services (< 10)
- You don't use decorators or conventions
- Team is not familiar with Scrutor
- You need very granular control over object construction

✅ **Use Scrutor when**:

- You use decorator pattern (greatly simplifies)
- You have many services with naming conventions
- You want auto-registration by scanning
- You need conditional decorators

## Comparison with Other Libraries

### Scrutor vs Autofac

| Feature | Scrutor | Autofac |
|---------|---------|---------|
| Decorators | ✅ Excellent | ✅ Excellent |
| Assembly scanning | ✅ Yes | ✅ Yes |
| Weight | Light (30 KB) | Heavy (500 KB+) |
| Complexity | Low | Medium-High |
| .NET DI Integration | Native | Replaces container |

**Recommendation**: Use Scrutor if you only need decorators and scanning. Use Autofac if you need advanced features (modules, custom lifetime scopes, etc.).

### Scrutor vs Lamar

| Feature | Scrutor | Lamar |
|---------|---------|-------|
| Decorators | ✅ Excellent | ✅ Excellent |
| Performance | Excellent | Very good |
| Maturity | Stable | Stable |
| .NET DI Integration | Extends | Replaces container |

**Recommendation**: Use Scrutor for simplicity, Lamar for advanced StructureMap features.

## Changelog

- **2025-10-30**: Initial migration from manual factory to Scrutor decorators
- **2025-10-30**: Added advanced examples (scanning, conditionals, predicates)
