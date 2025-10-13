/**
 * EN: Health endpoint tests for piloto-0 (legacy)
 * ES: Tests del endpoint de health para piloto-0 (heredado)
 */

const { expect } = require('chai');
const request = require('supertest');
const express = require('express');
const { healthHandler } = require('../../observability-metrics');

describe('GET /health', function() {
  let app;

  before(async function() {
    // EN: Build a minimal Express app mounting the health handler
    // ES: Construir una app Express mínima montando el handler de health
    app = express();
    app.get('/health', healthHandler);
  });

  it('should return 200 and health status', async function() {
    const res = await request(app)
      .get('/health')
      .expect('Content-Type', /json/)
      .expect(200);

    expect(res.body).to.have.property('status', 'UP');
    expect(res.body).to.have.property('timestamp');
  });

  it('should include pilot information', async function() {
    const res = await request(app)
      .get('/health')
      .expect(200);

    expect(res.body).to.have.property('pilot', 'legacy');
    expect(res.body).to.have.property('tech', 'node-mongo');
  });
});
