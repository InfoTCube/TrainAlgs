import { Component, inject } from '@angular/core';
import { AccountService } from 'src/app/services/account.service';
import { TasksService } from 'src/app/services/tasks.service';

@Component({
    selector: 'app-daily-task',
    template: `
      @if (task$ | async; as task) {
        <section class="flex flex-wrap items-center gap-x-6 gap-y-3 rounded-md bg-panel p-5" aria-labelledby="daily">
          <div class="flex-1">
            <h2 id="daily">{{ 'Daily.Title' | translate }}</h2>
            <p class="mt-1 text-lg"><span class="plate mr-2">{{ task.nameTag }}</span><span class="font-semibold">{{ task.name }}</span></p>
          </div>
          @if (accountService.currentUser$ | async) {
            <p>
              <span class="font-display text-3xl font-bold tabular-nums">{{ task.streak }}</span> {{ 'Daily.Streak' | translate }}
              <span class="block" [class.ok]="task.solvedToday" [class.text-muted]="!task.solvedToday">{{ (task.solvedToday ? 'Daily.Done' : 'Daily.NotYet') | translate }}</span>
            </p>
          }
          <a class="btn" [class.btn-primary]="!task.solvedToday" [routerLink]="['/tasks', task.nameTag, 'statement']">{{ 'Duels.SeeTask' | translate }}</a>
        </section>
      }`,
    standalone: false
})
export class DailyTaskComponent {
  accountService = inject(AccountService);
  task$ = inject(TasksService).getDailyTask();
}
