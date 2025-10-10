import { Entity, PrimaryGeneratedColumn, Column, Index, CreateDateColumn } from 'typeorm';

/**
 * EN: Stores processed request results to ensure idempotent API behavior
 * EN: Prevents duplicate allocations when clients retry requests due to network issues
 * EN: Pattern: Client generates unique key → API checks if already processed → Returns cached result
 *
 * ES: Almacena resultados de solicitudes procesadas para asegurar comportamiento idempotente de API
 * ES: Previene asignaciones duplicadas cuando clientes reintentan solicitudes por problemas de red
 * ES: Patrón: Cliente genera clave única → API verifica si ya se procesó → Retorna resultado en caché
 *
 * @example
 * // Client retries same request with same idempotency key
 * POST /requests/day
 * X-Idempotency-Key: "abc123-retry1"
 *
 * // First attempt: processes allocation, saves result
 * // Retry attempts: returns saved result without re-allocating
 */
@Entity({ name: 'idempotency_keys' })
@Index(['scope', 'key'], { unique: true })
export class IdempotencyKey {
  @PrimaryGeneratedColumn({ type: 'int' })
  id!: number;

  /**
   * EN: Operation scope to namespace keys (e.g., "alloc-day", "alloc-week")
   * EN: Prevents key collision between different API operations
   * ES: Ámbito de operación para separar claves por namespace (ej. "alloc-day", "alloc-week")
   * ES: Previene colisión de claves entre diferentes operaciones de API
   */
  @Column({ type: 'varchar', length: 64 })
  scope!: string;

  /**
   * EN: Unique client-provided idempotency key (UUID or similar)
   * EN: Combined with scope forms unique constraint
   * ES: Clave de idempotencia única provista por cliente (UUID o similar)
   * ES: Combinada con scope forma constraint único
   */
  @Column({ type: 'varchar', length: 128 })
  key!: string;

  /**
   * EN: HTTP status code from original response (200, 409, etc.)
   * EN: Allows replaying exact same response on retry
   * ES: Código de estado HTTP de respuesta original (200, 409, etc.)
   * ES: Permite reproducir exactamente la misma respuesta en reintento
   */
  @Column({ type: 'int', nullable: true })
  statusCode?: number | null;

  /**
   * EN: Cached response body from original request
   * EN: JSON format allows returning complex allocation results
   * EN: Example: { status: "SUCCESS", day: "2025-12-25", slotId: 123 }
   * ES: Cuerpo de respuesta en caché de solicitud original
   * ES: Formato JSON permite retornar resultados de asignación complejos
   * ES: Ejemplo: { status: "SUCCESS", day: "2025-12-25", slotId: 123 }
   */
  @Column({ type: 'json', nullable: true })
  responseJson?: unknown;

  /**
   * EN: Timestamp when this key was first processed
   * EN: Useful for debugging and for purging old keys (optional cleanup job)
   * ES: Timestamp de cuando esta clave fue procesada por primera vez
   * ES: Útil para depuración y para purgar claves antiguas (trabajo de limpieza opcional)
   */
  @CreateDateColumn({ type: 'datetime', precision: 3, default: () => 'CURRENT_TIMESTAMP(3)' })
  createdAt!: Date;
}
