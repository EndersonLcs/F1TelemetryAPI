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
            driver: { driverNumber: 1, fullName: 'Max Verstappen', teamName: 'Red Bull Racing' },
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

  it('auto-loads season, grand prix, sessions, leaderboard and fastest lap banner', () => {
    const text = (fixture.nativeElement as HTMLElement).textContent;
    expect(text).toContain('2024');
    expect(text).toContain('Brazil');
    expect(text).toContain('Interlagos');
    expect(text).toContain('Practice 1');
    expect(text).toContain('Max Verstappen');
    expect(text).toContain('1:11.512');
    expect(apiMock.getSeasons).toHaveBeenCalledTimes(1);
    expect(apiMock.getSessionsByGrandPrix).toHaveBeenCalledWith(1234);
    expect(apiMock.getLapTimesBySession).toHaveBeenCalledWith(9158);
  });

  it('switches between leaderboard and all laps view', () => {
    fixture.componentInstance.setViewMode('laps');
    fixture.detectChanges();

    const headers = Array.from((fixture.nativeElement as HTMLElement).querySelectorAll('th')).map((el) =>
      el.textContent?.trim()
    );
    expect(headers).toEqual(['VOLTA', 'PILOTO', 'EQUIPE', 'TEMPO', 'PNEU']);
  });
});
