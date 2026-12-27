import { Component, inject, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { filter, switchMap, take } from 'rxjs';
import { languageByFile, languages } from 'src/app/languages';
import { AlgTask } from 'src/app/models/task';
import { AccountService } from 'src/app/services/account.service';
import { SolutionsService } from 'src/app/services/solutions.service';
import { TasksService } from 'src/app/services/tasks.service';

@Component({
    selector: 'app-task-detail',
    templateUrl: './task-detail.component.html',
    standalone: false
})
export class TaskDetailComponent implements OnInit {
  private route = inject(ActivatedRoute);
  private nameTag = this.route.snapshot.paramMap.get('nameTag');
  task: AlgTask;
  tab = this.route.snapshot.url.at(-1).path;
  languages = languages;
  language = languages[0];
  accept = languages.flatMap(language => language.extensions.map(extension => '.' + extension)).join();
  code = '';
  errors: string[] = [];
  sending = false;
  canRate = false;
  rate: number = null;

  constructor(private tasksService: TasksService,
    private solutionsService: SolutionsService, private router: Router, public accountService: AccountService) { }

  ngOnInit(): void {
    this.tasksService.getTask(this.nameTag).subscribe(task => this.task = task);
    // Guests can't rate, and asking for them would answer 401 and send them to the home page.
    this.accountService.currentUser$.pipe(take(1), filter(user => !!user), switchMap(() => this.tasksService.canRateTask(this.nameTag)))
      .subscribe(canRate => this.canRate = canRate);
  }

  /** Puts the chosen file into the editor, so it can be checked before it is sent. */
  async loadFile(event: Event) {
    const file = (event.target as HTMLInputElement).files[0];
    if(!file) return;
    this.code = await file.text();
    this.errors = [];
    this.language = languageByFile(file.name) ?? this.language;
  }

  submitSolution() {
    if(!this.code.trim()) {
      this.errors = ['Tasks.TaskDetail.PleaseProvideCode'];
      return;
    }
    this.sending = true;
    this.solutionsService.addSolution({ code: this.code, language: this.language.id, algTaskTag: this.nameTag }).subscribe({
      next: () => this.router.navigateByUrl('/solutions'),
      error: error => {
        this.sending = false;
        this.errors = Array.isArray(error) ? error : ['Errors.TryAgain'];
      }
    });
  }

  sendRating() {
    this.tasksService.rateTask(this.nameTag, this.rate).subscribe(() => this.canRate = false);
  }
}
