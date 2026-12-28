import { Component } from '@angular/core';
import { AccountService } from '../services/account.service';

/** Shown on every page until the user confirms their address. */
@Component({
    selector: 'app-email-reminder',
    template: `
      @if ((accountService.currentUser$ | async)?.emailConfirmed === false) {
        <div class="bg-panel" role="status">
          <div class="mx-auto flex max-w-6xl flex-wrap items-center gap-x-4 px-4 py-2 sm:px-6">
            <p>{{ message | translate }}</p>
            @if (!sent) {
              <button type="button" class="link min-h-[44px]" (click)="resend()">{{ 'Account.Resend' | translate }}</button>
            }
          </div>
        </div>
      }`,
    standalone: false
})
export class EmailReminderComponent {
  message = 'Account.Reminder';
  sent = false;

  constructor(public accountService: AccountService) { }

  resend() {
    this.accountService.resendConfirmation().subscribe({
      next: () => { this.message = 'Account.Resent'; this.sent = true; },
      error: errors => this.message = errors[0]
    });
  }
}
