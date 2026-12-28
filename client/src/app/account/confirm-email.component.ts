import { Component, inject, OnInit } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { AccountService } from '../services/account.service';

/** Opened from the link in an email. */
@Component({
    selector: 'app-confirm-email',
    template: `
      <div class="page max-w-md">
        <h1>{{ 'Account.ConfirmTitle' | translate }}</h1>
        <div class="mt-6" aria-live="polite">
          @if (done) {
            <p class="ok">{{ 'Account.ConfirmDone' | translate }}</p>
            <a class="btn btn-primary mt-6" routerLink="/tasks">{{ 'Home.Browse' | translate }}</a>
          }
          @for (error of errors; track error) {
            <p class="error">{{ error | translate }}</p>
          }
        </div>
      </div>`,
    standalone: false
})
export class ConfirmEmailComponent implements OnInit {
  done = false;
  errors: string[] = [];
  private readonly params = inject(ActivatedRoute).snapshot.queryParamMap;

  constructor(private readonly accountService: AccountService) { }

  ngOnInit(): void {
    this.accountService.confirmEmail(this.params.get('username') ?? '', this.params.get('token') ?? '').subscribe({
      next: () => this.done = true,
      error: errors => this.errors = errors
    });
  }
}
