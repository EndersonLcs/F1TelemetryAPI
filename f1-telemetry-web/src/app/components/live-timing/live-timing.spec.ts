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

  it('should prepend new laps and render formatted time', () => {
    lapTimeSubject.next({
      id: 'lap-1',
      sessionKey: 9158,
      driverNumber: 44,
      lapNumber: 1,
      lapDurationMs: 82345,
      tireCompound: 'SOFT',
      tireAge: 1,
    });
    fixture.detectChanges();

    expect(component.laps()).toHaveLength(1);
    const rows = (fixture.nativeElement as HTMLElement).querySelectorAll('tbody tr');
    expect(rows).toHaveLength(1);
    expect(rows[0].textContent).toContain('44');
    expect(rows[0].textContent).toContain('1:22.345');
    expect(rows[0].textContent).toContain('SOFT');
  });

  it('should keep at most 50 laps in descending arrival order', () => {
    for (let i = 1; i <= 55; i++) {
      lapTimeSubject.next({
        id: `lap-${i}`,
        sessionKey: 9158,
        driverNumber: 44,
        lapNumber: i,
        lapDurationMs: 80000 + i,
      });
    }

    expect(component.laps()).toHaveLength(50);
    expect(component.laps()[0].lapNumber).toBe(55);
    expect(component.laps()[49].lapNumber).toBe(6);
  });
});
