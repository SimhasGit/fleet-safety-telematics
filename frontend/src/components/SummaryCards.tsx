import type { DashboardSummary } from '../types/api';

interface Props {
  summary: DashboardSummary;
}

// Small helper to make a coloured card
function Card({ label, value, color }: { label: string; value: number | string; color: string }) {
  return (
    <div style={{
      background: color,
      color: '#fff',
      borderRadius: 8,
      padding: '1.2rem 1.5rem',
      minWidth: 160,
      flex: 1,
      boxShadow: '0 2px 6px rgba(0,0,0,0.15)',
    }}>
      <div style={{ fontSize: '2rem', fontWeight: 700 }}>{value}</div>
      <div style={{ fontSize: '0.85rem', opacity: 0.9, marginTop: 4 }}>{label}</div>
    </div>
  );
}

export function SummaryCards({ summary }: Props) {
  const { totalEvents, countByType, topRiskyDrivers } = summary;
  const topDriver = topRiskyDrivers[0];

  return (
    <div style={{ display: 'flex', gap: '1rem', flexWrap: 'wrap', marginBottom: '1.5rem' }}>
      <Card label="Total Events"          value={totalEvents}                        color="#2c3e50" />
      <Card label="Speeding"              value={countByType.Speeding ?? 0}          color="#e74c3c" />
      <Card label="Harsh Braking"         value={countByType.HarshBraking ?? 0}      color="#e67e22" />
      <Card label="Rapid Acceleration"    value={countByType.RapidAcceleration ?? 0} color="#8e44ad" />
      {topDriver && (
        <Card
          label={`Riskiest Driver: ${topDriver.driverName}`}
          value={`${topDriver.eventCount} events`}
          color="#c0392b"
        />
      )}
    </div>
  );
}
