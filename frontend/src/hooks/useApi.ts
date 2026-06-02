// Custom React hook that centralises all API calls.
// A hook is just a function that can use React's useState/useEffect.
import { useState, useEffect, useCallback } from 'react';
import axios from 'axios';
import type {
  DashboardSummary, DrivingEvent, Vehicle, Driver, IngestResult
} from '../types/api';

const BASE_URL = '/api'; // proxied by Vite to http://localhost:5000

// Generic hook factory — avoids repeating loading/error state logic
function useFetch<T>(url: string, deps: unknown[] = []) {
  const [data, setData]       = useState<T | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError]     = useState<string | null>(null);

  const fetch = useCallback(async () => {
    setLoading(true);
    setError(null);
    try {
      const res = await axios.get<T>(url);
      setData(res.data);
    } catch (e: unknown) {
      setError(axios.isAxiosError(e) ? e.message : 'Unknown error');
    } finally {
      setLoading(false);
    }
  }, [url]);

  useEffect(() => { fetch(); }, [fetch, ...deps]);

  return { data, loading, error, refetch: fetch };
}

// ---- Exported hooks --------------------------------------------------------

export function useDashboard() {
  return useFetch<DashboardSummary>(`${BASE_URL}/dashboard/summary`);
}

export function useEvents(params: {
  vehicleId?: string;
  driverId?:  string;
  eventType?: string;
  from?:      string;
  to?:        string;
}) {
  const query = new URLSearchParams(
    Object.fromEntries(Object.entries(params).filter(([, v]) => v))
  ).toString();
  return useFetch<DrivingEvent[]>(`${BASE_URL}/events${query ? '?' + query : ''}`,
                                  [JSON.stringify(params)]);
}

export function useVehicles() {
  return useFetch<Vehicle[]>(`${BASE_URL}/vehicles`);
}

export function useDrivers() {
  return useFetch<Driver[]>(`${BASE_URL}/drivers`);
}

// ---- Ingest (not a useFetch — it's a mutation, not a query) ----------------
export async function ingestCsv(file: File): Promise<IngestResult> {
  const formData = new FormData();
  formData.append('file', file);
  const res = await axios.post<IngestResult>(`${BASE_URL}/ingest`, formData, {
    headers: { 'Content-Type': 'multipart/form-data' },
  });
  return res.data;
}
