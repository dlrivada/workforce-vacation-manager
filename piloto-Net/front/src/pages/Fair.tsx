import React, { useState } from 'react';
import { post } from '../api';

export default function Fair() {
  const [commitOut, setCommitOut] = useState<any>(null);
  const [intentOut, setIntentOut] = useState<any>(null);
  const [revealOut, setRevealOut] = useState<any>(null);

  const [seed, setSeed] = useState<string>(''.padEnd(64, 'a')); // 32 bytes hex
  const [emp, setEmp] = useState<string>('eeeeeeeeeeeeeeeeeeeeeeeeeeeeeeee');
  const [day, setDay] = useState<string>(new Date().toISOString().slice(0, 10));

  async function doCommit() {
    // hash = sha256(seed) pre-calculado en backend real; aquí lo recalculamos client-side? En piloto, se envía seedHash ya calculado fuera
    const res = await post('/fair/commit', {
      periodIdHex: 'aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa',
      deptIdHex: 'bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb',
      day,
      seedHashHex: seed /* simplificado */,
    });
    setCommitOut(await res.json());
  }
  async function doIntent() {
    const res = await post('/fair/intent', {
      periodIdHex: 'aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa',
      deptIdHex: 'bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb',
      day,
      employeeIdHex: emp,
      requestTs: new Date().toISOString(),
    });
    setIntentOut(await res.json());
  }
  async function doReveal() {
    const res = await post('/fair/reveal', {
      periodIdHex: 'aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa',
      deptIdHex: 'bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb',
      day,
      seedHex: seed,
    });
    setRevealOut(await res.json());
  }
  return (
    <div>
      <h2>Ventana justa (commit → intents → reveal)</h2>
      <div style={{ display: 'grid', gap: 8, gridTemplateColumns: '1fr' }}>
        <label>
          Seed (hex 64 chars):{' '}
          <input value={seed} onChange={(e) => setSeed(e.target.value)} style={{ width: 420 }} />
        </label>
        <label>
          Empleado (hex):{' '}
          <input value={emp} onChange={(e) => setEmp(e.target.value)} style={{ width: 420 }} />
        </label>
        <label>
          Día: <input type="date" value={day} onChange={(e) => setDay(e.target.value)} />
        </label>
        <div style={{ display: 'flex', gap: 8 }}>
          <button onClick={doCommit}>Commit</button>
          <button onClick={doIntent}>Intent</button>
          <button onClick={doReveal}>Reveal & Asignar</button>
        </div>
      </div>
      {commitOut && (
        <pre style={{ background: '#f6f6f6', padding: 8, marginTop: 12 }}>
          {JSON.stringify(commitOut, null, 2)}
        </pre>
      )}
      {intentOut && (
        <pre style={{ background: '#f6f6f6', padding: 8, marginTop: 12 }}>
          {JSON.stringify(intentOut, null, 2)}
        </pre>
      )}
      {revealOut && (
        <pre style={{ background: '#f6f6f6', padding: 8, marginTop: 12 }}>
          {JSON.stringify(revealOut, null, 2)}
        </pre>
      )}
    </div>
  );
}
