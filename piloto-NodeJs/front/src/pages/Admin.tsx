import React, { useState } from 'react';
import { post, get } from '../api';

// Subcomponentes para reducir complejidad
function BootstrapSection({ loading, onRun, result }: any) {
  return (
    <div style={{ background: '#f8f9fa', padding: 16, borderRadius: 4, border: '1px solid #dee2e6' }}>
      <h3 style={{ marginTop: 0 }}>🚀 Bootstrap Demo Data</h3>
      <p style={{ color: '#666', marginBottom: 12 }}>
        Reset database and initialize with test data. This will:
      </p>
      <ul style={{ color: '#666', lineHeight: 1.8, marginLeft: 20 }}>
        <li>Reset all day slots to AVAILABLE</li>
        <li>Clear employee assignments</li>
        <li>Delete idempotency keys</li>
        <li>Clear audit events</li>
      </ul>
      <button
        onClick={onRun}
        disabled={loading}
        style={{
          padding: '10px 20px',
          background: '#27ae60',
          color: 'white',
          border: 'none',
          borderRadius: 4,
          cursor: loading ? 'not-allowed' : 'pointer',
          fontWeight: 600,
        }}
      >
        {loading ? 'Running...' : 'Run Bootstrap'}
      </button>

      {result && (
        <div
          style={{
            marginTop: 16,
            padding: 12,
            borderRadius: 4,
            background: result.error ? '#fadbd8' : '#d5f4e6',
            border: result.error ? '1px solid #e74c3c' : '1px solid #27ae60',
          }}
        >
          {result.error ? (
            <>
              <strong>❌ Error:</strong> {result.error}
            </>
          ) : (
            <>
              <strong>✅ Bootstrap Complete</strong>
              <pre
                style={{
                  marginTop: 8,
                  background: '#2c3e50',
                  color: '#ecf0f1',
                  padding: 12,
                  borderRadius: 4,
                  fontSize: 12,
                  overflowX: 'auto',
                }}
              >
                {JSON.stringify(result.data, null, 2)}
              </pre>
            </>
          )}
        </div>
      )}
    </div>
  );
}

function StatsSection({ loading, onGetStats, result }: any) {
  return (
    <div style={{ background: '#f8f9fa', padding: 16, borderRadius: 4, border: '1px solid #dee2e6' }}>
      <h3 style={{ marginTop: 0 }}>📊 System Statistics</h3>
      <p style={{ color: '#666', marginBottom: 12 }}>
        View current system utilization and audit event count.
      </p>
      <button
        onClick={onGetStats}
        disabled={loading}
        style={{
          padding: '10px 20px',
          background: '#3498db',
          color: 'white',
          border: 'none',
          borderRadius: 4,
          cursor: loading ? 'not-allowed' : 'pointer',
          fontWeight: 600,
        }}
      >
        {loading ? 'Loading...' : 'Get Statistics'}
      </button>

      {result && (
        <div
          style={{
            marginTop: 16,
            padding: 12,
            borderRadius: 4,
            background: result.error ? '#fadbd8' : '#d6eaf8',
            border: result.error ? '1px solid #e74c3c' : '1px solid #3498db',
          }}
        >
          {result.error ? (
            <>
              <strong>❌ Error:</strong> {result.error}
            </>
          ) : (
            <>
              <strong>📈 System Stats</strong>
              <table style={{ width: '100%', marginTop: 12, borderCollapse: 'collapse' }}>
                <tbody>
                  <tr style={{ borderBottom: '1px solid #bdc3c7' }}>
                    <td style={{ padding: 8, fontWeight: 600 }}>Total Slots</td>
                    <td style={{ padding: 8, textAlign: 'right' }}>
                      {result.data?.slots?.total || 0}
                    </td>
                  </tr>
                  <tr style={{ borderBottom: '1px solid #bdc3c7' }}>
                    <td style={{ padding: 8, fontWeight: 600 }}>Allocated Slots</td>
                    <td style={{ padding: 8, textAlign: 'right' }}>
                      <span
                        style={{
                          background: '#e74c3c',
                          color: 'white',
                          padding: '2px 8px',
                          borderRadius: 4,
                        }}
                      >
                        {result.data?.slots?.allocated || 0}
                      </span>
                    </td>
                  </tr>
                  <tr style={{ borderBottom: '1px solid #bdc3c7' }}>
                    <td style={{ padding: 8, fontWeight: 600 }}>Available Slots</td>
                    <td style={{ padding: 8, textAlign: 'right' }}>
                      <span
                        style={{
                          background: '#27ae60',
                          color: 'white',
                          padding: '2px 8px',
                          borderRadius: 4,
                        }}
                      >
                        {result.data?.slots?.available || 0}
                      </span>
                    </td>
                  </tr>
                  <tr style={{ borderBottom: '1px solid #bdc3c7' }}>
                    <td style={{ padding: 8, fontWeight: 600 }}>Utilization</td>
                    <td style={{ padding: 8, textAlign: 'right' }}>
                      <strong>{result.data?.slots?.utilizationPercent || 0}%</strong>
                    </td>
                  </tr>
                  <tr>
                    <td style={{ padding: 8, fontWeight: 600 }}>Audit Events</td>
                    <td style={{ padding: 8, textAlign: 'right' }}>
                      {result.data?.audit?.totalEvents || 0}
                    </td>
                  </tr>
                </tbody>
              </table>
            </>
          )}
        </div>
      )}
    </div>
  );
}

function HealthCheckSection({ loading, onCheck, result }: any) {
  return (
    <div style={{ background: '#f8f9fa', padding: 16, borderRadius: 4, border: '1px solid #dee2e6' }}>
      <h3 style={{ marginTop: 0 }}>🏥 Health Check</h3>
      <p style={{ color: '#666', marginBottom: 12 }}>
        Verify system availability and connectivity.
      </p>
      <button
        onClick={onCheck}
        disabled={loading}
        style={{
          padding: '10px 20px',
          background: '#9b59b6',
          color: 'white',
          border: 'none',
          borderRadius: 4,
          cursor: loading ? 'not-allowed' : 'pointer',
          fontWeight: 600,
        }}
      >
        {loading ? 'Checking...' : 'Check Health'}
      </button>

      {result && (
        <div
          style={{
            marginTop: 16,
            padding: 12,
            borderRadius: 4,
            background: result.error || result.status !== 200 ? '#fadbd8' : '#d5f4e6',
            border:
              result.error || result.status !== 200
                ? '1px solid #e74c3c'
                : '1px solid #27ae60',
          }}
        >
          {result.error ? (
            <>
              <strong>❌ Error:</strong> {result.error}
            </>
          ) : (
            <>
              <strong>
                {result.status === 200 ? '✅' : '❌'} Health Status: {result.status}
              </strong>
              <pre
                style={{
                  marginTop: 8,
                  background: '#2c3e50',
                  color: '#ecf0f1',
                  padding: 12,
                  borderRadius: 4,
                  fontSize: 12,
                  overflowX: 'auto',
                }}
              >
                {JSON.stringify(result.data, null, 2)}
              </pre>
            </>
          )}
        </div>
      )}
    </div>
  );
}

function SystemInfoSection() {
  return (
    <div style={{ background: '#f8f9fa', padding: 16, borderRadius: 4, border: '1px solid #dee2e6' }}>
      <h3 style={{ marginTop: 0 }}>ℹ️ System Information</h3>
      <table style={{ width: '100%', borderCollapse: 'collapse' }}>
        <tbody>
          <tr style={{ borderBottom: '1px solid #dee2e6' }}>
            <td style={{ padding: 8, fontWeight: 600 }}>Platform</td>
            <td style={{ padding: 8 }}>Node.js + TypeScript</td>
          </tr>
          <tr style={{ borderBottom: '1px solid #dee2e6' }}>
            <td style={{ padding: 8, fontWeight: 600 }}>Database</td>
            <td style={{ padding: 8 }}>MySQL</td>
          </tr>
          <tr style={{ borderBottom: '1px solid #dee2e6' }}>
            <td style={{ padding: 8, fontWeight: 600 }}>ORM</td>
            <td style={{ padding: 8 }}>TypeORM</td>
          </tr>
          <tr style={{ borderBottom: '1px solid #dee2e6' }}>
            <td style={{ padding: 8, fontWeight: 600 }}>Architecture</td>
            <td style={{ padding: 8 }}>3-Tier Monolithic</td>
          </tr>
          <tr style={{ borderBottom: '1px solid #dee2e6' }}>
            <td style={{ padding: 8, fontWeight: 600 }}>Concurrency Control</td>
            <td style={{ padding: 8 }}>
              <span
                style={{
                  background: '#27ae60',
                  color: 'white',
                  padding: '2px 8px',
                  borderRadius: 4,
                  fontSize: 12,
                }}
              >
                Pessimistic Locking
              </span>
            </td>
          </tr>
          <tr style={{ borderBottom: '1px solid #dee2e6' }}>
            <td style={{ padding: 8, fontWeight: 600 }}>Idempotency</td>
            <td style={{ padding: 8 }}>
              <span
                style={{
                  background: '#27ae60',
                  color: 'white',
                  padding: '2px 8px',
                  borderRadius: 4,
                  fontSize: 12,
                }}
              >
                Supported
              </span>
            </td>
          </tr>
          <tr>
            <td style={{ padding: 8, fontWeight: 600 }}>Audit Trail</td>
            <td style={{ padding: 8 }}>
              <span
                style={{
                  background: '#27ae60',
                  color: 'white',
                  padding: '2px 8px',
                  borderRadius: 4,
                  fontSize: 12,
                }}
              >
                Cryptographic Chaining
              </span>
            </td>
          </tr>
        </tbody>
      </table>
    </div>
  );
}

function APIReferenceSection() {
  return (
    <div style={{ background: '#f8f9fa', padding: 16, borderRadius: 4, border: '1px solid #dee2e6' }}>
      <h3 style={{ marginTop: 0 }}>📚 Quick Reference</h3>
      <div style={{ fontSize: 14, lineHeight: 1.8 }}>
        <p>
          <strong>Worker Endpoints:</strong>
        </p>
        <ul style={{ marginLeft: 20, color: '#666' }}>
          <li>
            <code>POST /requests/day</code> - Allocate single day
          </li>
          <li>
            <code>POST /requests/week</code> - Allocate full week (7 days)
          </li>
        </ul>

        <p>
          <strong>HR Endpoints:</strong>
        </p>
        <ul style={{ marginLeft: 20, color: '#666' }}>
          <li>
            <code>GET /admin/day-allocations</code> - View day allocations
          </li>
          <li>
            <code>GET /admin/check-duplicates</code> - Detect duplicate allocations
          </li>
          <li>
            <code>GET /admin/audit-trail</code> - Query audit events
          </li>
          <li>
            <code>GET /admin/check-constraints</code> - Find constraint violations
          </li>
        </ul>

        <p>
          <strong>Admin Endpoints:</strong>
        </p>
        <ul style={{ marginLeft: 20, color: '#666' }}>
          <li>
            <code>POST /admin/bootstrap</code> - Reset and initialize
          </li>
          <li>
            <code>GET /admin/stats</code> - System statistics
          </li>
          <li>
            <code>GET /health</code> - Health check
          </li>
          <li>
            <code>GET /metrics</code> - Prometheus metrics
          </li>
          <li>
            <code>GET /api-docs</code> - Swagger UI
          </li>
        </ul>
      </div>
    </div>
  );
}

export default function Admin() {
  const [bootstrapResult, setBootstrapResult] = useState<any>(null);
  const [statsResult, setStatsResult] = useState<any>(null);
  const [healthResult, setHealthResult] = useState<any>(null);
  const [loading, setLoading] = useState<Record<string, boolean>>({});

  async function runBootstrap() {
    setLoading({ ...loading, bootstrap: true });
    try {
      const res = await post('/admin/bootstrap', {});
      const data = await res.json();
      setBootstrapResult({ status: res.status, data });
    } catch (error) {
      setBootstrapResult({ error: String(error) });
    } finally {
      setLoading({ ...loading, bootstrap: false });
    }
  }

  async function getStats() {
    setLoading({ ...loading, stats: true });
    try {
      const res = await get('/admin/stats');
      const data = await res.json();
      setStatsResult({ status: res.status, data });
    } catch (error) {
      setStatsResult({ error: String(error) });
    } finally {
      setLoading({ ...loading, stats: false });
    }
  }

  async function checkHealth() {
    setLoading({ ...loading, health: true });
    try {
      const res = await get('/health');
      const data = await res.json();
      setHealthResult({ status: res.status, data });
    } catch (error) {
      setHealthResult({ error: String(error) });
    } finally {
      setLoading({ ...loading, health: false });
    }
  }

  return (
    <div>
      <h2>⚙️ System Administration</h2>
      <p style={{ color: '#666', marginBottom: 20 }}>
        System operations, health checks, and database management.
      </p>

      <div style={{ display: 'grid', gap: 20 }}>
        <BootstrapSection loading={loading.bootstrap} onRun={runBootstrap} result={bootstrapResult} />
        <StatsSection loading={loading.stats} onGetStats={getStats} result={statsResult} />
        <HealthCheckSection loading={loading.health} onCheck={checkHealth} result={healthResult} />
        <SystemInfoSection />
        <APIReferenceSection />
      </div>
    </div>
  );
}
