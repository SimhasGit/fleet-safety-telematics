import { useState } from 'react';
import { useEvents } from '../hooks/useApi';

const SEVERITY_COLOR: Record<string, string> = {
  Low:    '#27ae60',
  Medium: '#e67e22',
  High:   '#e74c3c',
};

const EVENT_COLOR: Record<string, string> = {
  Speeding:           '#e74c3c',
  HarshBraking:       '#e67e22',
  RapidAcceleration:  '#8e44ad',
};

export function EventsTable() {
  const [vehicleId, setVehicleId] = useState('');
  const [driverId,  setDriverId]  = useState('');
  const [eventType, setEventType] = useState('');
  const [from,      setFrom]      = useState('');
  const [to,        setTo]        = useState('');

  const { data: events, loading, error } = useEvents({
    vehicleId: vehicleId || undefined,
    driverId:  driverId  || undefined,
    eventType: eventType || undefined,
    from:      from      || undefined,
    to:        to        || undefined,
  });

  return (
    <div style={{ marginBottom: '2rem' }}>
      <h2 style={{ marginBottom: '1rem' }}>Events</h2>

      {/* Filters */}
      <div style={{ display: 'flex', gap: '0.75rem', flexWrap: 'wrap', marginBottom: '1rem' }}>
        <input
          placeholder="Vehicle ID"
          value={vehicleId}
          onChange={e => setVehicleId(e.target.value)}
          style={inputStyle}
        />
        <input
          placeholder="Driver ID"
          value={driverId}
          onChange={e => setDriverId(e.target.value)}
          style={inputStyle}
        />
        <select value={eventType} onChange={e => setEventType(e.target.value)} style={inputStyle}>
          <option value="">All types</option>
          <option value="Speeding">Speeding</option>
          <option value="HarshBraking">Harsh Braking</option>
          <option value="RapidAcceleration">Rapid Acceleration</option>
        </select>
        <input type="date" value={from} onChange={e => setFrom(e.target.value)}  style={inputStyle} />
        <input type="date" value={to}   onChange={e => setTo(e.target.value)}    style={inputStyle} />
      </div>

      {loading && <p>Loading events…</p>}
      {error   && <p style={{ color: 'red' }}>Error: {error}</p>}

      {events && (
        <div style={{ overflowX: 'auto' }}>
          <table style={{ width: '100%', borderCollapse: 'collapse', fontSize: '0.9rem' }}>
            <thead>
              <tr style={{ background: '#f4f4f4', textAlign: 'left' }}>
                {['ID','Vehicle','Driver','Type','Severity','Speed (km/h)','Timestamp','Details'].map(h => (
                  <th key={h} style={{ padding: '8px 12px', borderBottom: '2px solid #ddd' }}>{h}</th>
                ))}
              </tr>
            </thead>
            <tbody>
              {events.length === 0 && (
                <tr><td colSpan={8} style={{ padding: 12, color: '#999' }}>No events found.</td></tr>
              )}
              {events.map(e => (
                <tr key={e.id} style={{ borderBottom: '1px solid #eee' }}>
                  <td style={cell}>{e.id}</td>
                  <td style={cell}>{e.vehicleId}</td>
                  <td style={cell}>{e.driverId}</td>
                  <td style={cell}>
                    <span style={{
                      background: EVENT_COLOR[e.eventType] ?? '#999',
                      color: '#fff', borderRadius: 4,
                      padding: '2px 8px', fontSize: '0.8rem'
                    }}>
                      {e.eventType}
                    </span>
                  </td>
                  <td style={cell}>
                    <span style={{
                      color: SEVERITY_COLOR[e.severity] ?? '#333',
                      fontWeight: 600
                    }}>
                      {e.severity}
                    </span>
                  </td>
                  <td style={cell}>{e.speedKmh.toFixed(1)}</td>
                  <td style={cell}>{new Date(e.timestamp).toLocaleString()}</td>
                  <td style={{ ...cell, maxWidth: 250, whiteSpace: 'nowrap', overflow: 'hidden', textOverflow: 'ellipsis' }}>
                    {e.details}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}

const inputStyle: React.CSSProperties = {
  padding: '6px 10px', border: '1px solid #ccc', borderRadius: 4, fontSize: '0.9rem',
};
const cell: React.CSSProperties = { padding: '8px 12px' };
