import React, { useState } from 'react';
import RequestDay from './pages/RequestDay';
import RequestWeek from './pages/RequestWeek';
import HR from './pages/HR';
import Admin from './pages/Admin';

export default function App() {
  const [tab, setTab] = useState<'day' | 'week' | 'hr' | 'admin'>('day');

  const buttonStyle = (isActive: boolean) => ({
    padding: '10px 20px',
    background: isActive ? '#3498db' : '#ecf0f1',
    color: isActive ? 'white' : '#2c3e50',
    border: 'none',
    borderRadius: 4,
    cursor: 'pointer',
    fontWeight: isActive ? 600 : 400,
    transition: 'all 0.2s',
  });

  return (
    <div
      style={{
        fontFamily: '-apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, sans-serif',
        padding: 24,
        maxWidth: 1200,
        margin: '0 auto',
        background: '#f5f5f5',
        minHeight: '100vh',
      }}
    >
      <div
        style={{
          background: 'white',
          padding: 24,
          borderRadius: 8,
          boxShadow: '0 2px 8px rgba(0,0,0,0.1)',
        }}
      >
        <h1 style={{ margin: 0, color: '#2c3e50' }}>Vacation Allocation System</h1>
        <p style={{ color: '#7f8c8d', fontSize: 14, marginTop: 4 }}>
          Piloto NodeJs - TypeScript + MySQL + TypeORM
        </p>

        <div
          style={{
            display: 'flex',
            gap: 8,
            margin: '20px 0',
            paddingBottom: 16,
            borderBottom: '2px solid #ecf0f1',
          }}
        >
          <button onClick={() => setTab('day')} style={buttonStyle(tab === 'day')}>
            👤 Worker - Day
          </button>
          <button onClick={() => setTab('week')} style={buttonStyle(tab === 'week')}>
            📆 Worker - Week
          </button>
          <button onClick={() => setTab('hr')} style={buttonStyle(tab === 'hr')}>
            👔 HR
          </button>
          <button onClick={() => setTab('admin')} style={buttonStyle(tab === 'admin')}>
            ⚙️ Admin
          </button>
        </div>

        <div style={{ marginTop: 20 }}>
          {tab === 'day' && <RequestDay />}
          {tab === 'week' && <RequestWeek />}
          {tab === 'hr' && <HR />}
          {tab === 'admin' && <Admin />}
        </div>

        <div
          style={{
            marginTop: 32,
            paddingTop: 16,
            borderTop: '1px solid #ecf0f1',
            fontSize: 12,
            color: '#7f8c8d',
            textAlign: 'center',
          }}
        >
          <p>
            <strong>Demo IDs:</strong> periodId=<code>aaaaaaaa...</code>, deptId=
            <code>bbbbbbbb...</code>, employeeId=<code>cccccccc...</code>
          </p>
          <p style={{ marginTop: 8 }}>
            Run <code>POST /admin/bootstrap</code> to initialize test data
          </p>
        </div>
      </div>
    </div>
  );
}
