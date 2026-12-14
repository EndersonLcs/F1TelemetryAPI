import { TestBed } from '@angular/core/testing';
import { Subject } from 'rxjs';
import { vi } from 'vitest';
import { AppComponent } from './app';
import { LapTime } from './core/models/lap-time';
import { SignalrService } from './core/services/signalr';

describe('AppComponent', () => {
  let signalrMock: {
    lapTime$: Subject<LapTime>;
    startConnection: ReturnType<typeof vi.fn>;
  };

  beforeEach(async () => {
    signalrMock = {
      lapTime$: new Subject<LapTime>(),
      startConnection: vi.fn(),
    };

    await TestBed.configureTestingModule({
      imports: [AppComponent],
      providers: [{ provide: SignalrService, useValue: signalrMock }],
    }).compileComponents();
  });

  it('should create the app and start SignalR connection', () => {
    const fixture = TestBed.createComponent(AppComponent);
    fixture.detectChanges();
    expect(fixture.componentInstance).toBeTruthy();
    expect(signalrMock.startConnection).toHaveBeenCalledTimes(1);
  });

  it('should render Pit Wall title', async () => {
    const fixture = TestBed.createComponent(AppComponent);
    fixture.detectChanges();
    await fixture.whenStable();
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('h1')?.textContent).toContain('F1 Live Telemetry - Pit Wall');
  });
});
