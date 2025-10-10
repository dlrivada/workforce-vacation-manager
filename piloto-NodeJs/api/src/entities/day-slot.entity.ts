// entities/day-slot.entity.ts
import { Entity, PrimaryGeneratedColumn, Column } from 'typeorm';

/**
 * EN: Status lifecycle for vacation day slots
 * EN: AVAILABLE → HELD (temporary, 60s timeout) → ALLOCATED (final)
 * EN: HELD slots that timeout automatically become AVAILABLE again
 *
 * ES: Ciclo de vida de estados para slots de día de vacaciones
 * ES: AVAILABLE → HELD (temporal, timeout 60s) → ALLOCATED (final)
 * ES: Los slots HELD que expiran automáticamente vuelven a AVAILABLE
 */
export enum SlotStatus {
  /**
   * EN: Initial state - slot is open and can be allocated
   * ES: Estado inicial - slot está abierto y puede ser asignado
   */
  AVAILABLE = 'AVAILABLE',

  /**
   * EN: Temporary reservation during week allocation (60 second timeout)
   * EN: Prevents partial week allocations if process crashes
   * ES: Reserva temporal durante asignación de semana (timeout 60 segundos)
   * ES: Previene asignaciones de semana parciales si el proceso falla
   */
  HELD = 'HELD',

  /**
   * EN: Final state - slot successfully allocated to employee
   * ES: Estado final - slot exitosamente asignado a empleado
   */
  ALLOCATED = 'ALLOCATED',
}

/**
 * EN: Represents a single vacation slot for a specific day
 * EN: Multiple slots exist per day to allow concurrent vacations (typically 3 per day)
 * EN: Uses pessimistic locking (FOR UPDATE SKIP LOCKED) to prevent race conditions
 *
 * ES: Representa un único slot de vacaciones para un día específico
 * ES: Existen múltiples slots por día para permitir vacaciones concurrentes (típicamente 3 por día)
 * ES: Usa bloqueo pesimista (FOR UPDATE SKIP LOCKED) para prevenir condiciones de carrera
 */
@Entity({ name: 'day_slots' })
export class DaySlot {
  @PrimaryGeneratedColumn('uuid')
  id!: string;

  /**
   * EN: Vacation period identifier (e.g., "2025 Annual Period")
   * EN: Binary format for efficient storage and comparison
   * ES: Identificador de período de vacaciones (ej. "Período Anual 2025")
   * ES: Formato binario para almacenamiento y comparación eficientes
   */
  @Column({ name: 'period_id', type: 'binary', length: 16 })
  periodId!: Buffer;

  /**
   * EN: Department identifier that owns this slot
   * EN: Each department has independent slot pools to prevent cross-department conflicts
   * ES: Identificador de departamento dueño de este slot
   * ES: Cada departamento tiene pools de slots independientes para prevenir conflictos entre departamentos
   */
  @Column({ name: 'dept_id', type: 'binary', length: 16 })
  deptId!: Buffer;

  /**
   * EN: Date for this vacation slot in ISO format (YYYY-MM-DD)
   * ES: Fecha para este slot de vacaciones en formato ISO (YYYY-MM-DD)
   */
  @Column({ type: 'date' })
  day!: string;

  /**
   * EN: Current allocation status of this slot
   * EN: See SlotStatus enum for state transition rules
   * ES: Estado actual de asignación de este slot
   * ES: Ver enum SlotStatus para reglas de transición de estado
   */
  @Column({ type: 'enum', enum: SlotStatus, default: SlotStatus.AVAILABLE })
  status!: SlotStatus;

  /**
   * EN: Employee who reserved or allocated this slot (null if AVAILABLE)
   * EN: Populated immediately when status changes from AVAILABLE
   * ES: Empleado que reservó o asignó este slot (null si AVAILABLE)
   * ES: Se llena inmediatamente cuando el estado cambia desde AVAILABLE
   */
  @Column({ name: 'employee_id', type: 'binary', length: 16, nullable: true })
  employeeId?: Buffer | null;

  /**
   * EN: Expiration timestamp for HELD status (60 seconds from reservation)
   * EN: Used by week allocation to prevent stuck reservations if process crashes
   * EN: Query checks: (status='HELD' AND held_until < NOW(3))
   * EN: NULL for AVAILABLE and ALLOCATED states
   *
   * ES: Timestamp de expiración para estado HELD (60 segundos desde reserva)
   * ES: Usado por asignación de semana para prevenir reservas atascadas si el proceso falla
   * ES: La consulta verifica: (status='HELD' AND held_until < NOW(3))
   * ES: NULL para estados AVAILABLE y ALLOCATED
   */
  @Column({ name: 'held_until', type: 'datetime', precision: 3, nullable: true })
  heldUntil?: Date | null;

  /**
   * EN: Sequential slot number for deterministic allocation order
   * EN: Ensures fair distribution - slots are allocated in order (slot_no 1, 2, 3...)
   * EN: Indexed for fast ORDER BY slot_no queries
   *
   * ES: Número de slot secuencial para orden de asignación determinístico
   * ES: Asegura distribución justa - slots se asignan en orden (slot_no 1, 2, 3...)
   * ES: Indexado para consultas rápidas con ORDER BY slot_no
   */
  @Column({ name: 'slot_no', type: 'int' })
  slotNo!: number;
}
