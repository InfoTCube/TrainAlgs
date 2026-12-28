import { Component } from '@angular/core';
import { Router } from '@angular/router';
import { isComplete, newTask } from 'src/app/modules/task-form/task-form.component';
import { TasksService } from 'src/app/services/tasks.service';

@Component({
    selector: 'app-task-adding',
    templateUrl: './task-adding.component.html',
    standalone: false
})
export class TaskAddingComponent {
  task = newTask();
  errors: string[] = [];

  constructor(private router: Router, private tasksService: TasksService) { }

  addTask() {
    if(!isComplete(this.task)) {
      this.errors = ['Tasks.TaskAdding.FillInAll'];
      return;
    }
    this.tasksService.addTask(this.task).subscribe({
      next: () => this.router.navigateByUrl('/tasks'),
      error: errors => this.errors = errors
    });
  }
}
