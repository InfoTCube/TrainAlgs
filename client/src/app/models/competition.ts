import { AlgTask } from './task';

export interface ListedCompetition {
    id: number;
    name: string;
    startDate: string;
    endDate: string;
}

export interface Competition extends ListedCompetition {
    description: string;
    /** Null while the user may not see them */
    tasks: AlgTask[] | null;
    submissionsLimit: number;
    organizerUsername: string;
    participants: number;
    joined: boolean;
}

export interface LeaderboardRow {
  place: number;
  username: string;
  rating: number;
}

export interface RankingRow {
    place: number;
    username: string;
    points: number;
    /** Minutes */
    penalty: number;
    /** Null until the ratings are updated */
    ratingChange: number | null;
    taskPoints: { [nameTag: string]: number };
}

export type CompetitionStatus = 'Active' | 'Past' | 'Future';

export function statusOf(competition: ListedCompetition, now = Date.now()): CompetitionStatus {
  if(now < Date.parse(competition.startDate)) return 'Future';
  return now >= Date.parse(competition.endDate) ? 'Past' : 'Active';
}

/** 2 d 03:04:05 */
export function countdown(milliseconds: number): string {
  const seconds = Math.max(0, Math.ceil(milliseconds / 1000));
  const days = Math.floor(seconds / 86400);
  const clock = [seconds / 3600 % 24, seconds / 60 % 60, seconds % 60].map(part => String(Math.floor(part)).padStart(2, '0')).join(':');
  return days ? `${days} d ${clock}` : clock;
}
