import { Component, inject } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { AccountService } from '../services/account.service';

/** Opened from the link in an email. */
@Component({
    selector: 'app-reset-password',
    template: `
      <div class="page max-w-md">
        <h1>{{ 'Account.ResetTitle' | translate }}</h1>
        @if (done) {
          <p class="mt-6" role="status">{{ 'Account.ResetDone' | translate }}</p>
          <a class="btn btn-primary mt-6" routerLink="/sign_in">{{ 'SignIn.SignIn' | translate }}</a>
        } @else {
          <form class="mt-6 space-y-5" (ngSubmit)="save()">
            <div>
              <label class="label" for="username">{{ 'SignIn.Username' | translate }}</label>
              <input class="field" id="username" name="username" autocomplete="username" readonly [value]="params.get('username')">
            </div>
            <div>
              <label class="label" for="password">{{ 'Account.NewPassword' | translate }}</label>
              <input class="field" id="password" name="password" type="password" autocomplete="new-password" required [(ngModel)]="password" aria-describedby="rules">
              <p id="rules" class="mt-1 text-muted">{{ 'SignUp.PasswordMustHaveAtLeast' | translate }} {{ 'SignUp.PasswordMustContain' | translate }}</p>
            </div>
            @for (error of errors; track error) {
              <p class="error" role="alert">{{ error | translate }}</p>
            }
            <button type="submit" class="btn btn-primary w-full" [disabled]="!password">{{ 'Account.SavePassword' | translate }}</button>
          </form>
          <p class="mt-6"><a class="link" routerLink="/forgot_password">{{ 'Account.AnotherLink' | translate }}</a></p>
        }
      </div>`,
    standalone: false
})
export class ResetPasswordComponent {
  params = inject(ActivatedRoute).snapshot.queryParamMap;
  password = '';
  done = false;
  errors: string[] = [];

  constructor(private readonly accountService: AccountService) { }

  save() {
    this.accountService.resetPassword(this.params.get('username') ?? '', this.params.get('token') ?? '', this.password).subscribe({
      next: () => this.done = true,
      error: errors => this.errors = errors
    });
  }
}
