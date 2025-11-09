import * as React from 'react';
import { useState } from 'react';
import { get, API_ENTRY_POINTS } from '../api';
import { DayAllocationsResponseWithLinks, HypermediaResource } from '../types/hateoas';
import { HateoasActions } from '../components/HateoasActions';

export default function HR() {
  const [activeTab, setActiveTab] = useState<
    'allocations' | 'duplicates' | 'audit' | 'constraints'
  >('allocations');

  return (
    <div>
      <h2>👔 HR - Integrity Verification</h2>
      <p style={{ color: '#666', marginBottom: 20 }}>
        Investigate allocation integrity, detect violations, and review audit trails.
      </p>

      <div
        style={{
          display: 'flex',
          gap: 8,
          marginBottom: 20,
          borderBottom: '2px solid #eee',
          paddingBottom: 8,
        }}
      >
        <button
          onClick={() => setActiveTab('allocations')}
          style={{
            padding: '8px 16px',
            background: activeTab === 'allocations' ? '#3498db' : '#ecf0f1',
            color: activeTab === 'allocations' ? 'white' : '#2c3e50',
            border: 'none',
            borderRadius: 4,
            cursor: 'pointer',
          }}
        >
          Day Allocations
        </button>
        <button
          onClick={() => setActiveTab('duplicates')}
          style={{
            padding: '8px 16px',
            background: activeTab === 'duplicates' ? '#3498db' : '#ecf0f1',
            color: activeTab === 'duplicates' ? 'white' : '#2c3e50',
            border: 'none',
            borderRadius: 4,
            cursor: 'pointer',
          }}
        >
          Check Duplicates
        </button>
        <button
          onClick={() => setActiveTab('audit')}
          style={{
            padding: '8px 16px',
            background: activeTab === 'audit' ? '#3498db' : '#ecf0f1',
            color: activeTab === 'audit' ? 'white' : '#2c3e50',
            border: 'none',
            borderRadius: 4,
            cursor: 'pointer',
          }}
        >
          Audit Trail
        </button>
        <button
          onClick={() => setActiveTab('constraints')}
          style={{
            padding: '8px 16px',
            background: activeTab === 'constraints' ? '#3498db' : '#ecf0f1',
            color: activeTab === 'constraints' ? 'white' : '#2c3e50',
            border: 'none',
            borderRadius: 4,
            cursor: 'pointer',
          }}
        >
          Constraint Violations
        </button>
      </div>

      {activeTab === 'allocations' && <DayAllocationsTab />}
      {activeTab === 'duplicates' && <DuplicatesTab />}
      {activeTab === 'audit' && <AuditTrailTab />}
      {activeTab === 'constraints' && <ConstraintsTab />}
    </div>
  );
}

function DayAllocationsTab() {
  const [day, setDay] = useState<string>(new Date().toISOString().slice(0, 10));
  const [deptId, setDeptId] = useState<string>('bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb');
  const [result, setResult] = useState<DayAllocationsResponseWithLinks | null>(null);
  const [loading, setLoading] = useState(false);

  async function check() {
    setLoading(true);
    try {
      // Use entry point with HATEOAS enabled
      const url = API_ENTRY_POINTS.dayAllocations(day, deptId);
      const res = await get(url, { enableHateoas: true });
      const data = await res.json();
      setResult(data);
    } catch (error) {
      setResult({ error: String(error) } as any);
    } finally {
      setLoading(false);
    }
  }

  return (
    <div style={{ background: '#f8f9fa', padding: 16, borderRadius: 4 }}>
      <h3>📅 Day Allocations Query</h3>
      <p style={{ color: '#666', marginBottom: 12 }}>
        View all allocations for a specific day and department. Check if limits are respected.
      </p>

      <div style={{ display: 'grid', gridTemplateColumns: '1fr 2fr', gap: 12, marginBottom: 16 }}>
        <div>
          <label style={{ display: 'block', marginBottom: 4, fontWeight: 600 }}>Day:</label>
          <input
            type="date"
            value={day}
            onChange={(e) => setDay(e.target.value)}
            style={{ width: '100%', padding: 8, borderRadius: 4, border: '1px solid #ddd' }}
          />
        </div>
        <div>
          <label style={{ display: 'block', marginBottom: 4, fontWeight: 600 }}>
            Department ID (hex):
          </label>
          <input
            value={deptId}
            onChange={(e) => setDeptId(e.target.value)}
            placeholder="bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb"
            style={{ width: '100%', padding: 8, borderRadius: 4, border: '1px solid #ddd' }}
          />
        </div>
      </div>

      <button
        onClick={check}
        disabled={loading}
        style={{
          padding: '10px 20px',
          background: '#27ae60',
          color: 'white',
          border: 'none',
          borderRadius: 4,
          cursor: 'pointer',
        }}
      >
        {loading ? 'Loading...' : 'Check Allocations'}
      </button>

      {result && (
        <div style={{ marginTop: 20 }}>
          {(result as any).error ? (
            <div
              style={{
                background: '#fadbd8',
                padding: 16,
                borderRadius: 4,
                border: '1px solid #e74c3c',
              }}
            >
              <strong>❌ Error:</strong> {(result as any).error}
            </div>
          ) : (
            <>
              <div
                style={{
                  background: result.count <= 3 ? '#d5f4e6' : '#fcf3cf',
                  padding: 16,
                  borderRadius: 4,
                  border: result.count <= 3 ? '1px solid #27ae60' : '1px solid #f39c12',
                }}
              >
                <strong>
                  {result.count <= 3 ? '✅' : '⚠️'} Found {result.count} allocation(s) (Max:{' '}
                  {result.maxSlots})
                </strong>
                {result.slots && result.slots.length > 0 && (
                  <table style={{ width: '100%', marginTop: 12, borderCollapse: 'collapse' }}>
                    <thead>
                      <tr style={{ background: '#34495e', color: 'white' }}>
                        <th style={{ padding: 8, textAlign: 'left' }}>Slot #</th>
                        <th style={{ padding: 8, textAlign: 'left' }}>Employee ID</th>
                        <th style={{ padding: 8, textAlign: 'left' }}>Status</th>
                      </tr>
                    </thead>
                    <tbody>
                      {result.slots.map((slot: any, idx: number) => (
                        <tr key={idx} style={{ borderBottom: '1px solid #ddd' }}>
                          <td style={{ padding: 8 }}>{slot.slotNo}</td>
                          <td style={{ padding: 8, fontFamily: 'monospace', fontSize: 12 }}>
                            {slot.employeeIdHex}
                          </td>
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
                              {slot.status}
                            </span>
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                )}
              </div>

              {/* HATEOAS-driven actions - server controls available operations */}
              {result.links && (
                <div style={{ marginTop: 16 }}>
                  <HateoasActions resource={result} />
                </div>
              )}
            </>
          )}
        </div>
      )}
    </div>
  );
}

function DuplicatesTab() {
  const [deptId, setDeptId] = useState<string>('bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb');
  const [result, setResult] = useState<HypermediaResource | null>(null);
  const [loading, setLoading] = useState(false);

  async function check() {
    setLoading(true);
    try {
      // Use entry point with HATEOAS enabled
      const url = `${API_ENTRY_POINTS.checkDuplicates}?deptIdHex=${deptId}`;
      const res = await get(url, { enableHateoas: true });
      const data = await res.json();
      setResult(data);
    } catch (error) {
      setResult({ error: String(error) } as any);
    } finally {
      setLoading(false);
    }
  }

  return (
    <div style={{ background: '#f8f9fa', padding: 16, borderRadius: 4 }}>
      <h3>🔍 Duplicate Detection</h3>
      <p style={{ color: '#666', marginBottom: 12 }}>
        Find employees with multiple allocations for the same day (should never happen with
        idempotency).
      </p>

      <div style={{ marginBottom: 16 }}>
        <label style={{ display: 'block', marginBottom: 4, fontWeight: 600 }}>
          Department ID (hex) - optional:
        </label>
        <input
          value={deptId}
          onChange={(e) => setDeptId(e.target.value)}
          placeholder="Leave empty for all departments"
          style={{
            width: '100%',
            maxWidth: 400,
            padding: 8,
            borderRadius: 4,
            border: '1px solid #ddd',
          }}
        />
      </div>

      <button
        onClick={check}
        disabled={loading}
        style={{
          padding: '10px 20px',
          background: '#e74c3c',
          color: 'white',
          border: 'none',
          borderRadius: 4,
          cursor: 'pointer',
        }}
      >
        {loading ? 'Checking...' : 'Check for Duplicates'}
      </button>

      {result && (
        <div style={{ marginTop: 20 }}>
          {(result as any).error ? (
            <div
              style={{
                background: '#fadbd8',
                padding: 16,
                borderRadius: 4,
                border: '1px solid #e74c3c',
              }}
            >
              <strong>❌ Error:</strong> {(result as any).error}
            </div>
          ) : (result as any).duplicatesFound === 0 ? (
            <div
              style={{
                background: '#d5f4e6',
                padding: 16,
                borderRadius: 4,
                border: '1px solid #27ae60',
              }}
            >
              <strong>✅ No Duplicates Found</strong>
              <p style={{ marginTop: 8, color: '#145a32' }}>
                All employees have at most one allocation per day. System integrity OK.
              </p>
            </div>
          ) : (
            <div
              style={{
                background: '#fadbd8',
                padding: 16,
                borderRadius: 4,
                border: '1px solid #e74c3c',
              }}
            >
              <strong>⚠️ Found {(result as any).duplicatesFound} Duplicate(s)</strong>
              {(result as any).duplicates && (result as any).duplicates.length > 0 && (
                <table style={{ width: '100%', marginTop: 12, borderCollapse: 'collapse' }}>
                  <thead>
                    <tr style={{ background: '#e74c3c', color: 'white' }}>
                      <th style={{ padding: 8, textAlign: 'left' }}>Employee ID</th>
                      <th style={{ padding: 8, textAlign: 'left' }}>Day</th>
                      <th style={{ padding: 8, textAlign: 'left' }}>Count</th>
                    </tr>
                  </thead>
                  <tbody>
                    {(result as any).duplicates.map((dup: any, idx: number) => (
                      <tr key={idx} style={{ borderBottom: '1px solid #ddd', background: '#fff' }}>
                        <td style={{ padding: 8, fontFamily: 'monospace', fontSize: 12 }}>
                          {dup.employeeId}
                        </td>
                        <td style={{ padding: 8 }}>{dup.day}</td>
                        <td style={{ padding: 8 }}>
                          <span
                            style={{
                              background: '#e74c3c',
                              color: 'white',
                              padding: '2px 8px',
                              borderRadius: 4,
                            }}
                          >
                            {dup.count} slots
                          </span>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              )}

              {/* HATEOAS-driven actions */}
              {result.links && (
                <div style={{ marginTop: 16 }}>
                  <HateoasActions resource={result} />
                </div>
              )}
            </div>
          )}
        </div>
      )}
    </div>
  );
}

function AuditTrailTab() {
  const [correlationId, setCorrelationId] = useState<string>('');
  const [employeeId, setEmployeeId] = useState<string>('');
  const [day, setDay] = useState<string>('');
  const [result, setResult] = useState<HypermediaResource | null>(null);
  const [loading, setLoading] = useState(false);

  async function query() {
    setLoading(true);
    try {
      let url = `${API_ENTRY_POINTS.auditTrail}?limit=50`;
      if (correlationId) url += `&correlationId=${correlationId}`;
      if (employeeId) url += `&employeeIdHex=${employeeId}`;
      if (day) url += `&day=${day}`;

      const res = await get(url, { enableHateoas: true });
      const data = await res.json();
      setResult(data);
    } catch (error) {
      setResult({ error: String(error) } as any);
    } finally {
      setLoading(false);
    }
  }

  return (
    <div style={{ background: '#f8f9fa', padding: 16, borderRadius: 4 }}>
      <h3>📋 Audit Trail Query</h3>
      <p style={{ color: '#666', marginBottom: 12 }}>
        Investigate specific requests using correlation ID, employee ID, or day. All filters are
        optional.
      </p>

      <div style={{ display: 'grid', gap: 12, marginBottom: 16 }}>
        <div>
          <label style={{ display: 'block', marginBottom: 4, fontWeight: 600 }}>
            Correlation ID (optional):
          </label>
          <input
            value={correlationId}
            onChange={(e) => setCorrelationId(e.target.value)}
            placeholder="e.g. corr-123-abc"
            style={{ width: '100%', padding: 8, borderRadius: 4, border: '1px solid #ddd' }}
          />
        </div>
        <div>
          <label style={{ display: 'block', marginBottom: 4, fontWeight: 600 }}>
            Employee ID (hex, optional):
          </label>
          <input
            value={employeeId}
            onChange={(e) => setEmployeeId(e.target.value)}
            placeholder="cccccccccccccccccccccccccccccccc"
            style={{ width: '100%', padding: 8, borderRadius: 4, border: '1px solid #ddd' }}
          />
        </div>
        <div>
          <label style={{ display: 'block', marginBottom: 4, fontWeight: 600 }}>
            Day (optional):
          </label>
          <input
            type="date"
            value={day}
            onChange={(e) => setDay(e.target.value)}
            style={{ width: '100%', padding: 8, borderRadius: 4, border: '1px solid #ddd' }}
          />
        </div>
      </div>

      <button
        onClick={query}
        disabled={loading}
        style={{
          padding: '10px 20px',
          background: '#9b59b6',
          color: 'white',
          border: 'none',
          borderRadius: 4,
          cursor: 'pointer',
        }}
      >
        {loading ? 'Querying...' : 'Query Audit Trail'}
      </button>

      {result && (
        <div style={{ marginTop: 20 }}>
          {(result as any).error ? (
            <div
              style={{
                background: '#fadbd8',
                padding: 16,
                borderRadius: 4,
                border: '1px solid #e74c3c',
              }}
            >
              <strong>❌ Error:</strong> {(result as any).error}
            </div>
          ) : (
            <>
              <div
                style={{
                  background: '#d6eaf8',
                  padding: 16,
                  borderRadius: 4,
                  border: '1px solid #3498db',
                }}
              >
                <strong>📊 Found {(result as any).count} audit event(s)</strong>
                {(result as any).events && (result as any).events.length > 0 && (
                <div style={{ marginTop: 12, maxHeight: 400, overflowY: 'auto' }}>
                  {(result as any).events.map((event: any, idx: number) => (
                    <div
                      key={idx}
                      style={{
                        background: 'white',
                        padding: 12,
                        marginBottom: 8,
                        borderRadius: 4,
                        border: '1px solid #bdc3c7',
                      }}
                    >
                      <div
                        style={{
                          display: 'grid',
                          gridTemplateColumns: 'auto 1fr',
                          gap: 8,
                          fontSize: 13,
                        }}
                      >
                        <strong>Correlation ID:</strong>
                        <span style={{ fontFamily: 'monospace' }}>{event.correlationId}</span>
                        <strong>Event Type:</strong>
                        <span>{event.eventType}</span>
                        <strong>Employee ID:</strong>
                        <span style={{ fontFamily: 'monospace', fontSize: 11 }}>
                          {event.employeeId || 'N/A'}
                        </span>
                        <strong>Result:</strong>
                        <span
                          style={{
                            padding: '2px 8px',
                            borderRadius: 4,
                            background: event.result === 'Success' ? '#27ae60' : '#e74c3c',
                            color: 'white',
                            fontWeight: 600,
                          }}
                        >
                          {event.result}
                        </span>
                        <strong>Created At:</strong>
                        <span>{new Date(event.createdAt).toLocaleString()}</span>
                        <strong>Details:</strong>
                        <pre
                          style={{
                            fontSize: 11,
                            background: '#ecf0f1',
                            padding: 8,
                            borderRadius: 4,
                            margin: 0,
                          }}
                        >
                          {JSON.stringify(event.details, null, 2)}
                        </pre>
                      </div>
                    </div>
                  ))}
                </div>
              )}
              </div>

              {/* HATEOAS-driven actions */}
              {result.links && (
                <div style={{ marginTop: 16 }}>
                  <HateoasActions resource={result} />
                </div>
              )}
            </>
          )}
        </div>
      )}
    </div>
  );
}

function ConstraintsTab() {
  const [deptId, setDeptId] = useState<string>('bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb');
  const [result, setResult] = useState<HypermediaResource | null>(null);
  const [loading, setLoading] = useState(false);

  async function check() {
    setLoading(true);
    try {
      const url = `${API_ENTRY_POINTS.checkConstraints}?deptIdHex=${deptId}`;
      const res = await get(url, { enableHateoas: true });
      const data = await res.json();
      setResult(data);
    } catch (error) {
      setResult({ error: String(error) } as any);
    } finally {
      setLoading(false);
    }
  }

  return (
    <div style={{ background: '#f8f9fa', padding: 16, borderRadius: 4 }}>
      <h3>⚠️ Constraint Violations</h3>
      <p style={{ color: '#666', marginBottom: 12 }}>
        Check for days where more than 3 slots were allocated (should never happen with proper
        locking).
      </p>

      <div style={{ marginBottom: 16 }}>
        <label style={{ display: 'block', marginBottom: 4, fontWeight: 600 }}>
          Department ID (hex) - optional:
        </label>
        <input
          value={deptId}
          onChange={(e) => setDeptId(e.target.value)}
          placeholder="Leave empty for all departments"
          style={{
            width: '100%',
            maxWidth: 400,
            padding: 8,
            borderRadius: 4,
            border: '1px solid #ddd',
          }}
        />
      </div>

      <button
        onClick={check}
        disabled={loading}
        style={{
          padding: '10px 20px',
          background: '#f39c12',
          color: 'white',
          border: 'none',
          borderRadius: 4,
          cursor: 'pointer',
        }}
      >
        {loading ? 'Checking...' : 'Check Constraints'}
      </button>

      {result && (
        <div style={{ marginTop: 20 }}>
          {(result as any).error ? (
            <div
              style={{
                background: '#fadbd8',
                padding: 16,
                borderRadius: 4,
                border: '1px solid #e74c3c',
              }}
            >
              <strong>❌ Error:</strong> {(result as any).error}
            </div>
          ) : (result as any).violationsFound === 0 ? (
            <div
              style={{
                background: '#d5f4e6',
                padding: 16,
                borderRadius: 4,
                border: '1px solid #27ae60',
              }}
            >
              <strong>✅ No Constraint Violations</strong>
              <p style={{ marginTop: 8, color: '#145a32' }}>
                All days respect the maximum of 3 slots. System integrity OK.
              </p>
            </div>
          ) : (
            <>
              <div
                style={{
                  background: '#fcf3cf',
                  padding: 16,
                  borderRadius: 4,
                  border: '1px solid #f39c12',
                }}
              >
                <strong>⚠️ Found {(result as any).violationsFound} Violation(s)</strong>
                {(result as any).violations && (result as any).violations.length > 0 && (
                <table style={{ width: '100%', marginTop: 12, borderCollapse: 'collapse' }}>
                  <thead>
                    <tr style={{ background: '#f39c12', color: 'white' }}>
                      <th style={{ padding: 8, textAlign: 'left' }}>Day</th>
                      <th style={{ padding: 8, textAlign: 'left' }}>Allocated</th>
                      <th style={{ padding: 8, textAlign: 'left' }}>Max</th>
                      <th style={{ padding: 8, textAlign: 'left' }}>Excess</th>
                    </tr>
                  </thead>
                  <tbody>
                    {(result as any).violations.map((viol: any, idx: number) => (
                      <tr key={idx} style={{ borderBottom: '1px solid #ddd', background: '#fff' }}>
                        <td style={{ padding: 8 }}>{viol.day}</td>
                        <td style={{ padding: 8 }}>
                          <strong>{viol.allocated}</strong>
                        </td>
                        <td style={{ padding: 8 }}>{viol.max}</td>
                        <td style={{ padding: 8 }}>
                          <span
                            style={{
                              background: '#e74c3c',
                              color: 'white',
                              padding: '2px 8px',
                              borderRadius: 4,
                            }}
                          >
                            +{viol.excess}
                          </span>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              )}
              </div>

              {/* HATEOAS-driven actions */}
              {result.links && (
                <div style={{ marginTop: 16 }}>
                  <HateoasActions resource={result} />
                </div>
              )}
            </>
          )}
        </div>
      )}
    </div>
  );
}
