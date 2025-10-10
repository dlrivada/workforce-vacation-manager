import * as React from 'react';
import { useState } from 'react';
import { post } from '../api';

export default function RequestDay() {
  const [out, setOut] = useState<any>(null);
  const [emp, setEmp] = useState<string>('cccccccccccccccccccccccccccccccc'); // DevSkim: ignore DS173237
  const [day, setDay] = useState<string>(new Date().toISOString().slice(0, 10));

  async function submit() {
    // PILOT PROJECT - Hardcoded demo IDs
    const body = {
      periodIdHex: 'aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa', // DevSkim: ignore DS173237
      deptIdHex: 'bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb', // DevSkim: ignore DS173237
      employeeIdHex: emp,
      day,
    };
    const res = await post('/requests/day', body, { 'Idempotency-Key': crypto.randomUUID() });
    setOut(await res.json());
  }

  return (
    <div>
      <h2>Solicitud de día</h2>
      <div style={{ display: 'flex', gap: 8 }}>
        <input
          value={emp}
          onChange={(e) => setEmp(e.target.value)}
          placeholder="employeeId hex"
          style={{ width: 360 }}
        />
        <input
          type="date"
          value={day}
          onChange={(e) => setDay(e.target.value)}
          placeholder="Selecciona una fecha"
          title="Fecha de solicitud"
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
