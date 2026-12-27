import { calendarFor, monthLabel } from './calendar';

describe('calendar', () => {
  const solved = [{ item1: '27.12.2026', item2: 3 }, { item1: '01.01.2024', item2: 1 }];
  const days = (weeks: ReturnType<typeof calendarFor>) => weeks.flatMap(week => week.series);

  it('ends today, also on a Sunday', () => {
    const weeks = calendarFor(solved, null, new Date(2026, 11, 27, 15));
    expect(weeks.length).toBe(53);
    expect(weeks[52].series.map(day => day.name)).toEqual(['Sun', 'Sat', 'Fri', 'Thu', 'Wed', 'Tue', 'Mon']);
    expect(weeks[52].series[0].value).toBe(3);
  });

  it('has every day of a year once', () => {
    for(const [year, count] of [[2023, 365], [2024, 366], [2028, 366]]) {
      const dates = days(calendarFor(solved, year)).map(day => day.date.toDateString());
      expect(dates.length).toBe(count);
      expect(new Set(dates).size).toBe(count);
    }
    expect(days(calendarFor(solved, 2024)).filter(day => day.value).map(day => day.date.getMonth())).toEqual([0]);
  });

  it('labels the week in which a month starts', () => {
    expect(monthLabel(new Date(2026, 5, 29).toString())).toBe('Jul');
    expect(monthLabel(new Date(2026, 6, 6).toString())).toBe('');
  });
});
