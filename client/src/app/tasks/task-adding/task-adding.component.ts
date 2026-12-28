import { Location } from '@angular/common';
import { Component, inject, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { isComplete, newTask } from 'src/app/modules/task-form/task-form.component';
import { NewTask, TasksService } from 'src/app/services/tasks.service';

/** Adds a task, or edits the one from the address. */
@Component({
    selector: 'app-task-adding',
    templateUrl: './task-adding.component.html',
    standalone: false
})
export class TaskAddingComponent implements OnInit {
  nameTag = inject(ActivatedRoute).snapshot.paramMap.get('nameTag');
  task: NewTask;
  errors: string[] = [];

  constructor(private readonly router: Router, private readonly location: Location, private readonly tasksService: TasksService) { }

  ngOnInit(): void {
    if(this.nameTag) this.tasksService.getTaskToEdit(this.nameTag).subscribe(task => this.task = task);
    else this.task = newTask();
  }

  save() {
    if(!isComplete(this.task)) {
      this.errors = ['Tasks.TaskAdding.FillInAll'];
      return;
    }
    const request = this.nameTag ? this.tasksService.editTask(this.nameTag, this.task) : this.tasksService.addTask(this.task);
    request.subscribe({
      // Editing starts from the author's list or from a moderator's, so go back there
      next: () => this.nameTag && history.length > 1 ? this.location.back() : this.router.navigateByUrl('/my-work'),
      error: errors => this.errors = errors
    });
  }
}
