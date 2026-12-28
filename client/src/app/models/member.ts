import { SolvedDay } from '../members/member-detail/calendar';

export interface Member {
    username: string;
    created: Date;
    lastActive: Date;
    country: string;
    description: string;
    isModerator: boolean;
    /** Oldest first, empty before the first competition */
    ratings: RatingChange[];
    graphChart: GraphChart;
}

export interface RatingChange {
  competitionId: number;
  competitionName: string;
  date: string;
  /** After the competition */
  rating: number;
  change: number;
}

export interface GraphChart {
  solutions: SolvedDay[];
  solvedAllTime: number;
  solvedLastYear: number;
  solvedLastMonth: number;
  solvedInRowAllTime: number;
  solvedInRowLastYear: number;
  solvedInRowLastMonth: number;
}
