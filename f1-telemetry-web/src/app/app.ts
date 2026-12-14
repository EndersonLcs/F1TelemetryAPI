import { Component, OnInit } from '@angular/core';
import { SignalrService } from './core/services/signalr';
import { LiveTimingComponent } from './components/live-timing/live-timing';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [LiveTimingComponent],
  templateUrl: './app.html',
  styleUrl: './app.scss'
})
export class AppComponent implements OnInit {
  
  constructor(private signalrService: SignalrService) {}

  ngOnInit(): void {
    // Apenas liga o rádio. A tabela cuida do resto!
    this.signalrService.startConnection();
  }
}
