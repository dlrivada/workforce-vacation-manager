/**
 * UTILIDAD DE BOOTSTRAP (bootstrap.util.ts)
 * =========================================
 *
 * Esta utilidad crea datos de demostración en la base de datos.
 * Es útil para desarrollo y testing, permitiendo tener datos consistentes.
 *
 * CONCEPTOS:
 * - Bootstrap: Proceso de inicialización con datos base
 * - Repository Pattern: Abstracción de TypeORM para acceso a datos
 * - UTC: Tiempo coordinado universal, evita problemas de zona horaria
 * - Batch operations: Procesar múltiples elementos en lotes
 */

import AppDataSource from '../data-source.js';
import { DaySlot, SlotStatus } from '../entities/day-slot.entity.js';
import { DEMO_PERIOD_ID, DEMO_DEPT_ID } from '../config/app.config.js';

/**
 * FUNCIÓN DE BOOTSTRAP AUTOMÁTICO DE SLOTS ANUALES
 * ===============================================
 *
 * Esta función crea automáticamente slots para el año actual y siguiente
 * en el arranque de la aplicación, sin necesidad de parámetros especiales.
 *
 * ¿Cómo funciona?
 * 1. Detecta el año actual del sistema
 * 2. Crea slots para todo el año actual y siguiente (3 slots por día)
 * 3. Evita duplicados si ya existen slots
 * 4. Se ejecuta automáticamente al iniciar la aplicación
 * 5. Solo un worker ejecuta el bootstrap (el primero que adquiere el lock)
 */

let bootstrapExecuted = false;

export async function bootstrapYearlySlots() {
  // Evitar ejecuciones concurrentes desde múltiples workers
  if (bootstrapExecuted) {
    return;
  }
  bootstrapExecuted = true;

  const repo = AppDataSource.getRepository(DaySlot);

  // Convertir los IDs constantes de hex a Buffer
  const period = Buffer.from(DEMO_PERIOD_ID, 'hex');
  const dept = Buffer.from(DEMO_DEPT_ID, 'hex');

  const slotsPerDay = 3; // Máximo 3 empleados por día

  // Obtener año actual del sistema
  const currentYear = new Date().getFullYear();
  const nextYear = currentYear + 1;

  console.log(`🗓️ Bootstrapping slots for years ${currentYear} and ${nextYear}...`);

  // Verificar si ya hay suficientes slots para ambos años (evitar duplicados)
  const startOfCurrentYear = `${currentYear}-01-01`;
  const endOfNextYear = `${nextYear}-12-31`;

  const existingCount = await repo
    .createQueryBuilder('slot')
    .where('slot.period_id = :periodId', { periodId: period })
    .andWhere('slot.dept_id = :deptId', { deptId: dept })
    .andWhere('slot.day >= :startOfYear', { startOfYear: startOfCurrentYear })
    .andWhere('slot.day <= :endOfYear', { endOfYear: endOfNextYear })
    .getCount();

  const daysInCurrentYear = Math.round(
    (Date.UTC(currentYear + 1, 0, 1) - Date.UTC(currentYear, 0, 1)) / (24 * 60 * 60 * 1000)
  );
  const daysInNextYear = Math.round(
    (Date.UTC(nextYear + 1, 0, 1) - Date.UTC(nextYear, 0, 1)) / (24 * 60 * 60 * 1000)
  );
  const expectedCount = slotsPerDay * (daysInCurrentYear + daysInNextYear);

  if (existingCount >= expectedCount) {
    console.log(
      `✅ Found expected ${existingCount} slots for years ${currentYear}-${nextYear}, skipping bootstrap`
    );
    return;
  }

  if (existingCount > 0) {
    console.log(
      `⚠️  Found only ${existingCount}/${expectedCount} slots for years ${currentYear}-${nextYear}. Regenerating dataset...`
    );

    await repo
      .createQueryBuilder()
      .delete()
      .where('period_id = :periodId', { periodId: period })
      .andWhere('dept_id = :deptId', { deptId: dept })
      .andWhere('day >= :startOfYear', { startOfYear: startOfCurrentYear })
      .andWhere('day <= :endOfYear', { endOfYear: endOfNextYear })
      .execute();
  }
  let totalSlots = 0;

  // Generar slots para ambos años
  for (const year of [currentYear, nextYear]) {
    console.log(`📅 Creating slots for year ${year}...`);

    // Desde el 1 de enero hasta el 31 de diciembre
    const startDate = new Date(Date.UTC(year, 0, 1)); // 1 de enero
    const endDate = new Date(Date.UTC(year, 11, 31)); // 31 de diciembre

    const slotsToInsert: Partial<DaySlot>[] = [];

    for (let date = new Date(startDate); date <= endDate; date.setUTCDate(date.getUTCDate() + 1)) {
      const day = date.toISOString().slice(0, 10); // YYYY-MM-DD

      // Crear 3 slots por día
      for (let slotNo = 1; slotNo <= slotsPerDay; slotNo++) {
        slotsToInsert.push({
          periodId: period,
          deptId: dept,
          day,
          slotNo,
          status: SlotStatus.AVAILABLE,
        });
      }
    }

    // Insertar en lotes para mejor rendimiento
    const batchSize = 1000;
    for (let i = 0; i < slotsToInsert.length; i += batchSize) {
      const batch = slotsToInsert.slice(i, i + batchSize);
      await repo.insert(batch);
      totalSlots += batch.length;
    }
    console.log(`   ✅ Year ${year} completed`);
  }

  console.log(
    `🎉 Successfully bootstrapped ${totalSlots} vacation slots for years ${currentYear}-${nextYear}`
  );
}

/**
 * FUNCIÓN DE CREACIÓN DE DATOS DE DEMOSTRACIÓN (LEGACY)
 * ====================================================
 *
 * Esta función crea slots de vacaciones para los próximos 45 días
 * con 3 slots disponibles por día. Mantenida para compatibilidad.
 */
export async function bootstrapDemoData() {
  // ============================
  // 1. CONEXIÓN A BASE DE DATOS
  // ============================
  console.log('🔌 Inicializando conexión a base de datos...');
  await AppDataSource.initialize();

  // Obtener el repositorio de DaySlot (abstracción de TypeORM para esta tabla)
  const repo = AppDataSource.getRepository(DaySlot);

  // ============================
  // 2. PREPARACIÓN DE DATOS
  // ============================
  // Convertir los IDs constantes de hex a Buffer (formato binario)
  // Los almacenamos como BINARY(16) en MySQL para eficiencia
  const period = Buffer.from(DEMO_PERIOD_ID, 'hex');
  const dept = Buffer.from(DEMO_DEPT_ID, 'hex');

  // Usar la fecha actual como punto de partida
  const today = new Date();

  console.log('📅 Creando slots de demostración...');
  console.log(`   Período: ${DEMO_PERIOD_ID}`);
  console.log(`   Departamento: ${DEMO_DEPT_ID}`);
  console.log(
    `   Rango: ${today.toISOString().slice(0, 10)} a ${new Date(today.getTime() + 45 * 24 * 60 * 60 * 1000).toISOString().slice(0, 10)}`
  );

  // ============================
  // 3. GENERACIÓN DE SLOTS
  // ============================
  // Crear slots para los próximos 45 días
  for (let d = 0; d < 45; d++) {
    // ============================
    // 3.1. CÁLCULO DE FECHA
    // ============================
    // Crear fecha en UTC para evitar problemas de zona horaria
    // Sumamos 'd' días a la fecha actual
    const date = new Date(
      Date.UTC(today.getUTCFullYear(), today.getUTCMonth(), today.getUTCDate() + d)
    );

    // Convertir a formato ISO (YYYY-MM-DD)
    const day = date.toISOString().slice(0, 10);

    // ============================
    // 3.2. CREACIÓN DE SLOTS POR DÍA
    // ============================
    // Crear 3 slots por día (representan diferentes turnos o equipos)
    for (let s = 0; s < 3; s++) {
      await repo.insert({
        periodId: period, // ID del período de vacaciones
        deptId: dept, // ID del departamento
        day, // Fecha en formato YYYY-MM-DD
        slotNo: s, // Número de slot (0, 1, 2)
        status: SlotStatus.AVAILABLE, // Estado inicial: disponible
      });
    }

    // Mostrar progreso cada 10 días
    if ((d + 1) % 10 === 0) {
      console.log(`   ✅ Procesados ${d + 1}/45 días...`);
    }
  }

  // ============================
  // 4. FINALIZACIÓN
  // ============================
  console.log('✅ Slots de demostración creados exitosamente!');
  console.log(`   Total creados: ${45 * 3} slots (45 días × 3 slots por día)`);

  // Cerrar la conexión a la base de datos
  // Importante: siempre cerrar conexiones cuando terminemos
  await AppDataSource.destroy();
  console.log('🔌 Conexión a base de datos cerrada');
}
