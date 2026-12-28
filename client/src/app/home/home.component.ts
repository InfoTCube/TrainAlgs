import { Component, OnInit } from '@angular/core';
import { ListedTask } from '../models/listedTask';
import { TaskParams } from '../models/taskParams';
import { Stop } from '../modules/test-line/test-line.component';
import { AccountService } from '../services/account.service';
import { TasksService } from '../services/tasks.service';

@Component({
    selector: 'app-home',
    templateUrl: './home.component.html',
    standalone: false
})
export class HomeComponent implements OnInit {
  tasks: ListedTask[] = [];
  example: Stop[] = ['0.1', '0.2', '1.1', '1.2', '1.3', '2.1', '2.2', '2.3', '2.4']
    .map(label => ({ label, status: label == '2.4' ? 'Time limit exceeded' : 'Ok' }));

  constructor(public accountService: AccountService, private readonly tasksService: TasksService) {}

  ngOnInit(): void {
    this.tasksService.getTasks(Object.assign(new TaskParams(), { pageSize: 6 })).subscribe(response => this.tasks = response.result);
  }
}
