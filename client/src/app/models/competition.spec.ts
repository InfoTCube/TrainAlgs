import { countdown, statusOf } from './competition';

describe('competition', () => {
  const competition = { id: 1, name: '', startDate: '2026-12-28T10:00:00Z', endDate: '2026-12-28T12:00:00Z' };
  const at = (time: string) => statusOf(competition, Date.parse(time));

  it('runs from its start until just before its end', () => {
    expect(at('2026-12-28T09:59:59Z')).toBe('Future');
    expect(at('2026-12-28T10:00:00Z')).toBe('Active');
    expect(at('2026-12-28T12:00:00Z')).toBe('Past');
  });

  it('counts down', () => {
    expect(countdown(1000 * (2 * 86400 + 3 * 3600 + 4 * 60 + 5))).toBe('2 d 03:04:05');
    expect(countdown(59_001)).toBe('00:01:00');
    expect(countdown(-5)).toBe('00:00:00');
  });
});
