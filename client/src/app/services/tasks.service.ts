import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { environment } from 'src/environments/environment';
import { ListedTask } from '../models/listedTask';
import { ListingParams } from '../models/listingParams';
import { AlgTask } from '../models/task';
import { TaskParams } from '../models/taskParams';
import { TestGroup } from '../models/testGroup';
import { getPage } from './page';

export interface NewTask {
  name: string;
  content: string;
  timeLimit: number;
  memoryLimit: number;
  testGroups: TestGroup[];
}

@Injectable({
  providedIn: 'root'
})
export class TasksService {
  private baseUrl = environment.apiUrl + 'tasks';

  constructor(private http: HttpClient) { }

  getTasks(params: ListingParams) {
    return getPage<ListedTask>(this.http, this.baseUrl, params);
  }

  getTasksForCurrentUser(params: TaskParams) {
    return getPage<ListedTask>(this.http, this.baseUrl + '/forCurrentUser', params);
  }

  getTask(nameTag: string) {
    return this.http.get<AlgTask>(this.baseUrl + '/' + nameTag);
  }

  addTask(task: NewTask) {
    return this.http.post(this.baseUrl, task);
  }

  canRateTask(nameTag: string) {
    return this.http.get<boolean>(this.baseUrl + '/canRateTask/' + nameTag);
  }

  rateTask(nameTag: string, rating: number) {
    return this.http.post(this.baseUrl + '/rateTask/' + nameTag, {}, { params: { rating } });
  }
}
