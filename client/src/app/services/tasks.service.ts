import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { environment } from 'src/environments/environment';
import { ListedTask } from '../models/listedTask';
import { AlgTask } from '../models/task';
import { TaskParams } from '../models/taskParams';
import { TestGroup } from '../models/testGroup';
import { OwnItem } from '../models/ownItem';
import { getPage } from './page';

export interface NewTask {
  name: string;
  content: string;
  tags: string[];
  timeLimit: number;
  memoryLimit: number;
  testGroups: TestGroup[];
}

export interface DailyTask {
  nameTag: string;
  name: string;
  solvedToday: boolean;
  /** Days in a row */
  streak: number;
}

/** A task on the map of topics */
export interface Station {
  nameTag: string;
  name: string;
  tags: string[];
  solved: boolean;
}

@Injectable({
  providedIn: 'root'
})
export class TasksService {
  private readonly baseUrl = environment.apiUrl + 'tasks';

  constructor(private readonly http: HttpClient) { }

  getTasks(params: TaskParams) {
    return getPage<ListedTask>(this.http, this.baseUrl, params);
  }

  getTasksForCurrentUser(params: TaskParams) {
    return getPage<ListedTask>(this.http, this.baseUrl + '/forCurrentUser', params);
  }

  getTask(nameTag: string) {
    return this.http.get<AlgTask>(this.baseUrl + '/' + nameTag);
  }

  /** Null when there are no tasks */
  getDailyTask() {
    return this.http.get<DailyTask | null>(this.baseUrl + '/taskOfTheDay');
  }

  getMap() {
    return this.http.get<Station[]>(this.baseUrl + '/onTheMap');
  }

  getOwnTasks() {
    return this.http.get<OwnItem[]>(this.baseUrl + '/createdByMe');
  }

  getTaskToEdit(nameTag: string) {
    return this.http.get<NewTask>(this.baseUrl + '/' + nameTag + '/edit');
  }

  editTask(nameTag: string, task: NewTask) {
    return this.http.put(this.baseUrl + '/' + nameTag, task);
  }

  /** Test groups from a ZIP with files like sum1a.in and sum1a.out */
  readTests(file: File) {
    const form = new FormData();
    form.append('file', file);
    return this.http.post<TestGroup[]>(this.baseUrl + '/readTests', form);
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
