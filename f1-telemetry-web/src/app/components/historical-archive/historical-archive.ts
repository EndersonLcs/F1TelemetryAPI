import { Component, OnInit, computed, signal } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { catchError, forkJoin, of } from 'rxjs';
import { TelemetryApiService } from '../../core/services/telemetry-api.service';
import { GrandPrix, Season, Session } from '../../core/models/historical';
import { LapTime } from '../../core/models/lap-time';
import { buildLeaderboard } from '../../core/models/leaderboard';
import { PitStop, RaceControlEvent } from '../../core/models/telemetry-events';
import { LapTimeFormatPipe } from '../../core/pipes/lap-time-format-pipe';
import { GapFormatPipe } from '../../core/pipes/gap-format-pipe';

export type ArchiveViewMode = 'leaderboard' | 'laps' | 'pitstops' | 'racecontrol';

@Component({
  selector: 'app-historical-archive',
  standalone: true,
  imports: [CommonModule, DatePipe, LapTimeFormatPipe, GapFormatPipe],
  templateUrl: './historical-archive.html',
  styleUrl: './historical-archive.scss',
})
export class HistoricalArchiveComponent implements OnInit {
  readonly availableSyncYears = [2023, 2024, 2025, 2026];
  readonly syncYear = signal<number>(2024);

  readonly seasons = signal<Season[]>([]);
  readonly selectedSeason = signal<Season | null>(null);
  readonly selectedGrandPrix = signal<GrandPrix | null>(null);
  readonly sessions = signal<Session[]>([]);
  readonly selectedSession = signal<Session | null>(null);

  readonly sessionLaps = signal<LapTime[]>([]);
  readonly fastestLap = signal<LapTime | null>(null);
  readonly pitStops = signal<PitStop[]>([]);
  readonly raceControlEvents = signal<RaceControlEvent[]>([]);
  readonly viewMode = signal<ArchiveViewMode>('leaderboard');

  readonly loadingSeasons = signal(false);
  readonly loadingSessions = signal(false);
  readonly loadingSessionData = signal(false);
  readonly seeding = signal(false);
  readonly syncingSeason = signal(false);
  readonly syncingSession = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly statusMessage = signal<string | null>(null);

  readonly leaderboard = computed(() => buildLeaderboard(this.sessionLaps()));

  constructor(private api: TelemetryApiService) {}

  ngOnInit(): void {
    this.loadSeasons();
  }

  onSyncYearChange(event: Event): void {
    const value = Number((event.target as HTMLSelectElement).value);
    if (!Number.isNaN(value)) {
      this.syncYear.set(value);
    }
  }

  loadSeasons(preferredYear?: number): void {
    this.loadingSeasons.set(true);
    this.errorMessage.set(null);

    this.api.getSeasons().subscribe({
      next: (seasons) => {
        this.seasons.set(seasons);
        this.loadingSeasons.set(false);

        if (seasons.length > 0) {
          const match = preferredYear ? seasons.find((s) => s.year === preferredYear) : undefined;
          this.selectSeason(match ?? seasons[0]);
        } else {
          this.selectedSeason.set(null);
          this.selectedGrandPrix.set(null);
          this.sessions.set([]);
          this.selectedSession.set(null);
          this.clearSessionTelemetry();
        }
      },
      error: () => {
        this.loadingSeasons.set(false);
        this.errorMessage.set('Não foi possível conectar à API de telemetria (verifique se o backend está rodando na porta 5209).');
      },
    });
  }

  selectSeason(season: Season): void {
    this.selectedSeason.set(season);
    this.selectedGrandPrix.set(null);
    this.sessions.set([]);
    this.selectedSession.set(null);
    this.clearSessionTelemetry();

    if (season.grandPrixes.length > 0) {
      this.selectGrandPrix(season.grandPrixes[0]);
    }
  }

  selectGrandPrix(gp: GrandPrix): void {
    this.selectedGrandPrix.set(gp);
    this.sessions.set([]);
    this.selectedSession.set(null);
    this.clearSessionTelemetry();
    this.loadingSessions.set(true);

    this.api
      .getSessionsByGrandPrix(gp.meetingKey)
      .pipe(catchError(() => of([] as Session[])))
      .subscribe((sessions) => {
        this.sessions.set(sessions);
        this.loadingSessions.set(false);

        if (sessions.length > 0) {
          this.selectSession(sessions[0]);
        }
      });
  }

  selectSession(session: Session): void {
    this.selectedSession.set(session);
    this.loadingSessionData.set(true);

    forkJoin({
      laps: this.api.getLapTimesBySession(session.sessionKey).pipe(catchError(() => of([] as LapTime[]))),
      fastest: this.api.getFastestLapBySession(session.sessionKey).pipe(catchError(() => of(null))),
      pitStops: this.api.getPitStopsBySession(session.sessionKey).pipe(catchError(() => of([] as PitStop[]))),
      raceControl: this.api
        .getRaceControlBySession(session.sessionKey)
        .pipe(catchError(() => of([] as RaceControlEvent[]))),
    }).subscribe(({ laps, fastest, pitStops, raceControl }) => {
      this.sessionLaps.set(laps);
      this.fastestLap.set(fastest);
      this.pitStops.set(pitStops);
      this.raceControlEvents.set(raceControl);
      this.loadingSessionData.set(false);
    });
  }

  setViewMode(mode: ArchiveViewMode): void {
    this.viewMode.set(mode);
  }

  syncSeasonFromOpenF1(): void {
    const year = this.syncYear();
    this.syncingSeason.set(true);
    this.errorMessage.set(null);
    this.statusMessage.set(null);

    this.api.syncSeason(year).subscribe({
      next: (res) => {
        this.syncingSeason.set(false);
        this.statusMessage.set(
          `Temporada ${res.year} sincronizada da OpenF1: ${res.grandPrixesSynced} GPs e ${res.sessionsSynced} sessões.`
        );
        this.loadSeasons(res.year);
      },
      error: () => {
        this.syncingSeason.set(false);
        this.errorMessage.set(`Falha ao sincronizar a temporada ${year} da OpenF1 API.`);
      },
    });
  }

  syncSelectedSessionFromOpenF1(): void {
    const session = this.selectedSession();
    if (!session) return;

    this.syncingSession.set(true);
    this.errorMessage.set(null);
    this.statusMessage.set(null);

    this.api.syncSession(session.sessionKey).subscribe({
      next: (res) => {
        this.syncingSession.set(false);
        this.statusMessage.set(
          `Sessão #${res.sessionKey} importada da OpenF1: ${res.driversSynced} pilotos, ${res.lapsSynced} voltas, ${res.pitStopsSynced} pit stops e ${res.raceControlEventsSynced} eventos de direção de prova.`
        );
        this.selectSession(session);
      },
      error: () => {
        this.syncingSession.set(false);
        this.errorMessage.set(`Falha ao importar telemetria da sessão #${session.sessionKey} da OpenF1 API.`);
      },
    });
  }

  seedAndReload(): void {
    this.seeding.set(true);
    this.errorMessage.set(null);
    this.statusMessage.set(null);

    this.api.seedDevData().subscribe({
      next: () => {
        this.seeding.set(false);
        this.loadSeasons();
      },
      error: () => {
        this.seeding.set(false);
        this.errorMessage.set('Não foi possível executar o seed de desenvolvimento.');
      },
    });
  }

  getRaceControlBadgeClass(ev: RaceControlEvent): string {
    const flag = (ev.flag || '').toUpperCase();
    const category = (ev.category || '').toUpperCase();

    if (category.includes('SAFETYCAR') || ev.message.toUpperCase().includes('SAFETY CAR')) {
      return 'rc-badge rc-safety';
    }
    if (flag.includes('RED')) return 'rc-badge rc-red';
    if (flag.includes('YELLOW')) return 'rc-badge rc-yellow';
    if (flag.includes('GREEN') || flag.includes('CLEAR')) return 'rc-badge rc-green';
    if (flag.includes('CHEQUERED')) return 'rc-badge rc-chequered';
    return 'rc-badge';
  }

  private clearSessionTelemetry(): void {
    this.sessionLaps.set([]);
    this.fastestLap.set(null);
    this.pitStops.set([]);
    this.raceControlEvents.set([]);
  }
}
