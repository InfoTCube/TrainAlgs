import { Component } from '@angular/core';
import { Router } from '@angular/router';
import { isComplete, newTask } from 'src/app/modules/task-form/task-form.component';
import { CompetitionsService } from 'src/app/services/competitions.service';

@Component({
    selector: 'app-competition-adding',
    templateUrl: './competition-adding.component.html',
    standalone: false
})
export class CompetitionAddingComponent {
  name = '';
  description = '';
  start = '';
  end = '';
  submissionsLimit = 10;
  tasks = [newTask()];
  errors: string[] = [];

  constructor(private competitionsService: CompetitionsService, private router: Router) { }

  addTask() {
    this.tasks.push(newTask());
  }

  submit() {
    if(!this.name.trim() || !this.description.trim() || !this.start || !this.end || !this.submissionsLimit || !this.tasks.every(isComplete)) {
      this.errors = ['Competitions.Adding.FillInAll'];
      return;
    }
    this.competitionsService.addCompetition({
      name: this.name, description: this.description, submissionsLimit: this.submissionsLimit, tasks: this.tasks,
      // The inputs hold local time, the API wants UTC
      startDate: new Date(this.start).toISOString(), endDate: new Date(this.end).toISOString()
    }).subscribe({
      next: () => this.router.navigateByUrl('/competitions'),
      error: errors => this.errors = errors
    });
  }
}
