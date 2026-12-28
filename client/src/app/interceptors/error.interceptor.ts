import { Injectable } from '@angular/core';
import { HttpErrorResponse, HttpEvent, HttpHandler, HttpInterceptor, HttpRequest } from '@angular/common/http';
import { Router } from '@angular/router';
import { catchError, Observable, throwError } from 'rxjs';
import { AccountService } from '../services/account.service';

/** What a 400 answer says is wrong. The API has three shapes for it. */
export function messagesOf(body: any): string[] {
  if(typeof body == 'string') return [body];
  if(Array.isArray(body)) return body.map(problem => problem.description); // ASP.NET Identity
  if(body?.errors) return Object.values<string[]>(body.errors).flat(); // validation
  return ['Errors.TryAgain'];
}

/** Turns every failed request into a list of messages (texts or translation keys) that a page can show. */
@Injectable()
export class ErrorInterceptor implements HttpInterceptor {
  constructor(private readonly router: Router, private readonly accountService: AccountService) {}

  intercept(request: HttpRequest<unknown>, next: HttpHandler): Observable<HttpEvent<unknown>> {
    return next.handle(request).pipe(catchError((error: HttpErrorResponse) => {
      switch(error.status) {
        case 400:
          return throwError(() => messagesOf(error.error));
        case 401:
          if(request.url.endsWith('account/login')) return throwError(() => ['SignIn.Incorrect']);
          if(this.accountService.currentUser) this.accountService.logout(); // the session has expired
          this.router.navigateByUrl('/sign_in');
          break;
        case 404:
          this.router.navigateByUrl('/not-found');
          break;
        case 429:
          return throwError(() => ['Errors.TooMany']);
        case 500:
          this.router.navigateByUrl('/server-error', { state: { error: error.error } });
          break;
      }
      return throwError(() => ['Errors.TryAgain']);
    }));
  }
}
