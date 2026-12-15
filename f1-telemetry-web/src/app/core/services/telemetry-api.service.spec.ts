import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TelemetryApiService } from './telemetry-api.service';
import { API_CONFIG } from '../config/api.config';

describe('TelemetryApiService', () => {
  let service: TelemetryApiService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });

    service = TestBed.inject(TelemetryApiService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('fetches seasons from api/v1/historical/seasons', () => {
    service.getSeasons().subscribe((seasons) => {
      expect(seasons).toHaveLength(1);
      expect(seasons[0].year).toBe(2024);
    });

    const req = httpMock.expectOne(`${API_CONFIG.apiV1Url}/historical/seasons`);
    expect(req.request.method).toBe('GET');
    req.flush([{ year: 2024, grandPrixes: [] }]);
  });

  it('fetches sessions by Grand Prix meetingKey', () => {
    service.getSessionsByGrandPrix(1234).subscribe((sessions) => {
      expect(sessions[0].sessionKey).toBe(9158);
    });

    const req = httpMock.expectOne(`${API_CONFIG.apiV1Url}/historical/grandprix/1234/sessions`);
    expect(req.request.method).toBe('GET');
    req.flush([{ sessionKey: 9158, meetingKey: 1234, sessionName: 'Practice 1', dateStart: '2024-11-01T14:30:00Z' }]);
  });

  it('fetches lap times and fastest lap by sessionKey', () => {
    service.getLapTimesBySession(9158).subscribe((laps) => {
      expect(laps).toHaveLength(1);
    });
    const lapsReq = httpMock.expectOne(`${API_CONFIG.apiV1Url}/sessions/9158/laptimes`);
    expect(lapsReq.request.method).toBe('GET');
    lapsReq.flush([{ id: '1', sessionKey: 9158, driverNumber: 1, lapNumber: 1, lapDurationMs: 71500 }]);

    service.getFastestLapBySession(9158).subscribe((lap) => {
      expect(lap.driverNumber).toBe(1);
    });
    const fastestReq = httpMock.expectOne(`${API_CONFIG.apiV1Url}/sessions/9158/laptimes/fastest`);
    expect(fastestReq.request.method).toBe('GET');
    fastestReq.flush({ id: '1', sessionKey: 9158, driverNumber: 1, lapNumber: 1, lapDurationMs: 71500 });
  });
});
