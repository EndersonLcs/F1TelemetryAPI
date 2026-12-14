import { LapTimeFormatPipe } from './lap-time-format-pipe';

describe('LapTimeFormatPipe', () => {
  const pipe = new LapTimeFormatPipe();

  it('create an instance', () => {
    expect(pipe).toBeTruthy();
  });

  it('formats lap times over 1 minute as m:ss.SSS', () => {
    expect(pipe.transform(82345)).toBe('1:22.345');
    expect(pipe.transform(61005)).toBe('1:01.005');
  });

  it('formats lap times under 1 minute as ss.SSS', () => {
    expect(pipe.transform(59123)).toBe('59.123');
    expect(pipe.transform(5007)).toBe('05.007');
  });

  it('rounds fractional milliseconds cleanly', () => {
    expect(pipe.transform(82345.6)).toBe('1:22.346');
    expect(pipe.transform(59999.9)).toBe('1:00.000');
  });

  it('returns placeholder for invalid or missing values', () => {
    expect(pipe.transform(undefined)).toBe('--:--.---');
    expect(pipe.transform(null)).toBe('--:--.---');
    expect(pipe.transform(0)).toBe('--:--.---');
    expect(pipe.transform(-100)).toBe('--:--.---');
  });
});
