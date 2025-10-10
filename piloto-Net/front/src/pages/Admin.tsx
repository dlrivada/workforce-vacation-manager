import * as React from 'react';
import { useState } from 'react';
import { post, get } from '../api';
import './Admin.css';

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
      <p className="admin-subtitle">System operations, health checks, and database management.</p>

      <div className="admin-grid">
        {/* Bootstrap Section */}
        <div className="admin-section">
          <h3>🚀 Bootstrap Demo Data</h3>
          <p className="admin-section-description">
            Reset database and initialize with test data. This will:
          </p>
          <ul className="admin-list">
            <li>Reset all day slots to AVAILABLE</li>
            <li>Clear employee assignments</li>
            <li>Delete idempotency keys</li>
            <li>Clear audit events</li>
            <li>Seed initial data (periods, departments, 45 days of slots)</li>
          </ul>
          <button
            onClick={runBootstrap}
            disabled={loading.bootstrap}
            className="admin-button bootstrap"
          >
            {loading.bootstrap ? 'Running...' : 'Run Bootstrap'}
          </button>

          {bootstrapResult && (
            <div className={`admin-result ${bootstrapResult.error ? 'error' : 'success'}`}>
              {bootstrapResult.error ? (
                <>
                  <strong>❌ Error:</strong> {bootstrapResult.error}
                </>
              ) : (
                <>
                  <strong>✅ Bootstrap Complete</strong>
                  <pre>{JSON.stringify(bootstrapResult.data, null, 2)}</pre>
                </>
              )}
            </div>
          )}
        </div>

        {/* System Stats Section */}
        <div className="admin-section">
          <h3>📊 System Statistics</h3>
          <p className="admin-section-description">
            View current system utilization and audit event count.
          </p>
          <button onClick={getStats} disabled={loading.stats} className="admin-button stats">
            {loading.stats ? 'Loading...' : 'Get Statistics'}
          </button>

          {statsResult && (
            <div className={`admin-result ${statsResult.error ? 'error' : 'info'}`}>
              {statsResult.error ? (
                <>
                  <strong>❌ Error:</strong> {statsResult.error}
                </>
              ) : (
                <>
                  <strong>📈 System Stats</strong>
                  <table className="admin-table">
                    <tbody>
                      <tr>
                        <td>Total Slots</td>
                        <td>{statsResult.data?.slots?.total || 0}</td>
                      </tr>
                      <tr>
                        <td>Allocated Slots</td>
                        <td>
                          <span className="admin-badge allocated">
                            {statsResult.data?.slots?.allocated || 0}
                          </span>
                        </td>
                      </tr>
                      <tr>
                        <td>Available Slots</td>
                        <td>
                          <span className="admin-badge available">
                            {statsResult.data?.slots?.available || 0}
                          </span>
                        </td>
                      </tr>
                      <tr>
                        <td>Utilization</td>
                        <td>
                          <strong>{statsResult.data?.slots?.utilizationPercent || 0}%</strong>
                        </td>
                      </tr>
                      <tr>
                        <td>Audit Events</td>
                        <td>{statsResult.data?.audit?.totalEvents || 0}</td>
                      </tr>
                    </tbody>
                  </table>
                </>
              )}
            </div>
          )}
        </div>

        {/* Health Check Section */}
        <div className="admin-section">
          <h3>🏥 Health Check</h3>
          <p className="admin-section-description">Verify system availability and connectivity.</p>
          <button onClick={checkHealth} disabled={loading.health} className="admin-button health">
            {loading.health ? 'Checking...' : 'Check Health'}
          </button>

          {healthResult && (
            <div
              className={`admin-result ${healthResult.error || healthResult.status !== 200 ? 'error' : 'success'}`}
            >
              {healthResult.error ? (
                <>
                  <strong>❌ Error:</strong> {healthResult.error}
                </>
              ) : (
                <>
                  <strong>
                    {healthResult.status === 200 ? '✅' : '❌'} Health Status: {healthResult.status}
                  </strong>
                  <pre>{JSON.stringify(healthResult.data, null, 2)}</pre>
                </>
              )}
            </div>
          )}
        </div>

        {/* System Information */}
        <div className="admin-section">
          <h3>ℹ️ System Information</h3>
          <table className="admin-info-table">
            <tbody>
              <tr>
                <td>Platform</td>
                <td>.NET 9 + C#</td>
              </tr>
              <tr>
                <td>Database</td>
                <td>PostgreSQL</td>
              </tr>
              <tr>
                <td>ORM</td>
                <td>Dapper (Micro-ORM)</td>
              </tr>
              <tr>
                <td>Architecture</td>
                <td>3-Tier Monolithic</td>
              </tr>
              <tr>
                <td>Protocol Support</td>
                <td>
                  <span className="admin-badge protocol">HTTP/1.1</span>
                  <span className="admin-badge protocol">HTTP/2</span>
                  <span className="admin-badge protocol http3">HTTP/3 (QUIC)</span>
                </td>
              </tr>
              <tr>
                <td>Concurrency Control</td>
                <td>
                  <span className="admin-badge feature">Pessimistic Locking</span>
                </td>
              </tr>
              <tr>
                <td>Idempotency</td>
                <td>
                  <span className="admin-badge feature">Supported</span>
                </td>
              </tr>
              <tr>
                <td>Audit Trail</td>
                <td>
                  <span className="admin-badge feature">Cryptographic Chaining</span>
                </td>
              </tr>
            </tbody>
          </table>
        </div>

        {/* API Endpoints Reference */}
        <div className="admin-section">
          <h3>📚 Quick Reference</h3>
          <div className="admin-reference">
            <p>
              <strong>Worker Endpoints:</strong>
            </p>
            <ul>
              <li>
                <code>POST /requests/day</code> - Allocate single day
              </li>
              <li>
                <code>POST /requests/week</code> - Allocate full week (7 days)
              </li>
            </ul>

            <p>
              <strong>Fair Window Endpoints (Commit-Reveal):</strong>
            </p>
            <ul>
              <li>
                <code>POST /fair/commit</code> - Commit seed hash
              </li>
              <li>
                <code>POST /fair/intent</code> - Submit allocation intent
              </li>
              <li>
                <code>POST /fair/reveal</code> - Reveal seed and allocate
              </li>
            </ul>

            <p>
              <strong>HR Endpoints:</strong>
            </p>
            <ul>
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
            <ul>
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
                <code>GET /api-docs/json</code> - OpenAPI spec
              </li>
            </ul>
          </div>
        </div>

        {/* Performance Features */}
        <div className="admin-section">
          <h3>⚡ Performance Features</h3>
          <ul className="admin-features">
            <li>
              <strong>HTTP/3 (QUIC):</strong> Next-generation protocol with improved performance
            </li>
            <li>
              <strong>Response Compression:</strong> Gzip and Brotli support
            </li>
            <li>
              <strong>Connection Pooling:</strong> Optimized database connections
            </li>
            <li>
              <strong>ThreadPool Tuning:</strong> Enhanced multi-threading configuration
            </li>
            <li>
              <strong>Async/Await:</strong> Non-blocking I/O throughout the stack
            </li>
            <li>
              <strong>Dapper:</strong> Micro-ORM with minimal overhead
            </li>
          </ul>
        </div>
      </div>
    </div>
  );
}
