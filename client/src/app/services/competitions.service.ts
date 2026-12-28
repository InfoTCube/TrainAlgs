import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { environment } from 'src/environments/environment';
import { Competition, LeaderboardRow, ListedCompetition, RankingRow } from '../models/competition';
import { ListingParams } from '../models/listingParams';
import { OwnItem } from '../models/ownItem';
import { getPage } from './page';
import { NewTask } from './tasks.service';

export interface NewCompetition {
  name: string;
  description: string;
  startDate: string;
  endDate: string;
  submissionsLimit: number;
  tasks: NewTask[];
}

@Injectable({
  providedIn: 'root'
})
export class CompetitionsService {
  private readonly baseUrl = environment.apiUrl + 'competitions';

  constructor(private readonly http: HttpClient) { }

  getCompetitions(params: ListingParams) {
    return getPage<ListedCompetition>(this.http, this.baseUrl, params);
  }

  getCompetition(id: number) {
    return this.http.get<Competition>(this.baseUrl + '/' + id);
  }

  getLeaderboard(params: ListingParams) {
    return getPage<LeaderboardRow>(this.http, this.baseUrl + '/leaderboard', params);
  }

  getRanking(id: number) {
    return this.http.get<RankingRow[]>(this.baseUrl + '/' + id + '/ranking');
  }

  join(id: number) {
    return this.http.post(this.baseUrl + '/' + id + '/join', {});
  }

  getOwnCompetitions() {
    return this.http.get<OwnItem[]>(this.baseUrl + '/createdByMe');
  }

  getCompetitionToEdit(id: string) {
    return this.http.get<NewCompetition>(this.baseUrl + '/' + id + '/edit');
  }

  editCompetition(id: string, competition: NewCompetition) {
    return this.http.put(this.baseUrl + '/' + id, competition);
  }

  addCompetition(competition: NewCompetition) {
    return this.http.post(this.baseUrl, competition);
  }
}
