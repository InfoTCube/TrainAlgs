import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { filter, map } from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RunResult } from 'src/app/models/run';
import { PresenceService } from 'src/app/services/presence.service';
import { statusKey, verdictTone } from 'src/app/tone';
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
  private readonly route = inject(ActivatedRoute);
  private readonly nameTag = this.route.snapshot.paramMap.get('nameTag');
  task: AlgTask;
  /** Changes without leaving the page, so the code in the editor is kept */
  tab$ = this.route.paramMap.pipe(map(params => params.get('tab')));
  languages = languages;
  language = languages[0];
  accept = languages.flatMap(language => language.extensions.map(extension => '.' + extension)).join();
  code = '';
  errors: string[] = [];
  sending = false;
  /** Code of the duel this task is solved in */
  duel = this.route.snapshot.queryParamMap.get('duel');
  input = '';
  running = '';
  result: RunResult;
  runErrors: string[] = [];
  statusKey = statusKey;
  verdict = verdictTone;
  private readonly destroyRef = inject(DestroyRef);
  canRate = false;
  rate: number = null;

  constructor(private readonly tasksService: TasksService,
    private readonly solutionsService: SolutionsService, private readonly presenceService: PresenceService, private readonly router: Router, public accountService: AccountService) { }

  ngOnInit(): void {
    this.tasksService.getTask(this.nameTag).subscribe(task => {
      this.task = task;
      this.input = task.exampleTestGroup?.tests[0]?.input ?? '';
    });
    this.presenceService.runFinished$.pipe(filter(result => result.runId == this.running), takeUntilDestroyed(this.destroyRef)).subscribe(result => {
      this.running = '';
      this.result = result;
    });
    // Guests can't rate, and asking for them would answer 401 and send them to the home page.
    if(this.accountService.currentUser) this.tasksService.canRateTask(this.nameTag).subscribe(canRate => this.canRate = canRate);
  }

  /** Puts the chosen file into the editor, so it can be checked before it is sent. */
  async loadFile(event: Event) {
    const file = (event.target as HTMLInputElement).files[0];
    if(!file) return;
    this.code = await file.text();
    this.errors = [];
    this.language = languageByFile(file.name) ?? this.language;
  }

  /** Runs the code on the user's own data, without submitting it. */
  run() {
    if(!this.code.trim()) {
      this.runErrors = ['Tasks.TaskDetail.PleaseProvideCode'];
      return;
    }
    const runId = this.running = String(Math.random());
    const fail = (errors: string[]) => {
      if(this.running != runId) return;
      this.running = '';
      this.runErrors = errors;
    };
    this.result = null;
    this.runErrors = [];
    this.solutionsService.run({ runId, code: this.code, language: this.language.id, input: this.input, algTaskTag: this.nameTag }).subscribe({ error: fail });
    setTimeout(() => fail(['Tasks.TaskDetail.RunTookTooLong']), 60_000);
  }

  submitSolution() {
    if(!this.code.trim()) {
      this.errors = ['Tasks.TaskDetail.PleaseProvideCode'];
      return;
    }
    this.sending = true;
    this.solutionsService.addSolution({ code: this.code, language: this.language.id, algTaskTag: this.nameTag }).subscribe({
      next: () => this.router.navigateByUrl(this.duel ? '/duels/' + this.duel : '/solutions'),
      error: errors => {
        this.sending = false;
        this.errors = errors;
      }
    });
  }

  sendRating() {
    this.tasksService.rateTask(this.nameTag, this.rate).subscribe(() => this.canRate = false);
  }
}
