import { Component, OnInit, computed, signal } from '@angular/core';
import { CommonModule, DatePipe } from '@angular/common';
import { catchError, forkJoin, of } from 'rxjs';
import { TelemetryApiService } from '../../core/services/telemetry-api.service';
import { GrandPrix, Season, Session } from '../../core/models/historical';
import { LapTime } from '../../core/models/lap-time';
import { buildLeaderboard } from '../../core/models/leaderboard';
import { LapTimeFormatPipe } from '../../core/pipes/lap-time-format-pipe';
import { GapFormatPipe } from '../../core/pipes/gap-format-pipe';

export type ArchiveViewMode = 'leaderboard' | 'laps';

@Component({
  selector: 'app-historical-archive',
  standalone: true,
  imports: [CommonModule, DatePipe, LapTimeFormatPipe, GapFormatPipe],
  templateUrl: './historical-archive.html',
  styleUrl: './historical-archive.scss',
})
export class HistoricalArchiveComponent implements OnInit {
  readonly seasons = signal<Season[]>([]);
  readonly selectedSeason = signal<Season | null>(null);
  readonly selectedGrandPrix = signal<GrandPrix | null>(null);
  readonly sessions = signal<Session[]>([]);
  readonly selectedSession = signal<Session | null>(null);

  readonly sessionLaps = signal<LapTime[]>([]);
  readonly fastestLap = signal<LapTime | null>(null);
  readonly viewMode = signal<ArchiveViewMode>('leaderboard');

  readonly loadingSeasons = signal(false);
  readonly loadingSessions = signal(false);
  readonly loadingLaps = signal(false);
  readonly seeding = signal(false);
  readonly errorMessage = signal<string | null>(null);

  readonly leaderboard = computed(() => buildLeaderboard(this.sessionLaps()));

  constructor(private api: TelemetryApiService) {}

  ngOnInit(): void {
    this.loadSeasons();
  }

  loadSeasons(): void {
    this.loadingSeasons.set(true);
    this.errorMessage.set(null);

    this.api.getSeasons().subscribe({
      next: (seasons) => {
        this.seasons.set(seasons);
        this.loadingSeasons.set(false);

        if (seasons.length > 0) {
          this.selectSeason(seasons[0]);
        } else {
          this.selectedSeason.set(null);
          this.selectedGrandPrix.set(null);
          this.sessions.set([]);
          this.selectedSession.set(null);
          this.sessionLaps.set([]);
          this.fastestLap.set(null);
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
    this.sessionLaps.set([]);
    this.fastestLap.set(null);

    if (season.grandPrixes.length > 0) {
      this.selectGrandPrix(season.grandPrixes[0]);
    }
  }

  selectGrandPrix(gp: GrandPrix): void {
    this.selectedGrandPrix.set(gp);
    this.sessions.set([]);
    this.selectedSession.set(null);
    this.sessionLaps.set([]);
    this.fastestLap.set(null);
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
    this.loadingLaps.set(true);

    forkJoin({
      laps: this.api.getLapTimesBySession(session.sessionKey).pipe(catchError(() => of([] as LapTime[]))),
      fastest: this.api.getFastestLapBySession(session.sessionKey).pipe(catchError(() => of(null))),
    }).subscribe(({ laps, fastest }) => {
      this.sessionLaps.set(laps);
      this.fastestLap.set(fastest);
      this.loadingLaps.set(false);
    });
  }

  setViewMode(mode: ArchiveViewMode): void {
    this.viewMode.set(mode);
  }

  seedAndReload(): void {
    this.seeding.set(true);
    this.errorMessage.set(null);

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
}
