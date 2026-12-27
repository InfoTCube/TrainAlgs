import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { environment } from 'src/environments/environment';
import { ListedTask } from '../models/listedTask';
import { ListingParams } from '../models/listingParams';
import { AlgTask } from '../models/task';
import { getPage } from './page';

@Injectable({
  providedIn: 'root'
})
export class ModeratorService {
  private baseUrl = environment.apiUrl + 'moderator/verifyTasks';

  constructor(private http: HttpClient) { }

  getTasksToVerify(params: ListingParams) {
    return getPage<ListedTask>(this.http, this.baseUrl, params);
  }

  getTaskToVerify(nameTag: string) {
    return this.http.get<AlgTask>(this.baseUrl + '/' + nameTag);
  }

  verifyTask(nameTag: string) {
    return this.http.put(this.baseUrl + '/' + nameTag, {});
  }
}
