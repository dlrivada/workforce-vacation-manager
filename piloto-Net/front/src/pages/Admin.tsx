import * as React from 'react';
import { useState } from 'react';
import { post, get, API_ENTRY_POINTS } from '../api';
import { SystemStatsResponseWithLinks } from '../types/hateoas';
import { HateoasActions } from '../components/HateoasActions';
import './Admin.css';

// Sub-components to reduce complexity
function BootstrapSection({ loading, onRun, result }: any) {
  return (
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
        onClick={onRun}
        disabled={loading}
        className="admin-button bootstrap"
      >
        {loading ? 'Running...' : 'Run Bootstrap'}
      </button>

      {result && (
        <div className={`admin-result ${result.error ? 'error' : 'success'}`}>
          {result.error ? (
            <>
              <strong>❌ Error:</strong> {result.error}
            </>
          ) : (
            <>
              <strong>✅ Bootstrap Complete</strong>
              <pre>{JSON.stringify(result.data, null, 2)}</pre>
            </>
          )}
        </div>
      )}
    </div>
  );
}

function StatsSection({ loading, onGetStats, result }: any) {
  return (
    <div className="admin-section">
      <h3>📊 System Statistics</h3>
      <p className="admin-section-description">
        View current system utilization and audit event count.
      </p>
      <button onClick={onGetStats} disabled={loading} className="admin-button stats">
        {loading ? 'Loading...' : 'Get Statistics'}
      </button>

      {result && (
        <div className={`admin-result ${result.error ? 'error' : 'info'}`}>
          {result.error ? (
            <>
              <strong>❌ Error:</strong> {result.error}
            </>
          ) : (
            <>
              <strong>📈 System Stats</strong>
              <table className="admin-table">
                <tbody>
                  <tr>
                    <td>Total Slots</td>
                    <td>{result.data?.slots?.total || 0}</td>
                  </tr>
                  <tr>
                    <td>Allocated Slots</td>
                    <td>
                      <span className="admin-badge allocated">
                        {result.data?.slots?.allocated || 0}
                      </span>
                    </td>
                  </tr>
                  <tr>
                    <td>Available Slots</td>
                    <td>
                      <span className="admin-badge available">
                        {result.data?.slots?.available || 0}
                      </span>
                    </td>
                  </tr>
                  <tr>
                    <td>Utilization</td>
                    <td>
                      <strong>{result.data?.slots?.utilizationPercent || 0}%</strong>
                    </td>
                  </tr>
                  <tr>
                    <td>Audit Events</td>
                    <td>{result.data?.audit?.totalEvents || 0}</td>
                  </tr>
                </tbody>
              </table>

              {/* HATEOAS-driven actions - server controls available operations */}
              {result.data?.links && <HateoasActions resource={result.data} />}
            </>
          )}
        </div>
      )}
    </div>
  );
}

function HealthCheckSection({ loading, onCheck, result }: any) {
  return (
    <div className="admin-section">
      <h3>🏥 Health Check</h3>
      <p className="admin-section-description">Verify system availability and connectivity.</p>
      <button onClick={onCheck} disabled={loading} className="admin-button health">
        {loading ? 'Checking...' : 'Check Health'}
      </button>

      {result && (
        <div
          className={`admin-result ${result.error || result.status !== 200 ? 'error' : 'success'}`}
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
              <pre>{JSON.stringify(result.data, null, 2)}</pre>
            </>
          )}
        </div>
      )}
    </div>
  );
}

function SystemInfoSection() {
  return (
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
  );
}

function APIReferenceSection() {
  return (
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
  );
}

function PerformanceFeaturesSection() {
  return (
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
      // Use entry point with HATEOAS enabled
      const res = await post(API_ENTRY_POINTS.bootstrap, {}, { enableHateoas: true });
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
      // Use entry point with HATEOAS enabled
      const res = await get(API_ENTRY_POINTS.stats, { enableHateoas: true });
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
      // Use entry point with HATEOAS enabled
      const res = await get(API_ENTRY_POINTS.health, { enableHateoas: true });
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
        <BootstrapSection loading={loading.bootstrap} onRun={runBootstrap} result={bootstrapResult} />
        <StatsSection loading={loading.stats} onGetStats={getStats} result={statsResult} />
        <HealthCheckSection loading={loading.health} onCheck={checkHealth} result={healthResult} />
        <SystemInfoSection />
        <APIReferenceSection />
        <PerformanceFeaturesSection />
      </div>
    </div>
  );
}
