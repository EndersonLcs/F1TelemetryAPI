export interface DriverInfo {
  driverNumber: number;
  fullName: string;
  teamName: string;
}

export interface LapTime {
  id: string;
  sessionKey: number;
  driverNumber: number;
  lapNumber: number;
  lapDurationMs: number;
  tireCompound?: string | null;
  tireAge?: number | null;
  driver?: DriverInfo | null;
}
