export interface SolvedDay {
  /** dd.MM.yyyy */
  item1: string;
  item2: number;
}

/** Heat map columns: one for each week, days from Sunday up to Monday. */
export interface CalendarWeek {
  name: string;
  series: { date: Date, name: string, value: number }[];
}

const monthName = new Intl.DateTimeFormat('en-us', { month: 'short' });
const weekdayName = new Intl.DateTimeFormat('en-us', { weekday: 'short' });

const addDays = (date: Date, days: number) => new Date(date.getFullYear(), date.getMonth(), date.getDate() + days);
const keyOf = (date: Date) => [date.getDate(), date.getMonth() + 1, date.getFullYear()].map(part => String(part).padStart(2, '0')).join('.');

/** Days from `first` to `last`, both included, in weeks that start on Monday. */
export function buildCalendar(solved: SolvedDay[], first: Date, last: Date): CalendarWeek[] {
  const counts = new Map(solved.map(day => [day.item1, day.item2]));
  const weeks: CalendarWeek[] = [];

  for(let monday = addDays(first, -(first.getDay() + 6) % 7); monday <= last; monday = addDays(monday, 7)) {
    const series = [6, 5, 4, 3, 2, 1, 0]
      .map(day => addDays(monday, day))
      .filter(date => date >= first && date <= last)
      .map(date => ({ date, name: weekdayName.format(date), value: counts.get(keyOf(date)) ?? 0 }));
    weeks.push({ name: monday.toString(), series });
  }
  return weeks;
}

/** A year of the calendar, or the last 52 weeks when no year is given. */
export function calendarFor(solved: SolvedDay[], year: number | null, today = new Date()): CalendarWeek[] {
  if(year) return buildCalendar(solved, new Date(year, 0, 1), new Date(year, 11, 31));
  const last = addDays(today, 0);
  return buildCalendar(solved, addDays(last, -(last.getDay() + 6) % 7 - 52 * 7), last);
}

/** Names a week's column when a month starts in it. */
export function monthLabel(monday: string): string {
  const sunday = addDays(new Date(monday), 6);
  return sunday.getDate() <= 7 ? monthName.format(sunday) : '';
}
