import * as React from 'react';
import { useState } from 'react';
import RequestDay from './pages/RequestDay';
import RequestWeek from './pages/RequestWeek';
import Fair from './pages/Fair';
import HR from './pages/HR';
import Admin from './pages/Admin';
import './App.css';

export default function App() {
  const [tab, setTab] = useState<'day' | 'week' | 'fair' | 'hr' | 'admin'>('day');

  return (
    <div className="app-container">
      <div className="app-card">
        <div className="app-header">
          <h1 className="app-title">Vacation Allocation System</h1>
          <div className="app-protocols">
            <span className="protocol-badge">HTTP/1.1</span>
            <span className="protocol-badge">HTTP/2</span>
            <span className="protocol-badge http3">HTTP/3</span>
          </div>
        </div>
        <p className="app-subtitle">Piloto .NET - C# 13 + PostgreSQL + Dapper (Micro-ORM)</p>

        <div className="app-tabs">
          <button
            onClick={() => setTab('day')}
            className={`tab-button ${tab === 'day' ? 'active' : 'inactive'}`}
          >
            👤 Worker - Day
          </button>
          <button
            onClick={() => setTab('week')}
            className={`tab-button ${tab === 'week' ? 'active' : 'inactive'}`}
          >
            📆 Worker - Week
          </button>
          <button
            onClick={() => setTab('fair')}
            className={`tab-button ${tab === 'fair' ? 'active' : 'inactive'}`}
          >
            🎲 Fair Window
          </button>
          <button
            onClick={() => setTab('hr')}
            className={`tab-button ${tab === 'hr' ? 'active' : 'inactive'}`}
          >
            👔 HR
          </button>
          <button
            onClick={() => setTab('admin')}
            className={`tab-button ${tab === 'admin' ? 'active' : 'inactive'}`}
          >
            ⚙️ Admin
          </button>
        </div>

        <div className="app-content">
          {tab === 'day' && <RequestDay />}
          {tab === 'week' && <RequestWeek />}
          {tab === 'fair' && <Fair />}
          {tab === 'hr' && <HR />}
          {tab === 'admin' && <Admin />}
        </div>

        <div className="app-footer">
          <p>
            <strong>Demo IDs:</strong> periodId=<code>aaaaaaaa...</code>, deptId=
            <code>bbbbbbbb...</code>, employeeId=<code>eeeeeeee...</code>
          </p>
          <p>
            Run <code>POST /admin/bootstrap</code> to initialize test data | Access via HTTPS:{' '}
            <code>https://localhost:5000</code>
          </p>
        </div>
      </div>
    </div>
  );
}
