import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Subject } from 'rxjs';
import { LiveTimingComponent } from './live-timing';
import { LapTime } from '../../core/models/lap-time';
import { SignalrService } from '../../core/services/signalr';

describe('LiveTimingComponent', () => {
  let component: LiveTimingComponent;
  let fixture: ComponentFixture<LiveTimingComponent>;
  let lapTimeSubject: Subject<LapTime>;

  beforeEach(async () => {
    lapTimeSubject = new Subject<LapTime>();

    await TestBed.configureTestingModule({
      imports: [LiveTimingComponent],
      providers: [
        {
          provide: SignalrService,
          useValue: { lapTime$: lapTimeSubject.asObservable() },
        },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(LiveTimingComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
    await fixture.whenStable();
  });

  it('should create and show empty state initially', () => {
    expect(component).toBeTruthy();
    const text = (fixture.nativeElement as HTMLElement).textContent;
    expect(text).toContain('Aguardando início da sessão');
  });

  it('should build live leaderboard sorted by fastest lap with gaps and driver metadata', () => {
    lapTimeSubject.next({
      id: 'lap-1',
      sessionKey: 9158,
      driverNumber: 44,
      lapNumber: 1,
      lapDurationMs: 72345,
      tireCompound: 'MEDIUM',
      tireAge: 2,
      driver: { driverNumber: 44, fullName: 'Lewis Hamilton', teamName: 'Mercedes' },
    });
    lapTimeSubject.next({
      id: 'lap-2',
      sessionKey: 9158,
      driverNumber: 1,
      lapNumber: 1,
      lapDurationMs: 71800,
      tireCompound: 'SOFT',
      tireAge: 1,
      driver: { driverNumber: 1, fullName: 'Max Verstappen', teamName: 'Red Bull Racing' },
    });
    fixture.detectChanges();

    const rows = (fixture.nativeElement as HTMLElement).querySelectorAll('tbody tr');
    expect(rows).toHaveLength(2);
    expect(rows[0].textContent).toContain('P1');
    expect(rows[0].textContent).toContain('Max Verstappen');
    expect(rows[0].textContent).toContain('1:11.800');
    expect(rows[0].textContent).toContain('LEADER');

    expect(rows[1].textContent).toContain('P2');
    expect(rows[1].textContent).toContain('Lewis Hamilton');
    expect(rows[1].textContent).toContain('+0.545s');
  });

  it('should switch to feed mode keeping at most 50 recent laps and support clearing the board', () => {
    for (let i = 1; i <= 55; i++) {
      lapTimeSubject.next({
        id: `lap-${i}`,
        sessionKey: 9158,
        driverNumber: 44,
        lapNumber: i,
        lapDurationMs: 80000 + i,
      });
    }

    component.setViewMode('feed');
    fixture.detectChanges();

    expect(component.recentFeed()).toHaveLength(50);
    expect(component.recentFeed()[0].lapNumber).toBe(55);
    expect(component.recentFeed()[49].lapNumber).toBe(6);

    component.clearBoard();
    fixture.detectChanges();
    expect(component.laps()).toHaveLength(0);
    expect(component.leaderboard()).toHaveLength(0);
  });
});
