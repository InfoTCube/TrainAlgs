export type Tone = 'ok' | 'part' | 'bad' | 'wait';

/** Colour of a score. A solution the judge hasn't answered for yet has no score to colour. */
export function pointsTone(points: number, status = '', max = 100): Tone {
  if(status.startsWith('Waiting')) return 'wait';
  return points >= max ? 'ok' : points > 0 ? 'part' : 'bad';
}

export function verdictTone(status: string): Tone {
  if(status === 'Ok') return 'ok';
  return status.endsWith('limit exceeded') ? 'part' : 'bad';
}
