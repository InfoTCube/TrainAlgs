import { formatDate, Location } from '@angular/common';
import { Component, inject, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { isComplete, newTask } from 'src/app/modules/task-form/task-form.component';
import { CompetitionsService, NewCompetition } from 'src/app/services/competitions.service';

// The date inputs hold local time, the API wants UTC
const toInput = (date: string) => formatDate(date, 'yyyy-MM-ddTHH:mm', 'en');
const fromInput = (date: string) => new Date(date).toISOString();

/** Creates a competition, or edits the one from the address. */
@Component({
    selector: 'app-competition-adding',
    templateUrl: './competition-adding.component.html',
    standalone: false
})
export class CompetitionAddingComponent implements OnInit {
  id = inject(ActivatedRoute).snapshot.paramMap.get('id');
  competition: NewCompetition;
  errors: string[] = [];

  constructor(private readonly competitionsService: CompetitionsService, private readonly router: Router, private readonly location: Location) { }

  ngOnInit(): void {
    if(!this.id) {
      this.competition = { name: '', description: '', startDate: '', endDate: '', submissionsLimit: 10, tasks: [newTask()] };
      return;
    }
    this.competitionsService.getCompetitionToEdit(this.id).subscribe(competition =>
      this.competition = { ...competition, startDate: toInput(competition.startDate), endDate: toInput(competition.endDate) });
  }

  addTask() {
    this.competition.tasks.push(newTask());
  }

  save() {
    const { name, description, startDate, endDate, submissionsLimit, tasks } = this.competition;
    if(!name.trim() || !description.trim() || !startDate || !endDate || !submissionsLimit || !tasks.every(isComplete)) {
      this.errors = ['Competitions.Adding.FillInAll'];
      return;
    }
    const competition = { ...this.competition, startDate: fromInput(startDate), endDate: fromInput(endDate) };
    const request = this.id ? this.competitionsService.editCompetition(this.id, competition) : this.competitionsService.addCompetition(competition);
    request.subscribe({
      next: () => this.id && history.length > 1 ? this.location.back() : this.router.navigateByUrl('/my-work'),
      error: errors => this.errors = errors
    });
  }
}
