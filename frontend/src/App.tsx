import { useState, useCallback } from 'react';
import { useDashboard, useEvents } from './hooks/useApi';
import { SummaryCards }  from './components/SummaryCards';
import { EventsTable }   from './components/EventsTable';
import { EventsMap }     from './components/EventsMap';
import { EventsChart }   from './components/EventsChart';
import { IngestPanel }   from './components/IngestPanel';

export default function App() {
  // A counter we bump after ingest to force dashboard refetch
  const [refreshKey, setRefreshKey] = useState(0);
  const onIngested = useCallback(() => setRefreshKey(k => k + 1), []);

  const { data: summary, loading: summaryLoading, error: summaryError } = useDashboard();
  // Load all events for the map (no filters, higher limit)
  const { data: allEvents } = useEvents({});

  return (
    <div style={{ fontFamily: 'system-ui, sans-serif', maxWidth: 1200, margin: '0 auto', padding: '1.5rem' }}>
      {/* Header */}
      <header style={{
        display: 'flex', alignItems: 'center', gap: '1rem',
        marginBottom: '1.5rem', borderBottom: '2px solid #2c3e50', paddingBottom: '0.75rem'
      }}>
        <span style={{ fontSize: '1.8rem' }}>🚚</span>
        <div>
          <h1 style={{ margin: 0, fontSize: '1.4rem', color: '#2c3e50' }}>
            Fleet Safety Telematics Dashboard
          </h1>
          <p style={{ margin: 0, fontSize: '0.85rem', color: '#666' }}>
            Real-time driving event monitoring for fleet safety managers
          </p>
        </div>
      </header>

      {/* Ingest panel */}
      <IngestPanel onIngested={onIngested} />

      {/* Summary cards */}
      {summaryLoading && <p>Loading summary…</p>}
      {summaryError   && <p style={{ color: 'red' }}>Error: {summaryError}</p>}
      {summary && <SummaryCards summary={summary} />}

      {/* Chart */}
      {summary && <EventsChart data={summary.eventsOverTime} />}

      {/* Map */}
      {allEvents && allEvents.length > 0 && <EventsMap events={allEvents} />}

      {/* Events table with filters */}
      <EventsTable key={refreshKey} />
    </div>
  );
}
