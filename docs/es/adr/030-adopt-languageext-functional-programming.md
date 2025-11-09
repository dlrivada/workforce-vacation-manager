# ADR-014: Adoptar LanguageExt para Programación Funcional en Piloto .NET

**Estado:** Aceptado

**Fecha:** 2025-01-20

**Decisores:** Líder Técnico, Equipo de Arquitectura

**Historia Técnica:** Decisión estratégica para modernizar el código del piloto .NET con paradigmas de programación funcional

---

## Contexto

El piloto .NET (piloto-Net) actualmente usa estilo imperativo/OOP con Dapper para acceso a datos. Aunque este enfoque funciona, observamos varios desafíos a medida que crece el código:

### Fuerzas en Juego

**Requisitos de Negocio:**

- Necesidad de manejo robusto de errores en flujos complejos
- Requisito de lógica de negocio clara y componible
- Demanda de alta fiabilidad en escenarios concurrentes
- Necesidad de código que escale con el tamaño del equipo y complejidad del dominio

**Restricciones Técnicas:**

- Stack existente C# 13 / .NET 9 proporciona excelente rendimiento
- Equipo con creciente interés en programación funcional
- Necesidad de mantener compatibilidad con APIs existentes
- Debe preservar características actuales de rendimiento

**Capacidades del Equipo:**

- Equipo familiarizado con C# pero experiencia limitada en programación funcional
- Creciente apreciación por inmutabilidad y funciones puras
- Deseo de código más expresivo y componible
- Necesidad de mejor seguridad en tiempo de compilación

**Consideraciones Estratégicas:**

- C# proporciona optimización de compilador de clase mundial
- Visual Studio / Rider ofrecen soporte IDE excepcional
- Comunidad .NET grande y activa
- Rico ecosistema de librerías profesionales bien mantenidas
- Estilo funcional escala mejor para equipos grandes y dominios complejos

---

## Decisión

**Adoptaremos LanguageExt** (<https://github.com/louthy/language-ext>) como la biblioteca fundamental para programación funcional en el piloto .NET, y refactorizaremos el código para abrazar paradigmas funcionales.

### Detalles Clave de Implementación

1. **Añadir paquete NuGet LanguageExt** al proyecto piloto-Net

2. **Refactorizar manejo de errores** para usar `Either<L, R>` en lugar de excepciones:

   ```csharp
   // Antes
   public async Task<DaySlot> AllocateDay(string empId, DateOnly day)
   {
       if (notAvailable) throw new InvalidOperationException("No slots");
       // ...
   }

   // Después
   public async Task<Either<Error, DaySlot>> AllocateDay(string empId, DateOnly day)
   {
       if (notAvailable) return Left(Error.New("No slots available"));
       // ...
   }
   ```

3. **Usar `Option<T>` para valores anulables**:

   ```csharp
   // Antes
   public async Task<DaySlot?> FindSlot(string slotId)

   // Después
   public async Task<Option<DaySlot>> FindSlot(string slotId)
   ```

4. **Aprovechar composición funcional** con API fluida:

   ```csharp
   return await ValidateRequest(request)
       .BindAsync(AllocateSlot)
       .MapAsync(AuditAllocation)
       .MatchAsync(
           Right: slot => Ok(slot),
           Left: error => BadRequest(error.Message)
       );
   ```

5. **Estructuras de datos inmutables** por defecto

6. **Funciones puras** donde sea posible, efectos secundarios explícitos en caso contrario

---

## Consecuencias

### Consecuencias Positivas

- **✅ Railway-Oriented Programming**: Los errores fluyen naturalmente por pipelines sin ruido de try-catch
- **✅ Seguridad en Tiempo de Compilación**: `Either` y `Option` fuerzan manejo de todos los caminos de código
- **✅ Componibilidad**: Funciones pequeñas y puras se componen en flujos complejos elegantemente
- **✅ Testeabilidad**: Funciones puras son triviales de testear, no se necesitan mocks para lógica de negocio
- **✅ Mantenibilidad**: Estilo funcional escala mejor con tamaño de equipo y complejidad de dominio
- **✅ Menos Bugs**: Inmutabilidad y manejo explícito de errores previenen clases enteras de bugs
- **✅ Rendimiento**: LanguageExt está altamente optimizado, sin overhead en runtime
- **✅ Compilador C#**: Aprovecha optimizaciones de clase mundial de Roslyn
- **✅ Soporte IDE**: IntelliSense completo, debugging, refactoring en Visual Studio/Rider
- **✅ Comunidad**: Gran ecosistema .NET, documentación extensa de LanguageExt
- **✅ Librerías Profesionales**: Acceso a paquetes NuGet maduros y bien mantenidos
- **✅ A Prueba de Futuro**: Paradigmas funcionales son cada vez más mainstream en C#

### Consecuencias Negativas

- **⚠️ Curva de Aprendizaje**: Equipo necesita aprender conceptos funcionales (mitigado por adopción gradual)
- **⚠️ Verbosidad**: Algunos patrones funcionales son más verbosos que código imperativo (mitigado por características de C# 13)
- **⚠️ Debugging**: Stack traces para pipelines funcionales asíncronos pueden ser complejos (mitigado por herramientas IDE)
- **⚠️ Integración con Terceros**: Algunas librerías esperan excepciones (mitigado por patrón adaptador)

### Consecuencias Neutrales

- **ℹ️ Contratos API**: Contratos de API externa permanecen sin cambios (respuestas HTTP iguales)
- **ℹ️ Capa de Base de Datos**: Consultas Dapper sin cambios, wrapper funcional alrededor de ellas
- **ℹ️ Rendimiento**: Impacto negligible, LanguageExt es zero-allocation donde es posible
- **ℹ️ Tamaño de Código**: Ligeramente más código, pero significativamente más explícito y seguro

---

## Alternativas Consideradas

### Alternativa 1: Continuar con Estilo Imperativo/OOP

**Pros:**

- Sin curva de aprendizaje
- Equipo ya familiarizado
- Patrones estándar de C#

**Contras:**

- Manejo de errores con excepciones es verboso y propenso a errores
- Nulabilidad requiere null-checks constantes
- Más difícil componer flujos complejos
- Más errores en runtime se escapan

**Por qué se rechazó:** No escala bien para equipos grandes y dominios complejos. Manejo de errores se vuelve cada vez más difícil.

### Alternativa 2: Usar F# para Lógica de Negocio

**Pros:**

- F# es funcional-first
- Excelente para modelado de dominio
- Sistema de tipos fuerte

**Contras:**

- Introduce segundo lenguaje al proyecto
- Equipo no familiarizado con F#
- Más difícil contratar desarrolladores
- Divide código en dos lenguajes

**Por qué se rechazó:** Complejidad innecesaria. C# con LanguageExt proporciona 90% de beneficios de F# sin overhead multi-lenguaje.

### Alternativa 3: Usar CSharpFunctionalExtensions

**Pros:**

- Más simple que LanguageExt
- Curva de aprendizaje menor
- Bueno para Either/Option básico

**Contras:**

- Funcionalidad limitada comparado con LanguageExt
- Comunidad más pequeña
- Faltan constructos funcionales avanzados
- Menos probado en batalla

**Por qué se rechazó:** LanguageExt es más comprehensivo y probado en producción.

---

## Notas de Implementación

### Despliegue por Fases

**Fase 1: Servicios Core** (Actual)

- Refactorizar `VacationService` para usar `Either<Error, T>`
- Refactorizar repositorios para usar `Option<T>` para búsquedas
- Actualizar controladores para manejar resultados `Either`

**Fase 2: Infraestructura**

- Envolver operaciones de base de datos en estilo funcional
- Convertir logging de auditoría para usar composición funcional

**Fase 3: Patrones Avanzados**

- Introducir `Validation<T>` para validaciones complejas
- Usar `Try<T>` para operaciones propensas a excepciones
- Explorar mónada `Reader` para inyección de dependencias

### Estrategia de Migración

1. **Adopción gradual**: Empezar con código nuevo, refactorizar código existente incrementalmente
2. **Patrón adaptador**: Envolver código imperativo en wrappers funcionales durante transición
3. **Testing**: Mantener 100% cobertura de tests durante refactorización
4. **Documentación**: Actualizar comentarios de código y ADRs

### Dependencias

- **LanguageExt** v4.4.x (última estable)
- Sin cambios breaking en contratos de API pública
- Tests existentes deben pasar con cambios mínimos

### Timeline

- **Semana 1**: Añadir LanguageExt, refactorizar servicios core
- **Semana 2**: Actualizar tests, verificar toda funcionalidad
- **Semana 3**: Capacitación del equipo en patrones funcionales
- **Continuo**: Aplicar patrones a nuevas características

---

## Decisiones Relacionadas

- [ADR-010](010-orm-vs-micro-orm.md) - ORM vs Micro-ORM (Dapper elegido, complementa estilo funcional)
- [ADR-006](006-implement-idempotency-pattern.md) - Idempotencia (más fácil de implementar con Either)
- [ADR-005](005-use-pessimistic-locking.md) - Pessimistic Locking (wrappers funcionales mejoran claridad)
- [ADR-004](004-3-tier-monolithic-architecture.md) - Arquitectura 3-Tier (estilo funcional en capa de servicio)

---

## Referencias

- [LanguageExt GitHub](https://github.com/louthy/language-ext) - Repositorio oficial
- [LanguageExt Documentation](https://github.com/louthy/language-ext/wiki) - Guías comprehensivas
- [Railway Oriented Programming](https://fsharpforfunandprofit.com/rop/) - Artículo fundacional de Scott Wlaschin
- [Functional C# with LanguageExt](https://github.com/louthy/language-ext/wiki/Thinking-Functionally) - Guía oficial
- [C# Functional Programming](https://enterprisecraftsmanship.com/posts/functional-c-immutability/) - Vladimir Khorikov
- [Domain Modeling Made Functional](https://pragprog.com/titles/swdddf/domain-modeling-made-functional/) - Scott Wlaschin (libro)

---

**Última Actualización:** 2025-10-28
