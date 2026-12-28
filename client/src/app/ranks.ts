const ranks = [['Stationmaster', 1500], ['Dispatcher', 1300], ['Driver', 1150], ['Conductor', 1000]] as const;

/** Translation key of the rank. Everyone starts at 1000 and stays a passenger until their first competition. */
export function rankKey(rating: number | null): string {
  return 'Ranks.' + (ranks.find(([, from]) => rating != null && rating >= from)?.[0] ?? 'Passenger');
}
