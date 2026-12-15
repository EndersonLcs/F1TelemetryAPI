import { buildLeaderboard } from './leaderboard';
import { LapTime } from './lap-time';

describe('buildLeaderboard', () => {
  it('returns empty array when there are no laps', () => {
    expect(buildLeaderboard([])).toEqual([]);
  });

  it('orders drivers by best lap time and computes gaps and intervals', () => {
    const laps: LapTime[] = [
      {
        id: '1',
        sessionKey: 9158,
        driverNumber: 44,
        lapNumber: 1,
        lapDurationMs: 72200,
        tireCompound: 'MEDIUM',
        tireAge: 1,
        driver: { driverNumber: 44, fullName: 'Lewis Hamilton', teamName: 'Mercedes' },
      },
      {
        id: '2',
        sessionKey: 9158,
        driverNumber: 1,
        lapNumber: 1,
        lapDurationMs: 71800,
        tireCompound: 'SOFT',
        tireAge: 1,
        driver: { driverNumber: 1, fullName: 'Max Verstappen', teamName: 'Red Bull Racing' },
      },
      {
        id: '3',
        sessionKey: 9158,
        driverNumber: 44,
        lapNumber: 2,
        lapDurationMs: 71950,
        tireCompound: 'SOFT',
        tireAge: 1,
        driver: { driverNumber: 44, fullName: 'Lewis Hamilton', teamName: 'Mercedes' },
      },
      {
        id: '4',
        sessionKey: 9158,
        driverNumber: 1,
        lapNumber: 2,
        lapDurationMs: 72100,
        tireCompound: 'SOFT',
        tireAge: 2,
        driver: { driverNumber: 1, fullName: 'Max Verstappen', teamName: 'Red Bull Racing' },
      },
      {
        id: '5',
        sessionKey: 9158,
        driverNumber: 16,
        lapNumber: 1,
        lapDurationMs: 72350,
        tireCompound: 'HARD',
        tireAge: 3,
        driver: { driverNumber: 16, fullName: 'Charles Leclerc', teamName: 'Ferrari' },
      },
    ];

    const board = buildLeaderboard(laps);

    expect(board).toHaveLength(3);

    // P1: Verstappen (best 71800, last 72100)
    expect(board[0].position).toBe(1);
    expect(board[0].driverNumber).toBe(1);
    expect(board[0].bestLapMs).toBe(71800);
    expect(board[0].lastLapMs).toBe(72100);
    expect(board[0].gapToLeaderMs).toBe(0);
    expect(board[0].intervalMs).toBe(0);
    expect(board[0].isOverallFastest).toBe(true);
    expect(board[0].isLastLapPersonalBest).toBe(false);
    expect(board[0].lapsCompleted).toBe(2);

    // P2: Hamilton (best 71950 == last 71950)
    expect(board[1].position).toBe(2);
    expect(board[1].driverNumber).toBe(44);
    expect(board[1].gapToLeaderMs).toBe(150);
    expect(board[1].intervalMs).toBe(150);
    expect(board[1].isOverallFastest).toBe(false);
    expect(board[1].isLastLapPersonalBest).toBe(true);

    // P3: Leclerc (best 72350, gap 550, interval 400)
    expect(board[2].position).toBe(3);
    expect(board[2].driverNumber).toBe(16);
    expect(board[2].gapToLeaderMs).toBe(550);
    expect(board[2].intervalMs).toBe(400);
  });
});
