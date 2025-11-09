import React, { useState } from 'react';
import { post, API_ENTRY_POINTS } from '../api';
import { DayResponseWithLinks } from '../types/hateoas';
import { HateoasActions } from '../components/HateoasActions';

export default function RequestDay() {
  const [response, setResponse] = useState<DayResponseWithLinks | null>(null);
  const [emp, setEmp] = useState<string>('cccccccccccccccccccccccccccccccc');
  const [day, setDay] = useState<string>(new Date().toISOString().slice(0, 10));

  async function submit() {
    const body = {
      periodIdHex: 'aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa',
      deptIdHex: 'bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb',
      employeeIdHex: emp,
      day,
    };

    // Use entry point (one of the few hardcoded URLs allowed)
    // Request HATEOAS links by enabling the option
    const res = await post(API_ENTRY_POINTS.allocateDay, body, {
      enableHateoas: true,
      headers: { 'Idempotency-Key': crypto.randomUUID() },
    });

    const data = await res.json();
    setResponse(data);
  }

  const handleActionComplete = (result: any) => {
    // Refresh the response after completing an action
    setResponse(result);
  };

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
        <input type="date" value={day} onChange={(e) => setDay(e.target.value)} />
        <button onClick={submit}>Solicitar</button>
      </div>
      {response && (
        <>
          <pre style={{ background: '#f6f6f6', padding: 8, marginTop: 12 }}>
            {JSON.stringify(response, null, 2)}
          </pre>

          {/* HATEOAS-driven actions - UI controlled by server via links */}
          <HateoasActions resource={response} onActionComplete={handleActionComplete} />
        </>
      )}
    </div>
  );
}
