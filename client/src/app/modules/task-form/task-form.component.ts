import { Component, Input } from '@angular/core';
import { allTags } from 'src/app/tags';
import { NewTask, TasksService } from 'src/app/services/tasks.service';
import { TestGroup } from 'src/app/models/testGroup';

const newGroup = (number: number): TestGroup => ({ number, points: number == 1 ? 100 : 0, tests: [{ number: 1, input: '', output: '' }] });

export function newTask(): NewTask {
  return { name: '', content: '', tags: [], timeLimit: 1000, memoryLimit: 128, testGroups: [newGroup(0), newGroup(1)] };
}

export function isComplete(task: NewTask): boolean {
  return !!(task.name.trim() && task.content.trim() && task.timeLimit && task.memoryLimit);
}

/** Editor of one new task, with a preview. Writes straight into the task it is given. */
@Component({
    selector: 'app-task-form',
    templateUrl: './task-form.component.html',
    standalone: false
})
export class TaskFormComponent {
  @Input({ required: true }) task: NewTask;
  /** Makes ids unique when there are several forms on a page */
  @Input() prefix = '';
  preview = false;
  tags = allTags;
  fileErrors: string[] = [];

  constructor(private readonly tasksService: TasksService) { }

  toggleTag(tag: string) {
    this.task.tags = this.task.tags.includes(tag) ? this.task.tags.filter(other => other != tag) : [...this.task.tags, tag];
  }

  loadTests(input: HTMLInputElement) {
    this.fileErrors = [];
    this.tasksService.readTests(input.files[0]).subscribe({
      next: groups => this.task.testGroups = groups,
      error: errors => this.fileErrors = errors
    });
    input.value = ''; // so that the same file can be chosen again
  }

  addGroup() {
    this.task.testGroups.push(newGroup(this.task.testGroups.length));
    this.task.testGroups.at(-1).points = 0;
  }

  deleteGroup(group: TestGroup) {
    this.task.testGroups = this.task.testGroups.filter(other => other != group);
    this.task.testGroups.forEach((other, index) => other.number = index);
  }

  addTest(group: TestGroup) {
    group.tests.push({ number: group.tests.length + 1, input: '', output: '' });
  }

  deleteTest(group: TestGroup, index: number) {
    group.tests.splice(index, 1);
    group.tests.forEach((test, i) => test.number = i + 1);
  }
}
