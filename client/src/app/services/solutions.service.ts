import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { environment } from 'src/environments/environment';
import { ListedSolution } from '../models/listedSolutions';
import { ListingParams } from '../models/listingParams';
import { Solution } from '../models/solution';
import { getPage } from './page';

@Injectable({
  providedIn: 'root'
})
export class SolutionsService {
  private readonly baseUrl = environment.apiUrl + 'solutions';

  constructor(private readonly http: HttpClient) { }

  addSolution(solution: { code: string, language: string, algTaskTag: string }) {
    return this.http.post(this.baseUrl, solution);
  }

  /** The result comes through PresenceService.runFinished$ */
  run(run: { runId: string, code: string, language: string, input: string, algTaskTag: string }) {
    return this.http.post(this.baseUrl + '/run', run);
  }

  getSolutionsForCurrentUser(params: ListingParams) {
    return getPage<ListedSolution>(this.http, this.baseUrl + '/forCurrentUser', params);
  }

  getSolutionsForCurrentUserAndTask(params: ListingParams, taskTag: string) {
    return getPage<ListedSolution>(this.http, this.baseUrl + '/forCurrentUserAndTask/' + taskTag, params);
  }

  getSolution(id: number) {
    return this.http.get<Solution>(this.baseUrl + '/' + id);
  }
}
