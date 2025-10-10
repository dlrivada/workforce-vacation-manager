import request from 'supertest';
import { createApp } from '../../src/app.js';
import AppDataSource from '../../src/data-source.js';
import { v4 as uuid } from 'uuid';

const app = createApp();

describe('Admin API Integration Tests', () => {
  beforeAll(async () => {
    if (!AppDataSource.isInitialized) {
      await AppDataSource.initialize();
      await new Promise((resolve) => setTimeout(resolve, 1000));
    }

    // Seed some test data for admin queries
    await AppDataSource.query('DELETE FROM day_slots WHERE period_id LIKE "admin%"');
    await AppDataSource.query('DELETE FROM idempotency_keys WHERE scope LIKE "admin%"');
    await AppDataSource.query('DELETE FROM audit_events WHERE traceId LIKE "admin%"');
  }, 30000);

  afterAll(async () => {
    if (AppDataSource.isInitialized) {
      await AppDataSource.destroy();
    }
  });

  describe('GET /admin/day-allocations', () => {
    it('should return allocations for a specific day', async () => {
      const response = await request(app)
        .get('/admin/day-allocations')
        .query({
          day: '2025-06-15',
          deptIdHex: 'bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb',
        })
        .expect('Content-Type', /json/);

      expect(response.status).toBe(200);
      expect(response.body).toHaveProperty('day');
      expect(response.body).toHaveProperty('deptIdHex');
      expect(response.body).toHaveProperty('count');
      expect(response.body).toHaveProperty('maxSlots');
      expect(response.body).toHaveProperty('slots');
      expect(Array.isArray(response.body.slots)).toBe(true);
    });

    it('should return 400 when missing required parameters', async () => {
      const response = await request(app)
        .get('/admin/day-allocations')
        .query({ day: '2025-06-15' }); // Missing deptIdHex

      expect(response.status).toBe(400);
      expect(response.body).toHaveProperty('error');
    });
  });

  describe('GET /admin/check-duplicates', () => {
    it('should check for duplicate allocations', async () => {
      const response = await request(app)
        .get('/admin/check-duplicates')
        .query({
          deptIdHex: 'bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb',
        })
        .expect('Content-Type', /json/);

      expect(response.status).toBe(200);
      expect(response.body).toHaveProperty('duplicatesFound');
      expect(response.body).toHaveProperty('duplicates');
      expect(Array.isArray(response.body.duplicates)).toBe(true);
      expect(typeof response.body.duplicatesFound).toBe('number');
    });

    it('should work without deptIdHex filter', async () => {
      const response = await request(app)
        .get('/admin/check-duplicates')
        .expect('Content-Type', /json/);

      expect(response.status).toBe(200);
      expect(response.body).toHaveProperty('duplicatesFound');
    });
  });

  describe('GET /admin/audit-trail', () => {
    it('should return audit events with limit', async () => {
      const response = await request(app)
        .get('/admin/audit-trail')
        .query({ limit: 10 })
        .expect('Content-Type', /json/);

      expect(response.status).toBe(200);
      expect(response.body).toHaveProperty('count');
      expect(response.body).toHaveProperty('events');
      expect(Array.isArray(response.body.events)).toBe(true);
      expect(response.body.events.length).toBeLessThanOrEqual(10);
    });

    it('should filter by correlation ID', async () => {
      const testCorrelationId = `admin-test-${uuid()}`;

      const response = await request(app)
        .get('/admin/audit-trail')
        .query({ correlationId: testCorrelationId })
        .expect('Content-Type', /json/);

      expect(response.status).toBe(200);
      expect(response.body).toHaveProperty('events');
    });

    it('should filter by employee ID', async () => {
      const response = await request(app)
        .get('/admin/audit-trail')
        .query({ employeeIdHex: 'cccccccccccccccccccccccccccccccc' })
        .expect('Content-Type', /json/);

      expect(response.status).toBe(200);
      expect(response.body).toHaveProperty('events');
    });

    it('should filter by day', async () => {
      const response = await request(app)
        .get('/admin/audit-trail')
        .query({ day: '2025-06-15' })
        .expect('Content-Type', /json/);

      expect(response.status).toBe(200);
      expect(response.body).toHaveProperty('events');
    });
  });

  describe('GET /admin/check-constraints', () => {
    it('should check for constraint violations', async () => {
      const response = await request(app)
        .get('/admin/check-constraints')
        .query({
          deptIdHex: 'bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb',
        })
        .expect('Content-Type', /json/);

      expect(response.status).toBe(200);
      expect(response.body).toHaveProperty('violationsFound');
      expect(response.body).toHaveProperty('violations');
      expect(Array.isArray(response.body.violations)).toBe(true);
      expect(typeof response.body.violationsFound).toBe('number');
    });

    it('should work without deptIdHex filter', async () => {
      const response = await request(app)
        .get('/admin/check-constraints')
        .expect('Content-Type', /json/);

      expect(response.status).toBe(200);
      expect(response.body).toHaveProperty('violationsFound');
    });
  });

  describe('GET /admin/stats', () => {
    it('should return system statistics', async () => {
      const response = await request(app).get('/admin/stats').expect('Content-Type', /json/);

      expect(response.status).toBe(200);
      expect(response.body).toHaveProperty('slots');
      expect(response.body).toHaveProperty('audit');

      expect(response.body.slots).toHaveProperty('total');
      expect(response.body.slots).toHaveProperty('allocated');
      expect(response.body.slots).toHaveProperty('available');
      expect(response.body.slots).toHaveProperty('utilizationPercent');

      expect(response.body.audit).toHaveProperty('totalEvents');

      expect(typeof response.body.slots.total).toBe('number');
      expect(typeof response.body.slots.allocated).toBe('number');
      expect(typeof response.body.slots.available).toBe('number');
      expect(typeof response.body.audit.totalEvents).toBe('number');
    });
  });

  describe('GET /health', () => {
    it('should return health status', async () => {
      const response = await request(app).get('/health').expect('Content-Type', /json/);

      expect(response.status).toBe(200);
      expect(response.body).toHaveProperty('ok');
      expect(response.body).toHaveProperty('service');
    });
  });

  describe('POST /admin/bootstrap', () => {
    it('should reset database for testing', async () => {
      const response = await request(app)
        .post('/admin/bootstrap')
        .send({})
        .expect('Content-Type', /json/);

      expect(response.status).toBe(200);
      expect(response.body).toHaveProperty('success');
      expect(response.body.success).toBe(true);
    });
  });
});
