export interface DuelPlayer {
  username: string;
  submissions: number;
  /** A solution is with the judge right now */
  checking: boolean;
  points: number;
  /** Scored tests passed by the best solution */
  passed: number;
}

export interface Duel {
  code: string;
  minutes: number;
  tag: string | null;
  state: 'Waiting' | 'Running' | 'Finished';
  endDate: string | null;
  taskTag: string | null;
  taskName: string | null;
  tests: number;
  /** The host, then the guest */
  players: DuelPlayer[];
  /** Null in a draw and before the end */
  winner: string | null;
}
