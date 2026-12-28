import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { environment } from 'src/environments/environment';
import { Competition, ListedCompetition } from '../models/competition';
import { ListedTask } from '../models/listedTask';
import { ListingParams } from '../models/listingParams';
import { AlgTask } from '../models/task';
import { getPage } from './page';

export type ReviewKind = 'tasks' | 'competitions';

@Injectable({
  providedIn: 'root'
})
export class ModeratorService {
  private readonly tasksUrl = environment.apiUrl + 'moderator/verifyTasks';
  private readonly competitionsUrl = environment.apiUrl + 'moderator/verifyCompetitions';

  constructor(private readonly http: HttpClient) { }

  getTasksToVerify(params: ListingParams) {
    return getPage<ListedTask>(this.http, this.tasksUrl, params);
  }

  getTaskToVerify(nameTag: string) {
    return this.http.get<AlgTask>(this.tasksUrl + '/' + nameTag);
  }

  verify(kind: ReviewKind, id: string | number) {
    return this.http.put(this.urlOf(kind) + '/' + id, {});
  }

  sendBack(kind: ReviewKind, id: string | number, comment: string) {
    return this.http.put(this.urlOf(kind) + '/' + id + '/sendBack', { comment });
  }

  private urlOf(kind: ReviewKind) {
    return kind == 'tasks' ? this.tasksUrl : this.competitionsUrl;
  }

  getCompetitionsToVerify(params: ListingParams) {
    return getPage<ListedCompetition>(this.http, this.competitionsUrl, params);
  }

  getCompetitionToVerify(id: number) {
    return this.http.get<Competition>(this.competitionsUrl + '/' + id);
  }
}
