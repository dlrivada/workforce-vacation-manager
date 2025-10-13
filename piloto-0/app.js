/**
 * EN: Pilot 0 (legacy, “realistic”) — Node.js + MongoDB + Pug, NO capacity check on write.
 * ES: Piloto 0 (heredado, “realista”) — Node.js + MongoDB + Pug, SIN control de cupo en escritura.
 *
 * EN: Educational purpose: reproduce original issues (overbooking, no idempotency, partial week writes,
 *     no transactions/locks, magic numbers).
 * ES: Propósito didáctico: reproducir los problemas del sistema original (sobrecupo, falta de idempotencia,
 *     operaciones parciales en semanas, ausencia de transacciones/locks, números mágicos).
 */

const express = require('express');
const { MongoClient } = require('mongodb');
const bodyParser = require('body-parser');
const swaggerUi = require('swagger-ui-express');
const fs = require('fs');
const path = require('path');

// ========================================
// OBSERVABILITY ADDITION - START
// EN: Added for benchmarking purposes only
// This was NOT in the original legacy code
// ES: Añadido solo con fines de benchmarking
// No estaba en el código heredado original
// ========================================
const observability = require('./observability-metrics');
// ========================================
// OBSERVABILITY ADDITION - END
// ========================================

const app = express();

// EN: Pug view engine for a minimal manual inspection.
// ES: Configuración de vistas Pug para una inspección mínima.
app.set('view engine', 'pug');
app.set('views', __dirname + '/views');

// EN: Env/config (intentionally simple with defaults).
// ES: Dependencias/entorno (intencionadamente simples y con valores por defecto).
const MONGO_URI = process.env.MONGO || 'mongodb://mongo:27017';
const DB_NAME = process.env.DB_NAME || 'legacy_vacations_v2';
const PORT = parseInt(process.env.PORT || '3001', 10);
const STRICT = process.env.LEGACY_STRICT_TEST === '1';

// EN: Fake periods/departments. In real systems they would come from HR.
// ES: Períodos/departamentos “de pega”. En un sistema real vendrían de RRHH.
const PERIODS = ['2024', '2025', '2026'];
const DEFAULT_PERIOD = '2026';
const DEPARTMENTS = ['engineering', 'hr', 'sales', 'marketing', 'finance'];

// EN: Guaranteed weeks (to reliably test full-week requests under stress).
// ES: Semanas garantizadas (para poder probar semana completa en estrés).
const GUARANTEED_WEEKS_PER_DEPT = parseInt(process.env.GUARANTEED_WEEKS_PER_DEPT || '3', 10);
const GUARANTEED_WEEK_CAP = parseInt(process.env.GUARANTEED_WEEK_CAP || '4', 10); // cap mínimo para los 7 días
const BOOTSTRAP_DAYS = parseInt(process.env.BOOTSTRAP_DAYS || '90', 10); // rango de días a sembrar

// EN: Simple JSON middleware (no validation / no schemas).
// ES: Middleware JSON simple (sin validaciones / esquemas).
app.use(bodyParser.json());

// ========================================
// OBSERVABILITY ADDITION - START
// EN: Metrics middleware to track all HTTP requests
// ES: Middleware de métricas para rastrear todas las peticiones HTTP
// ========================================
app.use(observability.metricsMiddleware);
// ========================================
// OBSERVABILITY ADDITION - END
// ========================================

// EN: Ad-hoc employee→department mapping (demo only).
// ES: Asignación “ad hoc” empleado→departamento (solo para demo).
function getDeptForEmployee(employeeId) {
  // EN: Fixed mapping to keep pilot simple.
  // ES: Mapeo fijo para no complicar el piloto.
  const map = { emp1: 'engineering', emp2: 'hr', emp3: 'sales', emp4: 'marketing', emp5: 'finance' };
  return map[employeeId] || 'engineering';
}

(async function main() {
  // EN: MongoDB connection (no special pools, no tuned timeouts).
  // ES: Conexión a MongoDB (sin pools específicos, sin timeouts ajustados).
  const client = new MongoClient(MONGO_URI);
  await client.connect();
  const db = client.db(DB_NAME);

  try {
    // EN: Minimal collections. No real indexes or strict constraints.
    // ES: Colecciones mínimas. No hay índices ni restricciones “de verdad”.
    await db.createCollection('employees').catch(() => {});
    await db.createCollection('dept_caps').catch(() => {}); // ES/EN: reference-only caps (NOT enforced at write time)
    await db.createCollection('requests').catch(() => {});
    await db.createCollection('audit').catch(() => {});
    await db.createCollection('guaranteed_weeks').catch(() => {}); // ES/EN: guaranteed full-week windows

    // EN: CLI “bootstrap” support to seed demo data.
    // ES: Soporte de “bootstrap” por CLI para poblar datos demo.
    if (process.argv.includes('--bootstrap')) {
      await seedDemoData(db);
      // EN: Exit after bootstrap, just like the legacy app did.
      // ES: Salimos tras el bootstrap, tal y como hacía el legado.
      process.exit(0);
    }

    // ========================================
    // OBSERVABILITY ADDITION - START
    // EN: Health and metrics endpoints for monitoring
    // ES: Endpoints de salud y métricas para monitoreo
    // ========================================
    app.get('/health', observability.healthHandler);
    app.get('/metrics', observability.metricsHandler);

    // ========================================
    // SWAGGER UI - START
    // EN: API documentation with Swagger UI
    // ES: Documentación de API con Swagger UI
    // ========================================
    const swaggerDocument = JSON.parse(
      fs.readFileSync(path.join(__dirname, 'api-specification.json'), 'utf8')
    );

    // EN: Serve Swagger UI at /api-docs
    // ES: Servir Swagger UI en /api-docs
    app.use('/api-docs', swaggerUi.serve);
    app.get('/api-docs', swaggerUi.setup(swaggerDocument, {
  customSiteTitle: 'Vacation API - Piloto-0 (Baseline)',
      customCss: '.swagger-ui .topbar { display: none }'
    }));

    // EN: Serve raw OpenAPI spec at /api-docs/json
    // ES: Servir especificación OpenAPI en crudo en /api-docs/json
    app.get('/api-docs/json', (_req, res) => {
      res.json(swaggerDocument);
    });
    // ========================================
    // SWAGGER UI - END
    // ========================================

    // EN: Endpoint to reset testing data
    // ES: Endpoint para resetear datos de testing
    app.post('/admin/bootstrap', async (_req, res) => {
      try {
        // EN: Clear test data from test period
        // ES: Limpiar datos de prueba del período de test
        await db.collection('employees').updateMany(
          {},
          { $set: { vacations: [] } }
        );
        await db.collection('requests').deleteMany({});

        res.json({ success: true, message: "Database reset for testing" });
      } catch (error) {
        res.status(500).json({
          success: false,
          message: "Bootstrap failed",
          error: error.message
        });
      }
    });
    // ========================================
    // OBSERVABILITY ADDITION - END
    // ========================================

    // EN: Very simple home (shows reference caps for the default period).
    // ES: Página de inicio muy simple (muestra cupos de referencia del período por defecto).
    app.get('/', async (_req, res) => {
      // EN: Show a small subset to avoid flooding the page.
      // ES: Mostramos solo un subconjunto para no inundar la página.
      const caps = await db.collection('dept_caps').find({ period: DEFAULT_PERIOD }).limit(50).toArray();
      res.render('index', { caps });
    });

    // EN: Route for main application with Worker/HR/Admin tabs
    // ES: Ruta para la aplicación principal con tabs Worker/HR/Admin
    app.get('/app', (_req, res) => {
      res.render('app');
    });

    // EN: Legacy (intentionally flawed) endpoint:
    //     - Appends vacations into the employee document.
    //     - No per-day/department capacity check.
    //     - No idempotency (duplicates possible).
    //     - Week writes 7 days one by one (mid-way failures leave partial state).
    //
    // ES: Endpoint heredado (intencionadamente defectuoso):
    //     - Escribe vacaciones dentro del documento del empleado.
    //     - No comprueba cupos por día/departamento.
    //     - No hay idempotencia (repetidos posibles).
    //     - La semana escribe 7 días uno a uno (si falla a mitad, queda parcial).
    app.post('/request', async (req, res) => {
      const b = req.body || {};
      const type = b.type || 'day'; // ES/EN: default to 'day' if missing
      const employeeId = b.employeeId || 'emp1';
      const period = b.period || DEFAULT_PERIOD;
      const dept = getDeptForEmployee(employeeId);

      // EN: Store raw request (no dedupe).
      // ES: Registramos la petición cruda (sin deduplicación).
      await db.collection('requests').insertOne({ raw: b, ts: new Date() });

      try {
        if (type === 'day') {
          if (STRICT && !b.day) return res.status(400).json({ error: 'missing day' });

          // ========================================
          // OBSERVABILITY ADDITION - Detect duplicate allocations (lack of idempotency)
          // ========================================
          // EN: Check if this employee already has this day allocated (detects duplicates due to lack of idempotency)
          // ES: Verificar si este empleado ya tiene este día asignado (detecta duplicados por falta de idempotencia)
          const existingAllocation = await db.collection('employees').findOne({
            employeeId,
            'vacations.day': b.day,
            'vacations.period': period
          });

          if (existingAllocation) {
            // EN: This employee already has this day - duplicate caused by lack of idempotency
            // ES: Este empleado ya tiene este día - es un duplicado causado por falta de idempotencia
            observability.metrics.allocationErrors.inc({ type: 'duplicate_idempotency', pilot: 'legacy' });
            console.log(`[OBSERVABILITY] Duplicate allocation detected for ${employeeId} on ${b.day}`);
          }
          // ========================================
          // OBSERVABILITY ADDITION - END
          // ========================================

          // EN: 1) Direct write into employee doc (no transaction, no idempotency).
          // ES: 1) Escritura directa en el documento del empleado (sin transacción, sin idempotencia).
          await db.collection('employees').updateOne(
            { employeeId },
            { $push: { vacations: { day: b.day, period, dept } }, $setOnInsert: { dept } },
            { upsert: true }
          );

          // EN: 2) Minimal audit (not chained, not WORM).
          // ES: 2) Auditoría mínima (no encadenada, no WORM).
          await db.collection('audit').insertOne({
            event: 'alloc_day_legacy',
            data: { employeeId, day: b.day, period, dept },
            ts: new Date()
          });

          // EN: 3) Success (even if it will cause overbooking under concurrency).
          // ES: 3) Éxito (aunque pueda generar sobrecupo en concurrencia).
          return res.status(200).json({ status: 'SUCCESS_LEGACY_APPEND', employeeId, day: b.day });
        }

        if (type === 'week') {
          if (STRICT && !b.startDay) return res.status(400).json({ error: 'missing startDay' });

          // ========================================
          // EN: Week allocation (LEGACY ANTI-PATTERN):
          //     1) CHECK-THEN-WRITE in two separate steps, no transaction, no locks.
          //     2) Under concurrency, a race can occur BETWEEN the check and the writes,
          //        causing overbooking and NO rollback/compensation.
          // ES: Asignación de semana (ANTI-PATRÓN LEGADO):
          //     1) COMPROBAR-Y-LUEGO-ESCRIBIR en dos pasos separados, sin transacción ni locks.
          //     2) Bajo alta concurrencia, puede haber carrera ENTRE la consulta y las escrituras,
          //        provocando sobrecupo y SIN rollback/compensación.
          // ========================================

          const start = new Date(b.startDay);
          const days = [];
          for (let i = 0; i < 7; i++) {
            const d = new Date(start);
            d.setDate(start.getDate() + i);
            days.push(d.toISOString().slice(0, 10));
          }

          // Step 1: CHECK capacity snapshot (non-atomic, racy)
          // Paso 1: COMPROBAR capacidad en snapshot (no atómico, propenso a carrera)
          const caps = await db.collection('dept_caps')
            .find({ period, dept, day: { $in: days } })
            .project({ _id: 0, day: 1, cap: 1 })
            .toArray();
          const capByDay = new Map(caps.map(c => [c.day, c.cap]));

          const countsAgg = await db.collection('employees').aggregate([
            { $unwind: '$vacations' },
            { $match: { 'vacations.period': period, 'vacations.dept': dept, 'vacations.day': { $in: days } } },
            { $group: { _id: '$vacations.day', count: { $sum: 1 } } }
          ]).toArray();
          const countByDay = new Map(countsAgg.map(a => [a._id, a.count]));

          // Determine availability based on snapshot
          const unavailable = [];
          for (const day of days) {
            const cap = capByDay.has(day) ? capByDay.get(day) : Infinity; // no cap => treat as unlimited
            const cnt = countByDay.get(day) || 0;
            if (cnt >= cap) {
              unavailable.push({ day, cap, count: cnt });
            }
          }

          if (unavailable.length > 0) {
            // Fail early if snapshot already shows no capacity on any day
            await db.collection('audit').insertOne({
              event: 'alloc_week_legacy_check_failed',
              data: { employeeId, startDay: b.startDay, period, dept, days, unavailable },
              ts: new Date()
            });
            return res.status(409).json({
              status: 'CONFLICT_CAPACITY_SNAPSHOT',
              error: 'Week capacity not available for one or more days',
              details: unavailable
            });
          }

          // Step 2: WRITE reservations (non-atomic relative to other writers)
          // Paso 2: ESCRIBIR reservas (no atómico respecto a otros escritores)
          const claimed = [];
          for (const dayStr of days) {
            await db.collection('employees').updateOne(
              { employeeId },
              { $push: { vacations: { day: dayStr, period, dept } }, $setOnInsert: { dept } },
              { upsert: true }
            );
            claimed.push(dayStr);
          }

          // Minimal audit of what we attempted with snapshot data (still racy)
          await db.collection('audit').insertOne({
            event: 'alloc_week_legacy_check_then_write',
            data: { employeeId, startDay: b.startDay, period, dept, claimed, snapshotCap: caps, snapshotCounts: countsAgg },
            ts: new Date()
          });

          return res.status(200).json({ status: 'SUCCESS_WEEK_LEGACY_CHECK_THEN_WRITE', employeeId, claimed });
        }

        // EN: Unknown types → 400.
        // ES: Tipos desconocidos → 400.
        return res.status(400).json({ error: 'bad type' });
      } catch (e) {
        // EN: Poor error handling (hides details).
        // ES: Manejo de errores pobre (ocultando detalles).
        console.error('ERR', e);
        return res.status(500).json({ error: 'internal' });
      }
    });

    // EN: List guaranteed full-week windows (for Artillery to pick valid dates).
    // ES: Lista de semanas garantizadas (para que Artillery elija fechas válidas).
    app.get('/admin/guaranteed-weeks', async (req, res) => {
      const period = (req.query.period || DEFAULT_PERIOD).toString();
      const dept = req.query.dept ? req.query.dept.toString() : undefined;

      const q = { period };
      if (dept) q.dept = dept;

      const weeks = await db.collection('guaranteed_weeks')
        .find(q)
        .project({ _id: 0 })
        .sort({ period: 1, dept: 1, startDay: 1 })
        .toArray();

      res.json({ period, count: weeks.length, weeks });
    });

    // EN: “After-the-fact” overbooking report:
    //     - Counts vacations per day and compares against dept_caps.
    //     - If count > cap → overbooking.
    //
    // ES: Informe “a posteriori” para ver sobrecupos:
    //     - Cuenta cuántas vacaciones hay por día y las compara con dept_caps.
    //     - Si count > cap → sobrecupo.
    app.get('/admin/overbookings', async (req, res) => {
      const period = (req.query.period || DEFAULT_PERIOD).toString();
      const dept = (req.query.dept || 'engineering').toString();

      // EN: Aggregate allocations per day from employees.vacations.
      // ES: Agregado de reservas por día a partir de employees.vacations.
      const allocAgg = await db.collection('employees').aggregate([
        { $unwind: '$vacations' },
        { $match: { 'vacations.period': period, 'vacations.dept': dept } },
        { $match: { 'vacations.day': { $type: 'string' } } },
        { $group: { _id: '$vacations.day', count: { $sum: 1 } } }
      ]).toArray();

      // EN: Load reference caps (not enforced on writes).
      // ES: Traemos los “cap” de referencia (no aplicados en escritura).
      const caps = await db.collection('dept_caps').find({ period, dept }).toArray();
      const capByDay = new Map(caps.map(c => [c.day, c.cap]));

      // EN: Compare and mark overbooked days.
      // ES: Comparamos y marcamos sobrecupo.
      const rows = allocAgg.map(a => {
        const cap = capByDay.get(a._id);
        const over = typeof cap === 'number' ? a.count > cap : false;
        return { day: a._id, count: a.count, cap: cap ?? null, overbook: over };
      });

      const over = rows.filter(r => r.overbook).sort((x, y) => x.day.localeCompare(y.day));

      // ========================================
      // OBSERVABILITY ADDITION - Update overbookings metric
      // ========================================
      const overbookingCount = over.length;
      console.log(`[OBSERVABILITY] Setting overbookings_detected{pilot="legacy",period="${period}",dept="${dept}"} = ${overbookingCount}`);
      observability.metrics.overbookingsDetected.set(
        { pilot: 'legacy', period, dept },
        overbookingCount
      );
      // ========================================
      // OBSERVABILITY ADDITION - END
      // ========================================

      return res.json({ period, dept, overbookings: over, sample: rows.slice(0, 20) });
    });

    // ========================================
    // OBSERVABILITY ADDITION - Test endpoint for metrics
    // ========================================
    app.get('/admin/test-metrics', async (req, res) => {
      console.log('[TEST] Setting test overbookings metric to 99');
      observability.metrics.overbookingsDetected.set({ pilot: 'legacy', period: 'test', dept: 'test' }, 99);
      res.json({ message: 'Metric set to 99', check: 'curl http://localhost:3001/metrics | grep overbookings' });
    });
    // ========================================
    // OBSERVABILITY ADDITION - END
    // ========================================

    // EN: Start server (no cluster, single process).
    // ES: Arranque del servidor (sin cluster, un solo proceso).
    app.listen(PORT, () => console.log('Legacy v2 (no slots) listening on', PORT));
  } catch (err) {
    // EN: Fatal error (exit).
    // ES: Fallo fatal (salida directa).
    console.error('Fatal', err);
    process.exit(1);
  }
})();

/* ------------------------------------------------------------------------- */
/* EN: Helper functions                                                       */
/* ES: Funciones auxiliares                                                   */
/* ------------------------------------------------------------------------- */

// EN: Seeds employees, random caps & injects N guaranteed weeks per period/department.
// ES: Crea usuarios, caps aleatorios y añade N semanas garantizadas por periodo/departamento.
async function seedDemoData(db) {
  const today = new Date();
  today.setUTCHours(0, 0, 0, 0);

  // EN: Sample employees (department derived).
  // ES: Usuarios de muestra (departamento derivado).
  const employees = ['emp1', 'emp2', 'emp3', 'emp4', 'emp5'];
  for (const employeeId of employees) {
    const dept = getDeptForEmployee(employeeId);
    await db.collection('employees').updateOne(
      { employeeId },
      { $setOnInsert: { employeeId, dept, vacations: [] } },
      { upsert: true }
    );
  }

  // EN: Base random caps for an extended range (BOOTSTRAP_DAYS).
  // ES: Caps aleatorios base para un rango ampliado (BOOTSTRAP_DAYS).
  for (const period of PERIODS) {
    for (const dept of DEPARTMENTS) {
      for (let d = 0; d < BOOTSTRAP_DAYS; d++) {
        const day = new Date(today);
        day.setDate(today.getDate() + d);
        const dayStr = day.toISOString().slice(0, 10);
        const cap = Math.floor(Math.random() * 4) + 1; // 1..4
        await db.collection('dept_caps').updateOne(
          { period, dept, day: dayStr },
          { $set: { cap } },
          { upsert: true }
        );
      }
    }
  }

  // EN: Inject guaranteed weeks (7 consecutive days with cap >= GUARANTEED_WEEK_CAP).
  // ES: Inyectar semanas garantizadas (7 días seguidos con cap >= GUARANTEED_WEEK_CAP).
  await db.collection('guaranteed_weeks').deleteMany({}); // limpiar previas
  for (const period of PERIODS) {
    for (const dept of DEPARTMENTS) {
      const usedStarts = new Set(); // evitar solapes
      let made = 0;
      let guard = 0;
      while (made < GUARANTEED_WEEKS_PER_DEPT && guard < 200) {
        guard++;
        // EN: Pick a start within [0 .. BOOTSTRAP_DAYS-7]
        // ES: Elegimos un inicio entre [0 .. BOOTSTRAP_DAYS-7]
        const startOffset = Math.floor(Math.random() * Math.max(1, BOOTSTRAP_DAYS - 7));
        if (usedStarts.has(startOffset)) continue;
        usedStarts.add(startOffset);

        const start = new Date(today);
        start.setDate(today.getDate() + startOffset);
        const startStr = start.toISOString().slice(0, 10);

        // EN: Raise the next 7 days caps to GUARANTEED_WEEK_CAP (if lower).
        // ES: Subimos el cap de los 7 días consecutivos a GUARANTEED_WEEK_CAP (si es menor).
        const days = [];
        for (let i = 0; i < 7; i++) {
          const d = new Date(start);
          d.setDate(start.getDate() + i);
          const ds = d.toISOString().slice(0, 10);
          days.push(ds);
          await db.collection('dept_caps').updateOne(
            { period, dept, day: ds },
            { $max: { cap: GUARANTEED_WEEK_CAP } }, // asegura al menos ese cap
            { upsert: true }
          );
        }

        await db.collection('guaranteed_weeks').insertOne({
          period, dept, startDay: startStr, days, minCap: GUARANTEED_WEEK_CAP, createdAt: new Date()
        });
        made++;
      }
    }
  }

  console.log('Bootstrap done (employees + dept_caps + guaranteed_weeks).');
}

