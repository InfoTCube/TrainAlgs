import { SolvedDay } from '../members/member-detail/calendar';

export interface Member {
    username: string;
    created: Date;
    lastActive: Date;
    country: string;
    description: string;
    isModerator: boolean;
    graphChart: GraphChart;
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
