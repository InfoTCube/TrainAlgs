import { inject } from '@angular/core';
import { ActivatedRouteSnapshot, CanActivateFn, Router } from '@angular/router';
import { map, take } from 'rxjs';
import { User } from '../models/user';
import { AccountService } from '../services/account.service';

function allowIf(condition: (user: User | null, route: ActivatedRouteSnapshot) => boolean, otherwise: string): CanActivateFn {
  return (route, state) => {
    const router = inject(Router);
    return inject(AccountService).currentUser$.pipe(take(1), map(user => condition(user, route)
      || router.createUrlTree([otherwise], { queryParams: otherwise == '/sign_in' ? { returnUrl: state.url } : {} })));
  };
}

export const signedIn = allowIf(user => !!user, '/sign_in');
export const guest = allowIf(user => !user, '/');
export const hasRole = (...roles: string[]) => allowIf(user => !!user?.roles.some(role => roles.includes(role)), '/');
/** Everyone may read a statement, the other tabs of a task need an account. */
export const taskTab = allowIf((user, route) => !!user || route.params.tab == 'statement', '/sign_in');
