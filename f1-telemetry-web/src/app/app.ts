import { Component, OnInit, computed } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { SignalrService } from './core/services/signalr';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  templateUrl: './app.html',
  styleUrl: './app.scss',
})
export class AppComponent implements OnInit {
  readonly connectionState = computed(() => this.signalrService.connectionState());

  readonly connectionLabel = computed(() => {
    switch (this.connectionState()) {
      case 'connected':
        return 'AO VIVO';
      case 'connecting':
        return 'CONECTANDO...';
      case 'reconnecting':
        return 'RECONECTANDO...';
      default:
        return 'OFFLINE';
    }
  });

  constructor(private signalrService: SignalrService) {}

  ngOnInit(): void {
    this.signalrService.startConnection();
  }
}
