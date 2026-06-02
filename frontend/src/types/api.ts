// TypeScript interfaces that mirror the backend DTOs.
// Keeping types explicit catches typos and missing fields at compile time.

export type EventType = 'Speeding' | 'HarshBraking' | 'RapidAcceleration';
export type Severity  = 'Low' | 'Medium' | 'High';

export interface DrivingEvent {
  id:        number;
  vehicleId: string;
  driverId:  string;
  eventType: EventType;
  timestamp: string;   // ISO 8601 string from JSON
  speedKmh:  number;
  latitude:  number;
  longitude: number;
  severity:  Severity;
  details:   string;
}

export interface Vehicle {
  vehicleId:          string;
  registrationNumber: string;
  make:               string;
  model:              string;
}

export interface Driver {
  driverId: string;
  name:     string;
}

export interface RiskyDriver {
  driverId:   string;
  driverName: string;
  eventCount: number;
}

export interface EventsOverTime {
  date:  string;
  count: number;
}

export interface DashboardSummary {
  totalEvents:    number;
  countByType:    Record<EventType, number>;
  topRiskyDrivers: RiskyDriver[];
  eventsOverTime:  EventsOverTime[];
}

export interface IngestResult {
  readingsProcessed: number;
  eventsDetected:    number;
  newVehicles:       number;
  newDrivers:        number;
}
