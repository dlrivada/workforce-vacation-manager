import crypto from 'crypto';
import { QueryRunner } from 'typeorm';
import { AuditEvent } from '../entities/audit-event.entity.js';

/**
 * EN: Service for creating tamper-proof audit trail using blockchain-like chaining
 * EN: Each event includes hash of previous event, making retroactive modifications detectable
 * ES: Servicio para crear registro de auditoría a prueba de manipulación usando encadenamiento tipo blockchain
 * ES: Cada evento incluye hash del evento anterior, haciendo que modificaciones retroactivas sean detectables
 */
export class AuditService {
  /**
   * EN: Records an audit event with cryptographic chaining for tamper detection
   * EN: Chain integrity: Each event's hash includes previous event's hash
   * EN: This prevents silent modification of historical records
   *
   * ES: Registra un evento de auditoría con encadenamiento criptográfico para detección de manipulación
   * ES: Integridad de cadena: El hash de cada evento incluye el hash del evento anterior
   * ES: Esto previene modificación silenciosa de registros históricos
   *
   * @param r - Query runner with active transaction
   * @param ev - Event data (type, traceId, requestId, periodId, deptId, day, data, confidential)
   *
   * @example
   * await AuditService.audit(queryRunner, {
   *   traceId: "trace-123",
   *   requestId: "req-456",
   *   type: "allocation.attempt",
   *   periodId: Buffer.from(...),
   *   deptId: Buffer.from(...),
   *   day: "2025-12-25",
   *   data: { employeeId: "abc", kind: "day" },
   *   confidential: false
   * });
   */
  static async audit(r: QueryRunner, ev: Omit<AuditEvent, 'id' | 'ts' | 'prevHash' | 'entryHash'>) {
    const repo = r.manager.getRepository(AuditEvent);

    // EN: Retrieve last audit event to continue the chain
    // ES: Recuperar último evento de auditoría para continuar la cadena
    const last = await repo.createQueryBuilder('a').orderBy('a.id', 'DESC').limit(1).getOne();

    // EN: Previous hash (all zeros for first event in chain)
    // ES: Hash anterior (todos ceros para el primer evento en la cadena)
    const prev = last?.entryHash ? Buffer.from(last.entryHash) : Buffer.alloc(32, 0);

    // EN: Serialize event data for hashing
    // ES: Serializar datos del evento para hashear
    const payload = Buffer.from(JSON.stringify(ev));

    // EN: Create cryptographic chain: hash(previous_hash + current_event)
    // EN: This ensures any tampering with old records breaks the chain
    // ES: Crear cadena criptográfica: hash(hash_anterior + evento_actual)
    // ES: Esto asegura que cualquier manipulación de registros antiguos rompa la cadena
    const entryHash = crypto
      .createHash('sha256')
      .update(Buffer.concat([prev, payload]))
      .digest();

    // EN: Store event with both previous hash and new entry hash
    // EN: This creates verifiable audit trail for compliance and debugging
    // ES: Almacenar evento con hash anterior y hash de entrada nuevo
    // ES: Esto crea registro de auditoría verificable para cumplimiento y depuración
    await repo.insert({ ...ev, prevHash: prev, entryHash });
  }
}
