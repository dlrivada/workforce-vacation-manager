import React, { useState } from 'react';
import { post } from '../api';

export default function RequestWeek() {
  const [out, setOut] = useState<any>(null);
  const [emp, setEmp] = useState<string>('dddddddddddddddddddddddddddddddd');
  const [start, setStart] = useState<string>(new Date().toISOString().slice(0, 10));

  async function submit() {
    const body = {
      periodIdHex: 'aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa',
      deptIdHex: 'bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb',
      employeeIdHex: emp,
      startDay: start,
    };
    const res = await post('/requests/week', body);
    setOut(await res.json());
  }

  return (
    <div>
      <h2>Solicitud de semana (7 días)</h2>
      <div style={{ display: 'flex', gap: 8 }}>
        <input
          value={emp}
          onChange={(e) => setEmp(e.target.value)}
          placeholder="employeeId hex"
          style={{ width: 360 }}
        />
        <input type="date" value={start} onChange={(e) => setStart(e.target.value)} />
        <button onClick={submit}>Solicitar</button>
      </div>
      {out && (
        <pre style={{ background: '#f6f6f6', padding: 8, marginTop: 12 }}>
          {JSON.stringify(out, null, 2)}
        </pre>
      )}
    </div>
  );
}
