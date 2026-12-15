import { Component, OnInit, OnDestroy, computed, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Subscription } from 'rxjs';
import { SignalrService } from '../../core/services/signalr';
import { LapTime } from '../../core/models/lap-time';
import { buildLeaderboard } from '../../core/models/leaderboard';
import { LapTimeFormatPipe } from '../../core/pipes/lap-time-format-pipe';
import { GapFormatPipe } from '../../core/pipes/gap-format-pipe';

export type TimingViewMode = 'leaderboard' | 'feed';

@Component({
  selector: 'app-live-timing',
  standalone: true,
  imports: [CommonModule, LapTimeFormatPipe, GapFormatPipe],
  templateUrl: './live-timing.html',
  styleUrl: './live-timing.scss',
})
export class LiveTimingComponent implements OnInit, OnDestroy {
  readonly laps = signal<LapTime[]>([]);
  readonly viewMode = signal<TimingViewMode>('leaderboard');

  readonly leaderboard = computed(() => buildLeaderboard(this.laps()));
  readonly fastestLap = computed(() => {
    const rows = this.leaderboard();
    return rows.length > 0 ? rows[0] : null;
  });
  readonly recentFeed = computed(() => this.laps().slice(0, 50));

  private subscription?: Subscription;

  constructor(private signalrService: SignalrService) {}

  ngOnInit(): void {
    this.subscription = this.signalrService.lapTime$.subscribe((lap) => {
      this.laps.update((current) => [lap, ...current].slice(0, 500));
    });
  }

  ngOnDestroy(): void {
    this.subscription?.unsubscribe();
  }

  setViewMode(mode: TimingViewMode): void {
    this.viewMode.set(mode);
  }

  clearBoard(): void {
    this.laps.set([]);
  }
}
