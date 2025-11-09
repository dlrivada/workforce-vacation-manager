# ADR-023: Patrón CQRS para Separación Command/Query

**Estado:** Aceptado

**Fecha:** 2025-01-22

**Decisores:** Tech Lead, Desarrollador Senior .NET

**Historia Técnica:** Refactorización de piloto-Net para mejorar mantenibilidad y facilidad de testing

---

## Contexto

La implementación de piloto-Net necesitaba una separación clara entre operaciones que cambian estado (commands) y operaciones que leen estado (queries). La implementación inicial mezclaba estas responsabilidades, dificultando:

- Testear lógica de negocio de forma aislada
- Aplicar reglas de validación diferentes para lecturas vs escrituras
- Optimizar operaciones de lectura y escritura de forma independiente
- Razonar sobre efectos secundarios

Fuerzas en juego:

- **Requisitos de negocio**: Reglas de validación complejas para solicitudes de asignación de vacaciones
- **Restricciones técnicas**: Necesidad de manejo explícito de errores y pipelines de validación
- **Requisitos de rendimiento**: Diferentes estrategias de optimización para lecturas vs escrituras
- **Capacidades del equipo**: Equipo familiarizado con conceptos de programación funcional
- **Mantenibilidad**: Separación clara de responsabilidades reduce carga cognitiva

---

## Decisión

Adoptar el patrón CQRS (Command Query Responsibility Segregation) en piloto-Net con la siguiente estructura:

**Commands (Operaciones de Escritura):**

- `AllocateDayCommand` - Solicitar un día de vacaciones
- `AllocateWeekCommand` - Solicitar una semana completa de vacaciones
- Los commands son records inmutables
- Los commands contienen todos los datos necesarios para la operación
- Los commands retornan `Either<Error, SuccessResult>` para railway-oriented programming

**Queries (Operaciones de Lectura):**

- `GetDayAllocationsQuery` - Recuperar asignaciones de un día específico
- `GetAuditTrailQuery` - Recuperar eventos de auditoría
- `GetStatsQuery` - Recuperar estadísticas del sistema
- Las queries nunca modifican estado
- Las queries pueden optimizarse diferente a los commands

**Handlers:**

- Cada command/query tiene un handler dedicado
- Los handlers se registran en el contenedor DI
- Los handlers contienen lógica de negocio pura
- Los handlers son decorados para cross-cutting concerns (validación, auditoría, retry)

**Detalles de Implementación:**

- Commands y queries definidos en directorio `src/Api/CQRS/`
- Handlers en `src/Api/CQRS/Handlers/`
- `Either<Error, T>` de LanguageExt para manejo explícito de errores
- Scrutor para registro automático de handlers

---

## Consecuencias

### Consecuencias Positivas

- **Mejor Testabilidad**: Los handlers pueden testearse en completo aislamiento con dependencias mockeadas
- **Separación Clara**: Los desarrolladores saben inmediatamente si una operación tiene efectos secundarios
- **Validación Más Fácil**: Diferentes reglas de validación para commands vs queries
- **Mejor Documentación**: Nombres de commands/queries son auto-documentados
- **Patrón Decorator**: Fácil añadir cross-cutting concerns (logging, validación, retry, caching)
- **Type Safety**: El compilador fuerza uso correcto de commands y queries

### Consecuencias Negativas

- **Más Archivos**: Cada operación requiere command/query + handler (mitigado por organización clara)
- **Curva de Aprendizaje**: El equipo necesita entender el patrón CQRS (mitigado por buena documentación)
- **Indirección**: Capa extra entre endpoint y lógica de negocio (beneficio supera el costo)

### Consecuencias Neutrales

- **Boilerplate**: Algo de estructura repetitiva en handlers (mitigado por patrones consistentes)
- **Registro DI**: Necesidad de registrar handlers en contenedor DI (automatizado con Scrutor)

---

## Alternativas Consideradas

### Alternativa 1: Capa de Servicio Tradicional

**Pros:**

- Estructura más simple con menos archivos
- Patrón familiar para la mayoría de desarrolladores
- Menos código boilerplate

**Cons:**

- Commands y queries mezclados en las mismas clases de servicio
- Más difícil aplicar diferentes reglas de validación
- Difícil optimizar lecturas vs escrituras de forma independiente
- Efectos secundarios no inmediatamente obvios

**Por qué se rechazó:** Mezclar commands y queries reduce claridad y dificulta testing

### Alternativa 2: Event Sourcing con CQRS

**Pros:**

- Audit trail completo de forma natural
- Time travel debugging
- Mejor escalabilidad para cargas read-heavy

**Cons:**

- Complejidad mucho mayor
- Infraestructura de event store requerida
- Excesivo para el tamaño de este proyecto
- Curva de aprendizaje más pronunciada

**Por qué se rechazó:** Demasiado complejo para un proyecto piloto comparando tech stacks

### Alternativa 3: Librería MediatR

**Pros:**

- Librería .NET estándar de la industria para CQRS
- Ecosistema rico y comunidad
- Pipeline behaviors incorporados

**Cons:**

- Dependencia externa para un patrón que podemos implementar de forma simple
- Añade complejidad que no necesitamos
- No compatible con enfoque funcional de LanguageExt

**Por qué se rechazó:** Podemos implementar patrón CQRS manualmente con mejor integración con LanguageExt

---

## Notas de Implementación

- Creada estructura de directorio `CQRS/` con subdirectorios `Commands/`, `Queries/` y `Handlers/`
- Todos los commands son C# records inmutables
- Los handlers retornan `Either<Error, T>` para railway-oriented programming
- Los handlers se registran automáticamente usando escaneo de ensamblados con Scrutor
- Los decoradores se aplican en orden: Validation → Retry → Auditing → Rate Limiting
- 100% de cobertura de tests en todos los handlers (55 tests unitarios para handlers)
- Los contract tests verifican estructura de commands/queries

**Timeline:**

- Día 1-2: Definir estructura de command/query e interfaces base
- Día 3-4: Implementar handlers con lógica de negocio
- Día 5-6: Añadir decoradores para cross-cutting concerns
- Día 7: Escribir tests comprehensivos

**Dependencias:**

- [ADR-014](014-adopt-languageext-functional-programming.md) - LanguageExt para Either<Error, T>
- [ADR-016](016-scrutor-decorator-pattern.md) - Scrutor para registro de decoradores

---

## Decisiones Relacionadas

- [ADR-014](014-adopt-languageext-functional-programming.md) - Programación funcional habilita railway-oriented programming
- [ADR-016](016-scrutor-decorator-pattern.md) - Decoradores para cross-cutting concerns en handlers
- [ADR-017](017-fscheck-property-based-testing.md) - Tests basados en propiedades verifican invariantes de commands/queries

---

## Referencias

- [Documentación del Patrón CQRS](../architecture/PATRON_CQRS.md)
- [Martin Fowler - CQRS](https://martinfowler.com/bliki/CQRS.html)
- [Microsoft CQRS Guidance](https://docs.microsoft.com/en-us/azure/architecture/patterns/cqrs)
- [LanguageExt Railway-Oriented Programming](../guides/LANGUAGEEXT_AVANZADO.md)
