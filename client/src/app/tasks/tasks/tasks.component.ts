import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { debounceTime, distinctUntilChanged, Subject, Subscription } from 'rxjs';
import { allTags } from 'src/app/tags';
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
  tags = allTags;
  search$ = new Subject<string>();
  private request: Subscription;
  private readonly destroyRef = inject(DestroyRef);
  filters = [
    { status: 'Default', label: 'Tasks.Tasks.All' },
    { status: 'Solved', label: 'Tasks.Tasks.Solved' },
    { status: 'Attempted', label: 'Tasks.Tasks.Attempted' },
    { status: 'NotAttempted', label: 'Tasks.Tasks.NotAttempted' }
  ];

  constructor(private readonly tasksService: TasksService, public accountService: AccountService) { }

  ngOnInit(): void {
    this.loadTasks();
    this.search$.pipe(debounceTime(300), distinctUntilChanged(), takeUntilDestroyed(this.destroyRef)).subscribe(text => {
      this.taskParams.search = text;
      this.pageChanged(1);
    });
  }

  loadTasks() {
    // A slow answer to an earlier search must not replace a newer one
    this.request?.unsubscribe();
    const page = this.accountService.currentUser ? this.tasksService.getTasksForCurrentUser(this.taskParams) : this.tasksService.getTasks(this.taskParams);
    this.request = page.subscribe(response => {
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
