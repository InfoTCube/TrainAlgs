import { Component, OnInit } from '@angular/core';
import { UntypedFormControl, UntypedFormGroup, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { TestGroup } from 'src/app/models/testGroup';
import { TasksService } from 'src/app/services/tasks.service';

@Component({
    selector: 'app-task-adding',
    templateUrl: './task-adding.component.html',
    standalone: false
})
export class TaskAddingComponent implements OnInit {
  addTaskForm: UntypedFormGroup;
  validationErrors: string[] = [];
  tab = 'editor';
  testGroups: TestGroup[] = [];

  constructor(private router: Router, private tasksService: TasksService) { }

  ngOnInit(): void {
    this.initializeForm();
  }

  addTask() {
    if(this.addTaskForm.invalid) {
      this.addTaskForm.markAllAsTouched();
      this.validationErrors = ['Tasks.TaskAdding.FillInAll'];
      return;
    }
    this.tasksService.addTask({ ...this.addTaskForm.value, testGroups: this.testGroups }).subscribe({
      next: () => this.router.navigateByUrl('/tasks'),
      error: error => this.validationErrors = Array.isArray(error) ? error : ['Errors.TryAgain']
    });
  }

  initializeForm() {
    this.addTaskForm = new UntypedFormGroup({
      name: new UntypedFormControl('', Validators.required),
      timeLimit: new UntypedFormControl('', Validators.required),
      memoryLimit: new UntypedFormControl('', Validators.required),
      content: new UntypedFormControl('', Validators.required),
    });

    this.testGroups.push({number: 0, points: 0, tests: [{number: 1, input: "", output: ""}]});
    this.testGroups.push({number: 1, points: 0, tests: [{number: 1, input: "", output: ""}]});
  }

  addTestGroup() {
    this.testGroups.push({number: this.testGroups.length, points: 0, tests: [{number: 1, input: "", output: ""}]});
  }

  addTest(groupIndex: number) {
    this.testGroups[groupIndex].tests.push({number: this.testGroups[groupIndex].tests.length+1, input: "", output: ""});
  }

  deleteTestGroup(groupIndex: number) {
    this.testGroups.splice(groupIndex, 1);
    this.testGroups.forEach((element, index) => { element.number = index});
  }

  deleteTest(groupIndex: number, testIndex: number) {
    this.testGroups[groupIndex].tests.splice(testIndex, 1);
    this.testGroups[groupIndex].tests.forEach((element, index) => { element.number = index+1});
    this.testGroups.forEach((element, index) => { if(element.tests.length == 0) this.testGroups.splice(index, 1)});
    this.testGroups.forEach((element, index) => { element.number = index});
  }
}
