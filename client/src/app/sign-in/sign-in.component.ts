import { Component } from '@angular/core';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { AccountService } from '../services/account.service';

@Component({
    selector: 'app-sign-in',
    templateUrl: './sign-in.component.html',
    standalone: false
})
export class SignInComponent {
  errors: string[] = [];
  signInForm = new FormGroup({
    username: new FormControl('', Validators.required),
    password: new FormControl('', Validators.required),
    rememberMe: new FormControl(false)
  });

  constructor(private accountService: AccountService, private router: Router) { }

  login() {
    if(this.signInForm.invalid) return this.signInForm.markAllAsTouched();
    this.accountService.login(this.signInForm.getRawValue()).subscribe({
      next: () => this.router.navigateByUrl('/tasks'),
      error: errors => this.errors = errors
    });
  }
}
