import { LapTime } from './lap-time';

export interface DriverStandingRow {
  position: number;
  driverNumber: number;
  driverName: string;
  teamName: string;
  nameAcronym?: string | null;
  teamColor?: string | null;
  lapsCompleted: number;
  lastLapNumber: number;
  lastLapMs: number;
  bestLapMs: number;
  gapToLeaderMs: number;
  intervalMs: number;
  tireCompound?: string | null;
  tireAge?: number | null;
  isOverallFastest: boolean;
  isLastLapPersonalBest: boolean;
}

/**
 * Constrói a classificação (Leaderboard) a partir de uma lista de voltas.
 * Aceita voltas em ordem cronológica (ex: API histórica) ou ordem de chegada (ex: Live Timing).
 */
export function buildLeaderboard(laps: LapTime[]): DriverStandingRow[] {
  if (laps.length === 0) return [];

  const byDriver = new Map<
    number,
    {
      driverNumber: number;
      driverName: string;
      teamName: string;
      nameAcronym?: string | null;
      teamColor?: string | null;
      lapsCompleted: number;
      lastLapNumber: number;
      lastLapMs: number;
      bestLapMs: number;
      tireCompound?: string | null;
      tireAge?: number | null;
    }
  >();

  for (const lap of laps) {
    if (!lap.lapDurationMs || lap.lapDurationMs <= 0) continue;

    const existing = byDriver.get(lap.driverNumber);
    const driverName = lap.driver?.fullName || `Piloto #${lap.driverNumber}`;
    const teamName = lap.driver?.teamName || '—';

    if (!existing) {
      byDriver.set(lap.driverNumber, {
        driverNumber: lap.driverNumber,
        driverName,
        teamName,
        nameAcronym: lap.driver?.nameAcronym,
        teamColor: lap.driver?.teamColor,
        lapsCompleted: 1,
        lastLapNumber: lap.lapNumber,
        lastLapMs: lap.lapDurationMs,
        bestLapMs: lap.lapDurationMs,
        tireCompound: lap.tireCompound,
        tireAge: lap.tireAge,
      });
    } else {
      existing.lapsCompleted += 1;
      if (lap.driver?.fullName) existing.driverName = lap.driver.fullName;
      if (lap.driver?.teamName) existing.teamName = lap.driver.teamName;
      if (lap.driver?.nameAcronym) existing.nameAcronym = lap.driver.nameAcronym;
      if (lap.driver?.teamColor) existing.teamColor = lap.driver.teamColor;

      if (lap.lapDurationMs < existing.bestLapMs) {
        existing.bestLapMs = lap.lapDurationMs;
      }

      if (lap.lapNumber >= existing.lastLapNumber) {
        existing.lastLapNumber = lap.lapNumber;
        existing.lastLapMs = lap.lapDurationMs;
        existing.tireCompound = lap.tireCompound;
        existing.tireAge = lap.tireAge;
      }
    }
  }

  const sorted = Array.from(byDriver.values()).sort((a, b) => a.bestLapMs - b.bestLapMs);
  if (sorted.length === 0) return [];

  const leaderBestMs = sorted[0].bestLapMs;

  return sorted.map((entry, index) => {
    const previousBestMs = index === 0 ? leaderBestMs : sorted[index - 1].bestLapMs;
    return {
      position: index + 1,
      driverNumber: entry.driverNumber,
      driverName: entry.driverName,
      teamName: entry.teamName,
      nameAcronym: entry.nameAcronym,
      teamColor: entry.teamColor,
      lapsCompleted: entry.lapsCompleted,
      lastLapNumber: entry.lastLapNumber,
      lastLapMs: entry.lastLapMs,
      bestLapMs: entry.bestLapMs,
      gapToLeaderMs: entry.bestLapMs - leaderBestMs,
      intervalMs: entry.bestLapMs - previousBestMs,
      tireCompound: entry.tireCompound,
      tireAge: entry.tireAge,
      isOverallFastest: entry.bestLapMs === leaderBestMs,
      isLastLapPersonalBest: entry.lastLapMs === entry.bestLapMs,
    };
  });
}
