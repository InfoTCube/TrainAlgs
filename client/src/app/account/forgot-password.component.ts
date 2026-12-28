import { Component } from '@angular/core';
import { AccountService } from '../services/account.service';

@Component({
    selector: 'app-forgot-password',
    template: `
      <div class="page max-w-md">
        <h1>{{ 'Account.ForgotTitle' | translate }}</h1>
        @if (sent) {
          <p class="mt-6" role="status">{{ 'Account.ForgotSent' | translate }}</p>
        } @else {
          <p class="mt-4">{{ 'Account.ForgotAbout' | translate }}</p>
          <form class="mt-6 space-y-5" (ngSubmit)="send()" #form="ngForm">
            <div>
              <label class="label" for="email">{{ 'SignUp.Email' | translate }}</label>
              <input class="field" id="email" name="email" type="email" autocomplete="email" required email [(ngModel)]="email">
            </div>
            @for (error of errors; track error) {
              <p class="error" role="alert">{{ error | translate }}</p>
            }
            <button type="submit" class="btn btn-primary w-full" [disabled]="form.invalid">{{ 'Account.SendLink' | translate }}</button>
          </form>
        }
      </div>`,
    standalone: false
})
export class ForgotPasswordComponent {
  email = '';
  sent = false;
  errors: string[] = [];

  constructor(private readonly accountService: AccountService) { }

  send() {
    this.accountService.forgotPassword(this.email).subscribe({
      next: () => this.sent = true,
      error: errors => this.errors = errors
    });
  }
}
