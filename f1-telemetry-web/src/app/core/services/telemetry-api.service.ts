import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { API_CONFIG } from '../config/api.config';
import { Season, Session } from '../models/historical';
import { LapTime } from '../models/lap-time';
import {
  PitStop,
  RaceControlEvent,
  SeasonSyncResult,
  SessionSyncResult,
} from '../models/telemetry-events';

@Injectable({
  providedIn: 'root',
})
export class TelemetryApiService {
  private readonly baseUrl = API_CONFIG.apiV1Url;

  constructor(private http: HttpClient) {}

  getSeasons(): Observable<Season[]> {
    return this.http.get<Season[]>(`${this.baseUrl}/historical/seasons`);
  }

  getSessionsByGrandPrix(meetingKey: number): Observable<Session[]> {
    return this.http.get<Session[]>(`${this.baseUrl}/historical/grandprix/${meetingKey}/sessions`);
  }

  getLapTimesBySession(sessionKey: number): Observable<LapTime[]> {
    return this.http.get<LapTime[]>(`${this.baseUrl}/sessions/${sessionKey}/laptimes`);
  }

  getFastestLapBySession(sessionKey: number): Observable<LapTime> {
    return this.http.get<LapTime>(`${this.baseUrl}/sessions/${sessionKey}/laptimes/fastest`);
  }

  getPitStopsBySession(sessionKey: number): Observable<PitStop[]> {
    return this.http.get<PitStop[]>(`${this.baseUrl}/sessions/${sessionKey}/pitstops`);
  }

  getRaceControlBySession(sessionKey: number): Observable<RaceControlEvent[]> {
    return this.http.get<RaceControlEvent[]>(`${this.baseUrl}/sessions/${sessionKey}/racecontrol`);
  }

  syncSeason(year: number): Observable<SeasonSyncResult> {
    return this.http.post<SeasonSyncResult>(`${this.baseUrl}/sync/seasons/${year}`, {});
  }

  syncSession(sessionKey: number): Observable<SessionSyncResult> {
    return this.http.post<SessionSyncResult>(`${this.baseUrl}/sync/sessions/${sessionKey}`, {});
  }

  seedDevData(): Observable<{ message: string }> {
    return this.http.post<{ message: string }>(`${this.baseUrl}/historical/seed`, {});
  }
}
