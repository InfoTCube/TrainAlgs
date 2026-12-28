import { Component, inject } from '@angular/core';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { AccountService } from '../services/account.service';

@Component({
    selector: 'app-sign-in',
    templateUrl: './sign-in.component.html',
    standalone: false
})
export class SignInComponent {
  errors: string[] = [];
  /** The page that asked to sign in, like an invitation to a duel */
  private readonly returnUrl = inject(ActivatedRoute).snapshot.queryParamMap.get('returnUrl');
  signInForm = new FormGroup({
    username: new FormControl('', Validators.required),
    password: new FormControl('', Validators.required),
    rememberMe: new FormControl(false)
  });

  constructor(private readonly accountService: AccountService, private readonly router: Router) { }

  login() {
    if(this.signInForm.invalid) return this.signInForm.markAllAsTouched();
    this.accountService.login(this.signInForm.getRawValue()).subscribe({
      next: () => this.router.navigateByUrl(this.returnUrl ?? '/tasks'),
      error: errors => this.errors = errors
    });
  }
}
