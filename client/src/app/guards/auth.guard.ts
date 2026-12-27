import { Injectable } from '@angular/core';

import { Router, UrlTree } from '@angular/router';
import { map, Observable } from 'rxjs';
import { AccountService } from '../services/account.service';

@Injectable({
  providedIn: 'root'
})
export class AuthGuard  {
  constructor(private accountService: AccountService, private router: Router) {}

  canActivate(): Observable<boolean | UrlTree> {
    return this.accountService.currentUser$.pipe(
      map(user => {
        if(user) return true;
        return this.router.parseUrl('/sign_in');
      })
    );
  }

}
