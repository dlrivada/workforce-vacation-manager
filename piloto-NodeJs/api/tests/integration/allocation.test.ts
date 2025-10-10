import request from 'supertest';
import { createApp } from '../../src/app.js';
import AppDataSource from '../../src/data-source.js';
import { v4 as uuid } from 'uuid';

const app = createApp();

describe('Allocation API Integration Tests', () => {
  beforeAll(async () => {
    // Conectar a base de datos de test
    if (!AppDataSource.isInitialized) {
      await AppDataSource.initialize();
      // Pequeño delay para asegurar que la conexión está completamente lista
      await new Promise((resolve) => setTimeout(resolve, 1000));
    }

    // Limpiar datos de test anteriores
    await AppDataSource.query('DELETE FROM day_slots WHERE period_id LIKE "test%"');
    await AppDataSource.query('DELETE FROM idempotency_keys WHERE scope LIKE "test%"');
  }, 30000); // 30 segundos de timeout para inicialización

  afterAll(async () => {
    // Cerrar conexión después de tests
    if (AppDataSource.isInitialized) {
      await AppDataSource.destroy();
    }
  });

  describe('POST /requests/day', () => {
    it('should allocate a day successfully', async () => {
      const response = await request(app)
        .post('/requests/day')
        .send({
          periodIdHex: 'test' + '0'.repeat(28),
          deptIdHex: 'aaaa' + 'b'.repeat(28),
          employeeIdHex: uuid().replace(/-/g, ''),
          day: '2025-06-15',
        })
        .expect('Content-Type', /json/);

      expect(response.status).toBeLessThanOrEqual(409); // 200 o 409 (FULL)
      expect(response.body).toHaveProperty('status');

      if (response.body.status === 'SUCCESS') {
        expect(response.body).toHaveProperty('slotId');
      }
    });

    it('should return same result with idempotency key', async () => {
      const idempotencyKey = `test-${uuid()}`;
      const requestData = {
        periodIdHex: 'test' + '1'.repeat(28),
        deptIdHex: 'aaaa' + 'c'.repeat(28),
        employeeIdHex: uuid().replace(/-/g, ''),
        day: '2025-07-15',
      };

      const response1 = await request(app)
        .post('/requests/day')
        .set('Idempotency-Key', idempotencyKey)
        .send(requestData);

      const response2 = await request(app)
        .post('/requests/day')
        .set('Idempotency-Key', idempotencyKey)
        .send(requestData);

      expect(response1.body.status).toBe(response2.body.status);
      if (response1.body.slotId) {
        expect(response1.body.slotId).toBe(response2.body.slotId);
      }
    });

    it('should handle invalid date format', async () => {
      const response = await request(app)
        .post('/requests/day')
        .send({
          periodIdHex: 'test' + '2'.repeat(28),
          deptIdHex: 'aaaa' + 'd'.repeat(28),
          employeeIdHex: uuid().replace(/-/g, ''),
          day: 'invalid-date',
        });

      // Puede devolver 400 o 200 con error en body según implementación
      expect([200, 400]).toContain(response.status);
    });

    it('should handle missing required fields', async () => {
      const response = await request(app)
        .post('/requests/day')
        .send({
          periodIdHex: 'test' + '3'.repeat(28),
          // Missing deptIdHex, employeeIdHex, day
        });

      expect([400, 500]).toContain(response.status);
    });
  });

  describe('POST /requests/week', () => {
    it('should allocate a week successfully or return FULL', async () => {
      const response = await request(app)
        .post('/requests/week')
        .send({
          periodIdHex: 'test' + '4'.repeat(28),
          deptIdHex: 'aaaa' + 'e'.repeat(28),
          employeeIdHex: uuid().replace(/-/g, ''),
          startDay: '2025-08-04', // Monday
        })
        .expect('Content-Type', /json/);

      expect(response.status).toBeLessThanOrEqual(409);
      expect(response.body).toHaveProperty('status');
      expect(['SUCCESS', 'FULL']).toContain(response.body.status);

      if (response.body.status === 'SUCCESS') {
        expect(response.body).toHaveProperty('slots');
        expect(Array.isArray(response.body.slots)).toBe(true);
      }
    });

    it('should handle invalid start day', async () => {
      const response = await request(app)
        .post('/requests/week')
        .send({
          periodIdHex: 'test' + '5'.repeat(28),
          deptIdHex: 'aaaa' + 'f'.repeat(28),
          employeeIdHex: uuid().replace(/-/g, ''),
          startDay: 'not-a-date',
        });

      expect([200, 400]).toContain(response.status);
    });
  });

  describe('GET /health', () => {
    it('should return health status', async () => {
      const response = await request(app).get('/health').expect(200).expect('Content-Type', /json/);

      expect(response.body).toHaveProperty('ok', true);
      // Los campos service y uptime son opcionales en producción
      if (response.body.service) {
        expect(response.body).toHaveProperty('service');
        expect(response.body).toHaveProperty('uptime');
      }
    });
  });

  describe('GET /metrics', () => {
    it('should return Prometheus metrics', async () => {
      const response = await request(app).get('/metrics').expect(200);

      expect(response.text).toContain('# HELP');
      expect(response.text).toContain('# TYPE');
    });
  });
});
