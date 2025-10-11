# Paralelismo vs Concurrencia en los Pilotos

Última actualización: 8 de octubre de 2025
Idioma: Español

Esta página aclara una confusión recurrente en el proyecto: el piloto .NET aprovecha concurrencia y paralelismo, mientras que el piloto Node.js ofrece concurrencia sin paralelismo en proceso por diseño.

## Definiciones rápidas

- Concurrencia: Capacidad de gestionar múltiples tareas solapadas en el tiempo (intercaladas). Trata de coordinación bajo contención y E/S.
- Paralelismo: Capacidad de ejecutar múltiples tareas exactamente al mismo tiempo en distintos núcleos/hilos.

Ambos pilotos son correctos y robustos bajo concurrencia; difieren en capacidad de paralelismo y aprovechamiento de hardware.

## Comparación de alto nivel

```mermaid
flowchart LR
    N[Piloto Node.js] -->|Concurrencia| C1(Event Loop)
    C1 --> P1[Bloqueos DB + Idempotencia]

    D[Piloto .NET] -->|Concurrencia + Paralelismo| C2(ThreadPool)
    C2 --> P2[Bloqueos DB + Idempotencia]

    classDef good fill:#9f9,stroke:#333,stroke-width:1px;
    classDef warn fill:#ff9,stroke:#333,stroke-width:1px;
    class N,C1,P1 good;
    class D,C2,P2 good;
```

Hechos clave:

- Node.js usa un event loop monohilo por proceso. Puede manejar muchas solicitudes E/S concurrentes, pero trabajo CPU-bound se ejecuta en el hilo principal salvo que se derive a Worker Threads o se escale a múltiples procesos.
- .NET usa un ThreadPool escalable en múltiples núcleos. El trabajo paralelo puede ejecutarse realmente de forma simultánea en un solo proceso.

## Dónde se evidencia en este repositorio

- La corrección en base de datos es idéntica: ambos usan FOR UPDATE SKIP LOCKED, actualizaciones transaccionales y claves de idempotencia. Ver `OVERVIEW.md`.
- .NET registra en el arranque el número de CPUs y los límites del ThreadPool como evidencia de paralelismo en tiempo de ejecución (ver logs de aplicación al inicio).
- Node.js evita intencionadamente índices de rendimiento en DB más allá de constraints funcionales para mantener una línea base sin optimizar; .NET incluye índices ajustados para postureo realista de producción.

## Pistas de observabilidad

Durante pruebas de carga (Artillery):

- Node.js: observa utilización del event loop y aumento de latencia a medida que se satura el único núcleo; uso de CPU cercano a un núcleo, incluso en hosts multi-core.
- .NET: observa utilización de CPU en varios núcleos y la cola del ThreadPool; espera p95 más estable con la misma carga.

```mermaid
sequenceDiagram
    participant C as Generador de Carga
    participant N as API Node
    participant D as API .NET

    C->>N: 500 solicitudes concurrentes
    Note over N: Concurrencia vía event loop<br/>Ejecución en un solo núcleo

    C->>D: 500 solicitudes concurrentes
    Note over D: Concurrencia + Paralelismo<br/>ThreadPool sobre varios núcleos
```

## Implicaciones prácticas

- Throughput: .NET suele sostener mayor throughput bajo contención de CPU gracias al paralelismo.
- Estabilidad de latencia: .NET tiende a tener p95/p99 más planas bajo picos.
- Estrategia de escalado: Node favorece escalado horizontal (múltiples procesos/contenedores) o Worker Threads para tareas CPU-bound; .NET puede escalar verticalmente con núcleos además de horizontalmente.

## Documentos relacionados

- Visión General de Arquitectura: [OVERVIEW.md](./OVERVIEW.md)
- Problemas del Pilot-0: [PILOT0_PROBLEMS.md](./PILOT0_PROBLEMS.md)
- Observabilidad: [../observability/overview.md](../observability/overview.md)
- Benchmarks: [../benchmarks/RESULTADOS_RENDIMIENTO.md](../benchmarks/RESULTADOS_RENDIMIENTO.md)
