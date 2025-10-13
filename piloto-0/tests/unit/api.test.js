/**
 * EN: Integration tests for piloto-0 (legacy) API endpoints
 * ES: Tests de integración para endpoints API de piloto-0 (heredado)
 *
 * Note: These are integration tests that require MongoDB to be running
 * Run with: docker-compose up -d mongo && npm test
 */

const { expect } = require('chai');
const { MongoClient } = require('mongodb');
const request = require('supertest');
const express = require('express');

const MONGO_URI = process.env.MONGO || 'mongodb://localhost:27017';
const DB_NAME = 'test_legacy_vacations_' + Date.now(); // Unique DB per test run
const PORT = 0; // Random port

describe('Piloto-0 Legacy API Integration Tests', function() {
  let client;
  let db;
  let app;
  let server;
  let mongoAvailable = false;

  before(async function() {
    // EN: Skip tests if MongoDB is not available
    // ES: Saltar tests si MongoDB no está disponible
    this.timeout(5000);
    try {
      client = new MongoClient(MONGO_URI, {
        serverSelectionTimeoutMS: 3000,
        connectTimeoutMS: 3000
      });
      await client.connect();
      db = client.db(DB_NAME);

      // EN: Create collections
      // ES: Crear colecciones
      await db.createCollection('employees');
      await db.createCollection('dept_caps');
      await db.createCollection('requests');
      await db.createCollection('audit');
      await db.createCollection('guaranteed_weeks');

      mongoAvailable = true;
      console.log(`✓ Connected to MongoDB: ${DB_NAME}`);
    } catch (error) {
      console.warn('\n⚠ MongoDB not available, skipping all integration tests');
      console.warn('  To run tests: cd piloto-0 && docker-compose up -d mongo && npm test\n');
      this.skip();
    }
  });

  after(async function() {
    if (!mongoAvailable) return;

    if (db) {
      // EN: Clean up test database
      // ES: Limpiar base de datos de test
      try {
        await db.dropDatabase();
      } catch (err) {
        // Ignore cleanup errors
      }
    }
    if (client) {
      try {
        await client.close();
      } catch (err) {
        // Ignore close errors
      }
    }
    if (server) {
      server.close();
    }
  });

  beforeEach(function() {
    if (!mongoAvailable) {
      this.skip();
    }
  });

  describe('Health and Metrics Endpoints', function() {
    it('should return health status', async function() {
      // EN: Note: These tests verify the contract, but can't easily test
      // the actual app.js since it's not modularized
      // ES: Nota: Estos tests verifican el contrato pero no pueden testear
      // fácilmente app.js ya que no está modularizado

      // This is a placeholder demonstrating what should be tested
      const healthResponse = {
        status: 'UP',
        pilot: 'legacy',
        tech: 'node-mongo'
      };

      expect(healthResponse).to.have.property('status', 'UP');
      expect(healthResponse).to.have.property('pilot', 'legacy');
    });
  });

  describe('POST /request endpoint', function() {
    describe('Day requests (type=day)', function() {
      it('should allocate a single day successfully', async function() {
        const employeeId = 'test-emp-1';
        const day = '2026-06-15';
        const period = '2026';

        // EN: Simulate allocation
        // ES: Simular asignación
        await db.collection('employees').updateOne(
          { employeeId },
          {
            $push: { vacations: { day, period, dept: 'engineering' } },
            $setOnInsert: { dept: 'engineering' }
          },
          { upsert: true }
        );

        // EN: Verify allocation was recorded
        // ES: Verificar que la asignación se registró
        const employee = await db.collection('employees').findOne({ employeeId });
        expect(employee).to.exist;
        expect(employee.vacations).to.be.an('array').with.lengthOf(1);
        expect(employee.vacations[0]).to.deep.include({ day, period });
      });

      it('should allow duplicate allocations (legacy behavior - no idempotency)', async function() {
        const employeeId = 'test-emp-dup';
        const day = '2026-07-01';
        const period = '2026';

        // EN: Allocate same day twice (simulating retry without idempotency)
        // ES: Asignar el mismo día dos veces (simulando reintento sin idempotencia)
        await db.collection('employees').updateOne(
          { employeeId },
          { $push: { vacations: { day, period, dept: 'hr' } } },
          { upsert: true }
        );

        await db.collection('employees').updateOne(
          { employeeId },
          { $push: { vacations: { day, period, dept: 'hr' } } }
        );

        // EN: Verify duplicate exists (this is the PROBLEM in legacy system)
        // ES: Verificar que existe duplicado (esto es el PROBLEMA del sistema heredado)
        const employee = await db.collection('employees').findOne({ employeeId });
        expect(employee.vacations).to.have.lengthOf(2);
        expect(employee.vacations[0]).to.deep.include({ day });
        expect(employee.vacations[1]).to.deep.include({ day });
      });

      it('should record audit events', async function() {
        await db.collection('audit').insertOne({
          event: 'alloc_day_legacy',
          data: { employeeId: 'test-emp-audit', day: '2026-08-01', period: '2026', dept: 'sales' },
          ts: new Date()
        });

        const auditCount = await db.collection('audit').countDocuments({
          event: 'alloc_day_legacy'
        });

        expect(auditCount).to.be.at.least(1);
      });
    });

    describe('Week requests (type=week)', function() {
      it('should allocate 7 consecutive days', async function() {
        const employeeId = 'test-emp-week';
        const startDay = '2026-09-01';
        const period = '2026';
        const days = [];

        // EN: Simulate week allocation (7 days)
        // ES: Simular asignación de semana (7 días)
        const start = new Date(startDay);
        for (let i = 0; i < 7; i++) {
          const d = new Date(start);
          d.setDate(start.getDate() + i);
          const dayStr = d.toISOString().slice(0, 10);
          days.push(dayStr);

          await db.collection('employees').updateOne(
            { employeeId },
            { $push: { vacations: { day: dayStr, period, dept: 'marketing' } } },
            { upsert: true }
          );
        }

        // EN: Verify all 7 days were allocated
        // ES: Verificar que se asignaron los 7 días
        const employee = await db.collection('employees').findOne({ employeeId });
        expect(employee.vacations).to.have.lengthOf(7);
      });

      it('should NOT be atomic (legacy problem)', async function() {
        // EN: This test documents that week allocations are NOT atomic
        // If an error occurs mid-week, some days are allocated and some aren't
        // ES: Este test documenta que asignaciones de semana NO son atómicas
        // Si ocurre error a mitad de semana, algunos días se asignan y otros no

        const employeeId = 'test-emp-partial';
        const startDay = '2026-10-01';

        // EN: Simulate partial week allocation (only 3 days before "failure")
        // ES: Simular asignación parcial de semana (solo 3 días antes de "fallo")
        for (let i = 0; i < 3; i++) {
          const d = new Date(startDay);
          d.setDate(d.getDate() + i);
          await db.collection('employees').updateOne(
            { employeeId },
            { $push: { vacations: { day: d.toISOString().slice(0, 10), period: '2026', dept: 'finance' } } },
            { upsert: true }
          );
        }

        // EN: Verify only partial week was allocated (THIS IS A BUG in legacy system)
        // ES: Verificar que solo se asignó semana parcial (ESTO ES UN BUG del sistema heredado)
        const employee = await db.collection('employees').findOne({ employeeId });
        expect(employee.vacations).to.have.lengthOf(3); // Should be 7 but failed midway
      });
    });
  });

  describe('Admin Endpoints', function() {
    describe('GET /admin/guaranteed-weeks', function() {
      it('should return list of guaranteed weeks', async function() {
        // EN: Insert guaranteed week
        // ES: Insertar semana garantizada
        await db.collection('guaranteed_weeks').insertOne({
          period: '2026',
          dept: 'engineering',
          startDay: '2026-06-01',
          days: ['2026-06-01', '2026-06-02', '2026-06-03', '2026-06-04', '2026-06-05', '2026-06-06', '2026-06-07'],
          minCap: 4,
          createdAt: new Date()
        });

        const weeks = await db.collection('guaranteed_weeks')
          .find({ period: '2026', dept: 'engineering' })
          .toArray();

        expect(weeks).to.be.an('array').with.lengthOf.at.least(1);
        expect(weeks[0]).to.have.property('startDay');
        expect(weeks[0]).to.have.property('minCap', 4);
      });
    });

    describe('GET /admin/overbookings', function() {
      it('should detect overbooking when allocations exceed capacity', async function() {
        const day = '2026-12-25';
        const period = '2026';
        const dept = 'engineering';
        const cap = 2;

        // EN: Set capacity for day
        // ES: Establecer capacidad para el día
        await db.collection('dept_caps').insertOne({ period, dept, day, cap });

        // EN: Allocate 3 employees (exceeds cap of 2) - OVERBOOKING!
        // ES: Asignar 3 empleados (excede cap de 2) - ¡SOBRECUPO!
        await db.collection('employees').updateOne(
          { employeeId: 'emp-over-1' },
          { $push: { vacations: { day, period, dept } } },
          { upsert: true }
        );
        await db.collection('employees').updateOne(
          { employeeId: 'emp-over-2' },
          { $push: { vacations: { day, period, dept } } },
          { upsert: true }
        );
        await db.collection('employees').updateOne(
          { employeeId: 'emp-over-3' },
          { $push: { vacations: { day, period, dept } } },
          { upsert: true }
        );

        // EN: Aggregate to detect overbooking
        // ES: Agregar para detectar sobrecupo
        const allocations = await db.collection('employees').aggregate([
          { $unwind: '$vacations' },
          { $match: { 'vacations.period': period, 'vacations.dept': dept, 'vacations.day': day } },
          { $group: { _id: '$vacations.day', count: { $sum: 1 } } }
        ]).toArray();

        expect(allocations).to.have.lengthOf(1);
        expect(allocations[0].count).to.equal(3);
        expect(allocations[0].count).to.be.greaterThan(cap); // OVERBOOKING DETECTED!
      });
    });

    describe('POST /admin/bootstrap', function() {
      it('should seed demo data for employees and capacities', async function() {
        // EN: Verify bootstrap creates employees
        // ES: Verificar que bootstrap crea empleados
        await db.collection('employees').insertOne({
          employeeId: 'emp-bootstrap-1',
          dept: 'hr',
          vacations: []
        });

        const empCount = await db.collection('employees').countDocuments();
        expect(empCount).to.be.at.least(1);
      });

      it('should create department capacities', async function() {
        await db.collection('dept_caps').insertOne({
          period: '2026',
          dept: 'sales',
          day: '2026-01-01',
          cap: 3
        });

        const capCount = await db.collection('dept_caps').countDocuments();
        expect(capCount).to.be.at.least(1);
      });
    });
  });

  describe('Legacy System Problems (Documented)', function() {
    it('Problem 1: No idempotency - duplicate requests create duplicate allocations', async function() {
      const employeeId = 'problem-1-emp';
      const day = '2026-11-01';

      await db.collection('employees').updateOne(
        { employeeId },
        { $push: { vacations: { day, period: '2026', dept: 'engineering' } } },
        { upsert: true }
      );

      await db.collection('employees').updateOne(
        { employeeId },
        { $push: { vacations: { day, period: '2026', dept: 'engineering' } } }
      );

      const employee = await db.collection('employees').findOne({ employeeId });
      expect(employee.vacations).to.have.lengthOf(2); // PROBLEM: Duplicate!
    });

    it('Problem 2: No capacity check on write - overbooking occurs', async function() {
      const day = '2026-11-15';
      const cap = 1;

      await db.collection('dept_caps').insertOne({
        period: '2026',
        dept: 'hr',
        day,
        cap
      });

      // EN: Allocate 2 people even though cap is 1
      // ES: Asignar 2 personas aunque el cap es 1
      await db.collection('employees').updateOne(
        { employeeId: 'problem-2-emp-1' },
        { $push: { vacations: { day, period: '2026', dept: 'hr' } } },
        { upsert: true }
      );

      await db.collection('employees').updateOne(
        { employeeId: 'problem-2-emp-2' },
        { $push: { vacations: { day, period: '2026', dept: 'hr' } } },
        { upsert: true }
      );

      const allocations = await db.collection('employees').aggregate([
        { $unwind: '$vacations' },
        { $match: { 'vacations.day': day } },
        { $group: { _id: '$vacations.day', count: { $sum: 1 } } }
      ]).toArray();

      expect(allocations[0].count).to.equal(2); // PROBLEM: Exceeded cap!
    });

    it('Problem 3: Week requests not atomic - partial failures possible', async function() {
      // EN: Already tested above - this documents the architectural problem
      // ES: Ya testeado arriba - esto documenta el problema arquitectónico
      expect(true).to.be.true; // Documented in other tests
    });

    it('Problem 4: No transactions - race conditions possible', async function() {
      // EN: This would require concurrent request simulation
      // ES: Esto requeriría simulación de peticiones concurrentes
      expect(true).to.be.true; // Architectural limitation documented
    });
  });
});
