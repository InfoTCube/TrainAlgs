import { Component, OnInit } from '@angular/core';
import { switchMap, take } from 'rxjs';
import { Pagination } from 'src/app/models/pagination';
import { ListedTask } from 'src/app/models/listedTask';
import { TasksService } from 'src/app/services/tasks.service';
import { AccountService } from 'src/app/services/account.service';
import { TaskParams } from 'src/app/models/taskParams';
import { pointsTone } from 'src/app/tone';

@Component({
    selector: 'app-tasks',
    templateUrl: './tasks.component.html',
    styleUrls: ['./tasks.component.scss'],
    standalone: false
})
export class TasksComponent implements OnInit {
  tasks: ListedTask[];
  pagination: Pagination;
  taskParams: TaskParams;
  tone = pointsTone;
  filters = [
    { status: 'Default', label: 'Tasks.Tasks.All' },
    { status: 'Solved', label: 'Tasks.Tasks.Solved' },
    { status: 'Attempted', label: 'Tasks.Tasks.Attempted' },
    { status: 'NotAttempted', label: 'Tasks.Tasks.NotAttempted' }
  ];

  constructor(private tasksService: TasksService, public accountService: AccountService) {
    this.taskParams = this.tasksService.getTaskParams();
    this.taskParams.taskStatus = 'Default';
  }

  ngOnInit(): void {
    this.loadTasks();
  }

  loadTasks() {
    this.accountService.currentUser$.pipe(
      take(1),
      switchMap(user => user ? this.tasksService.getTasksForCurrentUser(this.taskParams) : this.tasksService.getTasks(this.taskParams))
    ).subscribe(response => {
      this.tasks = response.result;
      this.pagination = response.pagination;
    });
  }

  pageChanged(page: number) {
    this.taskParams.pageNumber = page;
    this.loadTasks();
  }

  filterByProgress(status: string) {
    this.taskParams.taskStatus = status;
    this.pageChanged(1);
  }
}
