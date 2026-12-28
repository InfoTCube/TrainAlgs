import { Component, inject, OnInit } from '@angular/core';
import { AbstractControl, FormControl, FormGroup, ValidatorFn, Validators } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { AccountService } from '../services/account.service';

@Component({
    selector: 'app-sign-up',
    templateUrl: './sign-up.component.html',
    standalone: false
})
export class SignUpComponent implements OnInit {
  signUpForm: FormGroup;
  errors: string[] = [];
  private readonly returnUrl = inject(ActivatedRoute).snapshot.queryParamMap.get('returnUrl');
  fields = [
    { name: 'firstName', label: 'SignUp.FirstName', type: 'text', autocomplete: 'given-name', wide: false },
    { name: 'lastName', label: 'SignUp.LastName', type: 'text', autocomplete: 'family-name', wide: false },
    { name: 'email', label: 'SignUp.Email', type: 'email', autocomplete: 'email', wide: true },
    { name: 'username', label: 'SignUp.Username', type: 'text', autocomplete: 'username', wide: true },
    { name: 'password', label: 'SignUp.Password', type: 'password', autocomplete: 'new-password', wide: false },
    { name: 'confirmPassword', label: 'SignUp.ConfirmPassword', type: 'password', autocomplete: 'new-password', wide: false }
  ];
  private readonly messages = {
    firstName: { required: 'SignUp.ProvideFirstName' },
    lastName: { required: 'SignUp.ProvideLastName' },
    email: { required: 'SignUp.ProvideCorrectEmail', email: 'SignUp.ProvideCorrectEmail' },
    username: { required: 'SignUp.ProvideUsername', minlength: 'SignUp.UsernameMustHaveAtLeast', maxlength: 'SignUp.UsernameMustHaveAtMost' },
    password: { required: 'SignUp.ProvidePassword', minlength: 'SignUp.PasswordMustHaveAtLeast', maxlength: 'SignUp.PasswordMustHaveAtMost', containsAllTypes: 'SignUp.PasswordMustContain' },
    confirmPassword: { required: 'SignUp.ProvideConfirmPassword', isMatching: 'SignUp.PasswordsMustBeSame' }
  };

  constructor(private readonly accountService: AccountService, private readonly router: Router) { }

  ngOnInit(): void {
    this.initializeForm();
  }

  initializeForm() {
    this.signUpForm = new FormGroup({
      firstName: new FormControl('', Validators.required),
      lastName: new FormControl('', Validators.required),
      email: new FormControl('', [Validators.required, Validators.email]),
      username: new FormControl('', [Validators.required, Validators.minLength(3), Validators.maxLength(32)]),
      password: new FormControl('', [Validators.required, Validators.minLength(7), Validators.maxLength(32), this.containsAllTypes()]),
      confirmPassword: new FormControl('', [Validators.required, this.matchValues('password')])
    });
    this.signUpForm.controls.password.valueChanges.subscribe(() => {
      this.signUpForm.controls.confirmPassword.updateValueAndValidity();
    });
  }

  matchValues(matchTo: string): ValidatorFn {
    return (control: AbstractControl) => {
      return control?.value == control?.parent?.controls[matchTo].value 
        ? null : {isMatching: true};
    };
  }

  containsAllTypes(): ValidatorFn {
    return (control: AbstractControl) => {
      return control?.value.match(/^(?=.*\d)(?=.*[@$!%*#?&])(?=.*[a-z])(?=.*[A-Z])(?=.*[a-zA-Z]).{7,32}$/) ? null : {containsAllTypes: true};
    }
  }

  /** Translation key of the field's first error, once the user has been to the field. */
  error(name: string): string {
    const control = this.signUpForm.get(name);
    return control.touched && control.errors ? this.messages[name][Object.keys(control.errors)[0]] : '';
  }

  register() {
    if(this.signUpForm.invalid) return this.signUpForm.markAllAsTouched();
    this.accountService.register(this.signUpForm.value).subscribe(response => {
      this.router.navigateByUrl(this.returnUrl ?? '/');
    }, error => {
      this.errors = error;
    });
  }
}
