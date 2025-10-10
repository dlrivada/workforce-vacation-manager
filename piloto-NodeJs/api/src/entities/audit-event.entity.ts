import { Entity, PrimaryGeneratedColumn, Column } from 'typeorm';
import { Buffer } from 'buffer';

/**
 * EN: Audit event entity for immutable audit trail
 * EN: Each event is cryptographically linked to previous event via hash chain
 * EN: This prevents tampering with historical audit records
 *
 * ES: Entidad de evento de auditoría para registro de auditoría inmutable
 * ES: Cada evento está criptográficamente vinculado al evento anterior vía cadena de hash
 * ES: Esto previene manipulación de registros históricos de auditoría
 */
@Entity('audit_events')
export class AuditEvent {
  @PrimaryGeneratedColumn({ type: 'bigint' })
  id!: string;

  /**
   * EN: Timestamp when event was recorded (millisecond precision)
   * ES: Timestamp cuando el evento fue registrado (precisión de milisegundos)
   */
  @Column({ type: 'datetime', precision: 3, default: () => 'CURRENT_TIMESTAMP(3)' })
  ts!: Date;

  /**
   * EN: Trace ID for distributed tracing across services
   * ES: Trace ID para rastreo distribuido entre servicios
   */
  @Column({ type: 'varchar', length: 36 })
  traceId!: string;

  /**
   * EN: Unique request ID for this specific operation
   * ES: Request ID único para esta operación específica
   */
  @Column({ type: 'varchar', length: 36 })
  requestId!: string;

  /**
   * EN: Vacation period identifier (nullable for non-allocation events)
   * ES: Identificador de período de vacaciones (nullable para eventos que no son de asignación)
   */
  @Column({ type: 'binary', length: 16, nullable: true })
  periodId!: Buffer | null;

  /**
   * EN: Department identifier (nullable for non-allocation events)
   * ES: Identificador de departamento (nullable para eventos que no son de asignación)
   */
  @Column({ type: 'binary', length: 16, nullable: true })
  deptId!: Buffer | null;

  /**
   * EN: Day being allocated (nullable for non-day-specific events)
   * ES: Día siendo asignado (nullable para eventos que no son específicos de día)
   */
  @Column({ type: 'date', nullable: true })
  day!: string | null;

  /**
   * EN: Event type (e.g. "allocation.attempt", "allocation.result")
   * ES: Tipo de evento (ej. "allocation.attempt", "allocation.result")
   */
  @Column({ type: 'varchar', length: 48 })
  type!: string;

  /**
   * EN: Event data payload (JSON format for flexibility)
   * ES: Payload de datos del evento (formato JSON para flexibilidad)
   */
  @Column({ type: 'json' })
  data!: any;

  /**
   * EN: Hash of previous audit event (for blockchain-like chain integrity)
   * EN: First event has all-zeros prevHash
   * ES: Hash del evento de auditoría anterior (para integridad de cadena tipo blockchain)
   * ES: Primer evento tiene prevHash de todos ceros
   */
  @Column({ type: 'varbinary', length: 32, nullable: true })
  prevHash!: Buffer | null;

  /**
   * EN: Hash of this event including prevHash (SHA-256)
   * EN: Used to detect tampering with audit trail
   * ES: Hash de este evento incluyendo prevHash (SHA-256)
   * ES: Usado para detectar manipulación del registro de auditoría
   */
  @Column({ type: 'varbinary', length: 32, nullable: true })
  entryHash!: Buffer | null;

  /**
   * EN: Flag for confidential events (e.g., contains PII)
   * ES: Bandera para eventos confidenciales (ej. contiene PII)
   */
  @Column({ type: 'boolean', default: false })
  confidential!: boolean;
}
