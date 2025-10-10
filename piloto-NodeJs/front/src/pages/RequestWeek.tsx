import * as React from 'react';
import { useState } from 'react';
import { post } from '../api';

export default function RequestWeek() {
  const [out, setOut] = useState<any>(null);
  const [emp, setEmp] = useState<string>('dddddddddddddddddddddddddddddddd'); // DevSkim: ignore DS173237
  const [start, setStart] = useState<string>(new Date().toISOString().slice(0, 10));

  async function submit() {
    // PILOT PROJECT - Hardcoded demo IDs
    const body = {
      periodIdHex: 'aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa', // DevSkim: ignore DS173237
      deptIdHex: 'bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb', // DevSkim: ignore DS173237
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
        <input
          type="date"
          value={start}
          onChange={(e) => setStart(e.target.value)}
          placeholder="Fecha de inicio"
          title="Selecciona la fecha de inicio"
        />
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
