import { Component } from '@angular/core';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { TestGroup } from 'src/app/models/testGroup';
import { TasksService } from 'src/app/services/tasks.service';

@Component({
    selector: 'app-task-adding',
    templateUrl: './task-adding.component.html',
    standalone: false
})
export class TaskAddingComponent {
  addTaskForm = new FormGroup({
    name: new FormControl('', Validators.required),
    timeLimit: new FormControl<number>(1000, Validators.required),
    memoryLimit: new FormControl<number>(128, Validators.required),
    content: new FormControl('', Validators.required)
  });
  errors: string[] = [];
  tab = 'editor';
  testGroups: TestGroup[] = [0, 1].map(number => this.newGroup(number));

  constructor(private router: Router, private tasksService: TasksService) { }

  addTask() {
    if(this.addTaskForm.invalid) {
      this.addTaskForm.markAllAsTouched();
      this.errors = ['Tasks.TaskAdding.FillInAll'];
      return;
    }
    this.tasksService.addTask({ ...this.addTaskForm.getRawValue(), testGroups: this.testGroups }).subscribe({
      next: () => this.router.navigateByUrl('/tasks'),
      error: error => this.errors = error
    });
  }

  private newGroup(number: number): TestGroup {
    return { number, points: 0, tests: [{ number: 1, input: '', output: '' }] };
  }

  addTestGroup() {
    this.testGroups.push(this.newGroup(this.testGroups.length));
  }

  addTest(groupIndex: number) {
    this.testGroups[groupIndex].tests.push({number: this.testGroups[groupIndex].tests.length+1, input: "", output: ""});
  }

  deleteTestGroup(groupIndex: number) {
    this.testGroups.splice(groupIndex, 1);
    this.testGroups.forEach((element, index) => { element.number = index});
  }

  deleteTest(groupIndex: number, testIndex: number) {
    const tests = this.testGroups[groupIndex].tests;
    tests.splice(testIndex, 1);
    tests.forEach((test, index) => test.number = index + 1);
  }
}
