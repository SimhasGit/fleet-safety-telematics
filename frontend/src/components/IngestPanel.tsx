import { useState, useRef } from 'react';
import { ingestCsv } from '../hooks/useApi';
import type { IngestResult } from '../types/api';

interface Props {
  onIngested: () => void; // callback to refresh dashboard after upload
}

export function IngestPanel({ onIngested }: Props) {
  const [result,   setResult]   = useState<IngestResult | null>(null);
  const [loading,  setLoading]  = useState(false);
  const [error,    setError]    = useState<string | null>(null);
  const fileRef = useRef<HTMLInputElement>(null);

  async function handleUpload() {
    const file = fileRef.current?.files?.[0];
    if (!file) return;
    setLoading(true); setError(null); setResult(null);
    try {
      const r = await ingestCsv(file);
      setResult(r);
      onIngested(); // tell parent to refetch dashboard data
    } catch (e: unknown) {
      setError(String(e));
    } finally {
      setLoading(false);
    }
  }

  return (
    <div style={{
      background: '#f8f9fa', border: '1px solid #dee2e6', borderRadius: 8,
      padding: '1rem 1.5rem', marginBottom: '1.5rem'
    }}>
      <h3 style={{ margin: '0 0 0.75rem' }}>Ingest Telematics CSV</h3>
      <div style={{ display: 'flex', gap: '0.75rem', alignItems: 'center', flexWrap: 'wrap' }}>
        <input ref={fileRef} type="file" accept=".csv" style={{ fontSize: '0.9rem' }} />
        <button
          onClick={handleUpload}
          disabled={loading}
          style={{
            padding: '6px 16px', background: '#2c3e50', color: '#fff',
            border: 'none', borderRadius: 4, cursor: 'pointer', fontSize: '0.9rem'
          }}
        >
          {loading ? 'Processing…' : 'Upload & Process'}
        </button>
      </div>

      {error && <p style={{ color: 'red', marginTop: 8 }}>Error: {error}</p>}

      {result && (
        <div style={{ marginTop: '0.75rem', fontSize: '0.9rem', color: '#27ae60' }}>
          ✓ Processed {result.readingsProcessed} readings →{' '}
          <strong>{result.eventsDetected} events detected</strong>
          {result.newVehicles > 0 && `, ${result.newVehicles} new vehicle(s)`}
          {result.newDrivers  > 0 && `, ${result.newDrivers} new driver(s)`}
        </div>
      )}
    </div>
  );
}
