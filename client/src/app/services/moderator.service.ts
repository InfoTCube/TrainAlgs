import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { environment } from 'src/environments/environment';
import { Competition, ListedCompetition } from '../models/competition';
import { ListedTask } from '../models/listedTask';
import { ListingParams } from '../models/listingParams';
import { AlgTask } from '../models/task';
import { getPage } from './page';

@Injectable({
  providedIn: 'root'
})
export class ModeratorService {
  private tasksUrl = environment.apiUrl + 'moderator/verifyTasks';
  private competitionsUrl = environment.apiUrl + 'moderator/verifyCompetitions';

  constructor(private http: HttpClient) { }

  getTasksToVerify(params: ListingParams) {
    return getPage<ListedTask>(this.http, this.tasksUrl, params);
  }

  getTaskToVerify(nameTag: string) {
    return this.http.get<AlgTask>(this.tasksUrl + '/' + nameTag);
  }

  verifyTask(nameTag: string) {
    return this.http.put(this.tasksUrl + '/' + nameTag, {});
  }

  getCompetitionsToVerify(params: ListingParams) {
    return getPage<ListedCompetition>(this.http, this.competitionsUrl, params);
  }

  getCompetitionToVerify(id: number) {
    return this.http.get<Competition>(this.competitionsUrl + '/' + id);
  }

  verifyCompetition(id: number) {
    return this.http.put(this.competitionsUrl + '/' + id, {});
  }
}
