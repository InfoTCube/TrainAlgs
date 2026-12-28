export type Tone = 'ok' | 'part' | 'bad' | 'wait';

/** Colour of a score. A solution the judge hasn't answered for yet has no score to colour, neither has a hidden one. */
export function pointsTone(points: number | null, status = '', max = 100): Tone {
  if(points == null || status.startsWith('Waiting')) return 'wait';
  if(points >= max) return 'ok';
  return points > 0 ? 'part' : 'bad';
}

/** Translation key of a status the judge gives to a solution or a test. */
export const statusKey = (status: string) => 'Verdicts.' + status;

export function verdictTone(status: string): Tone {
  if(status === 'Ok') return 'ok';
  return status.endsWith('limit exceeded') ? 'part' : 'bad';
}
