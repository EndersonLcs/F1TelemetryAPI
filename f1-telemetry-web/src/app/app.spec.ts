import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Subject } from 'rxjs';
import { vi } from 'vitest';
import { AppComponent } from './app';
import { LapTime } from './core/models/lap-time';
import { SignalrConnectionState, SignalrService } from './core/services/signalr';

describe('AppComponent', () => {
  let signalrMock: {
    lapTime$: Subject<LapTime>;
    connectionState: ReturnType<typeof signal<SignalrConnectionState>>;
    startConnection: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    signalrMock = {
      lapTime$: new Subject<LapTime>(),
      connectionState: signal<SignalrConnectionState>('connected'),
      startConnection: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [AppComponent],
      providers: [
        provideRouter([]),
        { provide: SignalrService, useValue: signalrMock },
      ],
    }).compileComponents();
  });

  it('should create the app and start SignalR connection', () => {
    const fixture = TestBed.createComponent(AppComponent);
    fixture.detectChanges();
    expect(fixture.componentInstance).toBeTruthy();
    expect(signalrMock.startConnection).toHaveBeenCalledTimes(1);
  });

  it('should render Pit Wall navigation shell and live connection badge', async () => {
    const fixture = TestBed.createComponent(AppComponent);
    fixture.detectChanges();
    await fixture.whenStable();
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('h1')?.textContent).toContain('F1 Live Telemetry - Pit Wall');
    expect(compiled.textContent).toContain('Live Timing');
    expect(compiled.textContent).toContain('Histórico');
    expect(compiled.textContent).toContain('AO VIVO');
  });
});
