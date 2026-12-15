import { GapFormatPipe } from './gap-format-pipe';

describe('GapFormatPipe', () => {
  const pipe = new GapFormatPipe();

  it('formats zero gap as leader label', () => {
    expect(pipe.transform(0)).toBe('LEADER');
    expect(pipe.transform(0, '—')).toBe('—');
  });

  it('formats positive gaps in seconds with 3 decimals', () => {
    expect(pipe.transform(150)).toBe('+0.150s');
    expect(pipe.transform(1234)).toBe('+1.234s');
  });

  it('returns dash for null, undefined or negative gaps', () => {
    expect(pipe.transform(null)).toBe('—');
    expect(pipe.transform(undefined)).toBe('—');
    expect(pipe.transform(-10)).toBe('—');
  });
});
