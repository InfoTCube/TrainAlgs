import { Component } from '@angular/core';
import { UntypedFormControl, UntypedFormGroup, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { AccountService } from '../services/account.service';

@Component({
    selector: 'app-sign-in',
    templateUrl: './sign-in.component.html',
    standalone: false
})
export class SignInComponent {
  error = '';
  signInForm = new UntypedFormGroup({
    username: new UntypedFormControl('', Validators.required),
    password: new UntypedFormControl('', Validators.required),
    rememberMe: new UntypedFormControl(false)
  });

  constructor(private accountService: AccountService, private router: Router) { }

  login() {
    if(this.signInForm.invalid) return this.signInForm.markAllAsTouched();
    this.accountService.login(this.signInForm.value).subscribe({
      next: () => this.router.navigateByUrl('/tasks'),
      error: status => {
        this.router.navigateByUrl('/sign_in'); // the error interceptor sends every 401 to the home page
        this.error = status == 401 ? 'SignIn.Incorrect' : 'Errors.TryAgain';
      }
    });
  }
}
