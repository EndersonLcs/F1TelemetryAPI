import { DriverInfo } from './lap-time';

export interface PitStop {
  id: string;
  sessionKey: number;
  driverNumber: number;
  lapNumber: number;
  pitDurationMs: number;
  driver?: DriverInfo | null;
}

export interface RaceControlEvent {
  id: string;
  sessionKey: number;
  date: string;
  lapNumber?: number | null;
  category: string;
  flag?: string | null;
  scope?: string | null;
  driverNumber?: number | null;
  message: string;
}

export interface SeasonSyncResult {
  year: number;
  grandPrixesSynced: number;
  sessionsSynced: number;
}

export interface SessionSyncResult {
  sessionKey: number;
  driversSynced: number;
  lapsSynced: number;
  pitStopsSynced: number;
  raceControlEventsSynced: number;
}
