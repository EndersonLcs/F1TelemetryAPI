import { Pipe, PipeTransform } from '@angular/core';

@Pipe({
  name: 'gapFormat',
  standalone: true,
})
export class GapFormatPipe implements PipeTransform {
  transform(gapMs: number | null | undefined, leaderLabel = 'LEADER'): string {
    if (gapMs == null || gapMs < 0) return '—';
    if (gapMs === 0) return leaderLabel;

    const seconds = Math.round(gapMs) / 1000;
    return `+${seconds.toFixed(3)}s`;
  }
}
