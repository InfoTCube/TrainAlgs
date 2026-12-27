import { Component, OnInit } from '@angular/core';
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
  taskParams = new TaskParams();
  tone = pointsTone;
  filters = [
    { status: 'Default', label: 'Tasks.Tasks.All' },
    { status: 'Solved', label: 'Tasks.Tasks.Solved' },
    { status: 'Attempted', label: 'Tasks.Tasks.Attempted' },
    { status: 'NotAttempted', label: 'Tasks.Tasks.NotAttempted' }
  ];

  constructor(private tasksService: TasksService, public accountService: AccountService) { }

  ngOnInit(): void {
    this.loadTasks();
  }

  loadTasks() {
    const page = this.accountService.currentUser ? this.tasksService.getTasksForCurrentUser(this.taskParams) : this.tasksService.getTasks(this.taskParams);
    page.subscribe(response => {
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
