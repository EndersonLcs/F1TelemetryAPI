export interface DriverInfo {
  driverNumber: number;
  fullName: string;
  teamName: string;
  nameAcronym?: string | null;
  teamColor?: string | null;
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
