import { Entity, PrimaryGeneratedColumn, Column, Index } from 'typeorm';

/**
 * EN: Entity for recording lottery/competition results when multiple employees request same day
 * EN: Stores algorithm version, seed, candidates, and winner for auditability
 *
 * ES: Entidad para registrar resultados de lotería/competencia cuando múltiples empleados solicitan el mismo día
 * ES: Almacena versión de algoritmo, semilla, candidatos y ganador para auditabilidad
 */
@Entity('competition_day')
@Index(['periodId', 'deptId', 'day'], { unique: true })
export class CompetitionDay {
  @PrimaryGeneratedColumn({ type: 'bigint' })
  id!: string;

  /**
   * EN: Vacation period identifier
   * ES: Identificador de período de vacaciones
   */
  @Column({ type: 'binary', length: 16 })
  periodId!: Buffer;

  /**
   * EN: Department identifier
   * ES: Identificador de departamento
   */
  @Column({ type: 'binary', length: 16 })
  deptId!: Buffer;

  /**
   * EN: Day with competition/lottery in ISO format (YYYY-MM-DD)
   * ES: Día con competencia/lotería en formato ISO (YYYY-MM-DD)
   */
  @Column({ type: 'date' })
  day!: string;

  /**
   * EN: Version of lottery algorithm used (for reproducibility)
   * ES: Versión del algoritmo de lotería usado (para reproducibilidad)
   */
  @Column({ type: 'varchar', length: 16 })
  algorithmVersion!: string;

  /**
   * EN: Hash of random seed (for verification without exposing seed)
   * ES: Hash de semilla aleatoria (para verificación sin exponer la semilla)
   */
  @Column({ type: 'varbinary', length: 64 })
  seedHash!: Buffer;

  /**
   * EN: Random seed used (nullable for privacy or revealed later for audits)
   * ES: Semilla aleatoria usada (nullable para privacidad o revelada después para auditorías)
   */
  @Column({ type: 'varbinary', length: 64, nullable: true })
  seed!: Buffer | null;

  /**
   * EN: List of all employee IDs who requested this day (candidates)
   * ES: Lista de todos los IDs de empleados que solicitaron este día (candidatos)
   */
  @Column({ type: 'json' })
  candidates!: any[];

  /**
   * EN: Employee ID who won the lottery
   * ES: ID de empleado que ganó la lotería
   */
  @Column({ type: 'binary', length: 16, nullable: true })
  winnerEmployeeId!: Buffer | null;

  /**
   * EN: List of employees who lost the lottery (for audit purposes)
   * ES: Lista de empleados que perdieron la lotería (para propósitos de auditoría)
   */
  @Column({ type: 'json', nullable: true })
  losers!: any[] | null;

  /**
   * EN: Timestamp when competition was resolved
   * ES: Timestamp cuando la competencia fue resuelta
   */
  @Column({ type: 'datetime', precision: 3, default: () => 'CURRENT_TIMESTAMP(3)' })
  createdAt!: Date;
}
