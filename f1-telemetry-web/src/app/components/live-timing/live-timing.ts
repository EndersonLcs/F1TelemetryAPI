import { Component, OnInit, OnDestroy, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Subscription } from 'rxjs';
import { SignalrService } from '../../core/services/signalr';
import { LapTime } from '../../core/models/lap-time';
import { LapTimeFormatPipe } from '../../core/pipes/lap-time-format-pipe';

@Component({
  selector: 'app-live-timing',
  standalone: true,
  imports: [CommonModule, LapTimeFormatPipe],
  templateUrl: './live-timing.html',
  styleUrl: './live-timing.scss'
})
export class LiveTimingComponent implements OnInit, OnDestroy {
  readonly laps = signal<LapTime[]>([]);
  private subscription?: Subscription;

  constructor(private signalrService: SignalrService) {}

  ngOnInit(): void {
    this.subscription = this.signalrService.lapTime$.subscribe(lap => {
      console.log('🏁 Nova volta recebida para a tabela:', lap);

      // Coloca a nova volta no topo mantendo no máximo 50 entradas
      this.laps.update(current => [lap, ...current].slice(0, 50));
    });
  }

  ngOnDestroy(): void {
    this.subscription?.unsubscribe();
  }
}
