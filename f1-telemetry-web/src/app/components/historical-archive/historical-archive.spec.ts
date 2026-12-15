import { ComponentFixture, TestBed } from '@angular/core/testing';
import { of } from 'rxjs';
import { vi } from 'vitest';
import { HistoricalArchiveComponent } from './historical-archive';
import { TelemetryApiService } from '../../core/services/telemetry-api.service';

describe('HistoricalArchiveComponent', () => {
  let fixture: ComponentFixture<HistoricalArchiveComponent>;
  let apiMock: {
    getSeasons: ReturnType<typeof vi.fn>;
    getSessionsByGrandPrix: ReturnType<typeof vi.fn>;
    getLapTimesBySession: ReturnType<typeof vi.fn>;
    getFastestLapBySession: ReturnType<typeof vi.fn>;
    getPitStopsBySession: ReturnType<typeof vi.fn>;
    getRaceControlBySession: ReturnType<typeof vi.fn>;
    syncSeason: ReturnType<typeof vi.fn>;
    syncSession: ReturnType<typeof vi.fn>;
    seedDevData: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    apiMock = {
      getSeasons: vi.fn().mockReturnValue(
        of([
          {
            year: 2024,
            grandPrixes: [
              {
                meetingKey: 1234,
                seasonYear: 2024,
                roundNumber: 21,
                countryName: 'Brazil',
                circuitShortName: 'Interlagos',
              },
            ],
          },
        ])
      ),
      getSessionsByGrandPrix: vi.fn().mockReturnValue(
        of([
          {
            sessionKey: 9158,
            meetingKey: 1234,
            sessionName: 'Practice 1',
            dateStart: '2024-11-01T14:30:00Z',
          },
        ])
      ),
      getLapTimesBySession: vi.fn().mockReturnValue(
        of([
          {
            id: 'lap-1',
            sessionKey: 9158,
            driverNumber: 1,
            lapNumber: 2,
            lapDurationMs: 71512,
            tireCompound: 'SOFT',
            tireAge: 2,
            driver: {
              driverNumber: 1,
              fullName: 'Max Verstappen',
              teamName: 'Red Bull Racing',
              nameAcronym: 'VER',
              teamColor: '3671C6',
            },
          },
        ])
      ),
      getFastestLapBySession: vi.fn().mockReturnValue(
        of({
          id: 'lap-1',
          sessionKey: 9158,
          driverNumber: 1,
          lapNumber: 2,
          lapDurationMs: 71512,
          tireCompound: 'SOFT',
          tireAge: 2,
          driver: { driverNumber: 1, fullName: 'Max Verstappen', teamName: 'Red Bull Racing' },
        })
      ),
      getPitStopsBySession: vi.fn().mockReturnValue(
        of([
          {
            id: 'pit-1',
            sessionKey: 9158,
            driverNumber: 44,
            lapNumber: 2,
            pitDurationMs: 21450,
            driver: { driverNumber: 44, fullName: 'Lewis Hamilton', teamName: 'Mercedes', teamColor: '27F4D2' },
          },
        ])
      ),
      getRaceControlBySession: vi.fn().mockReturnValue(
        of([
          {
            id: 'rc-1',
            sessionKey: 9158,
            date: '2024-11-01T15:00:00Z',
            lapNumber: 2,
            category: 'SafetyCar',
            flag: null,
            scope: 'Track',
            driverNumber: null,
            message: 'SAFETY CAR DEPLOYED',
          },
        ])
      ),
      syncSeason: vi.fn().mockReturnValue(of({ year: 2024, grandPrixesSynced: 24, sessionsSynced: 120 })),
      syncSession: vi.fn().mockReturnValue(
        of({ sessionKey: 9158, driversSynced: 20, lapsSynced: 500, pitStopsSynced: 18, raceControlEventsSynced: 22 })
      ),
      seedDevData: vi.fn().mockReturnValue(of({ message: 'Seeded' })),
    };

    await TestBed.configureTestingModule({
      imports: [HistoricalArchiveComponent],
      providers: [{ provide: TelemetryApiService, useValue: apiMock }],
    }).compileComponents();

    fixture = TestBed.createComponent(HistoricalArchiveComponent);
    fixture.detectChanges();
    await fixture.whenStable();
  });

  it('auto-loads season, grand prix, sessions, leaderboard, pit stops and race control', () => {
    const text = (fixture.nativeElement as HTMLElement).textContent;
    expect(text).toContain('2024');
    expect(text).toContain('Brazil');
    expect(text).toContain('Practice 1');
    expect(text).toContain('Max Verstappen');
    expect(text).toContain('1:11.512');
    expect(text).toContain('Pit Stops (1)');
    expect(text).toContain('Direção de Prova (1)');
    expect(apiMock.getPitStopsBySession).toHaveBeenCalledWith(9158);
    expect(apiMock.getRaceControlBySession).toHaveBeenCalledWith(9158);
  });

  it('renders pit stops and race control views', () => {
    fixture.componentInstance.setViewMode('pitstops');
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('21.450s');
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Lewis Hamilton');

    fixture.componentInstance.setViewMode('racecontrol');
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('SAFETY CAR DEPLOYED');
  });

  it('triggers OpenF1 season and session sync actions', () => {
    fixture.componentInstance.syncSeasonFromOpenF1();
    expect(apiMock.syncSeason).toHaveBeenCalledWith(2024);

    fixture.componentInstance.syncSelectedSessionFromOpenF1();
    expect(apiMock.syncSession).toHaveBeenCalledWith(9158);
  });
});
