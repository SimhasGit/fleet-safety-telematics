import { useEffect } from 'react';
import { MapContainer, TileLayer, CircleMarker, Popup, useMap } from 'react-leaflet';
import type { DrivingEvent } from '../types/api';

interface Props {
  events: DrivingEvent[];
}

const EVENT_COLOR: Record<string, string> = {
  Speeding:          '#e74c3c',
  HarshBraking:      '#e67e22',
  RapidAcceleration: '#8e44ad',
};

// Inner component that fits the map viewport to the actual event coordinates.
function BoundsFitter({ events }: { events: DrivingEvent[] }) {
  const map = useMap();
  useEffect(() => {
    if (events.length === 0) return;
    const lats = events.map(e => e.latitude);
    const lngs = events.map(e => e.longitude);
    const bounds: [[number, number], [number, number]] = [
      [Math.min(...lats), Math.min(...lngs)],
      [Math.max(...lats), Math.max(...lngs)],
    ];
    map.fitBounds(bounds, { padding: [40, 40] });
  }, [events, map]);
  return null;
}

export function EventsMap({ events }: Props) {
  // Initial center — overridden immediately by BoundsFitter once events load
  const center: [number, number] = [
    events.reduce((s, e) => s + e.latitude, 0) / events.length,
    events.reduce((s, e) => s + e.longitude, 0) / events.length,
  ];

  return (
    <div style={{ marginBottom: '2rem' }}>
      <h2 style={{ marginBottom: '0.75rem' }}>Event Map</h2>
      <div style={{ display: 'flex', gap: '1rem', marginBottom: '0.5rem', fontSize: '0.85rem' }}>
        {Object.entries(EVENT_COLOR).map(([type, color]) => (
          <span key={type} style={{ display: 'flex', alignItems: 'center', gap: 4 }}>
            <span style={{ width: 12, height: 12, borderRadius: '50%', background: color, display: 'inline-block' }} />
            {type}
          </span>
        ))}
      </div>

      <MapContainer
        center={center}
        zoom={11}
        style={{ height: 420, borderRadius: 8, border: '1px solid #ddd' }}
        key={events.length}
      >
        <TileLayer
          attribution='&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors'
          url="https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png"
        />

        {/* Auto-fit viewport to all event markers */}
        <BoundsFitter events={events} />

        {events.map(event => (
          <CircleMarker
            key={event.id}
            center={[event.latitude, event.longitude]}
            radius={7}
            pathOptions={{
              color:       EVENT_COLOR[event.eventType] ?? '#999',
              fillColor:   EVENT_COLOR[event.eventType] ?? '#999',
              fillOpacity: 0.85,
            }}
          >
            <Popup>
              <strong>{event.eventType}</strong><br />
              Driver: {event.driverId}<br />
              Vehicle: {event.vehicleId}<br />
              Speed: {event.speedKmh.toFixed(1)} km/h<br />
              Severity: {event.severity}<br />
              {new Date(event.timestamp).toLocaleString()}
            </Popup>
          </CircleMarker>
        ))}
      </MapContainer>
    </div>
  );
}
