import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { catchError, distinctUntilChanged, EMPTY, map, merge, of, shareReplay, startWith, Subject, switchMap, tap } from 'rxjs';
import { environment } from 'src/environments/environment';
import { Friends } from '../models/friends';
import { AccountService } from './account.service';
import { PresenceService } from './presence.service';

@Injectable({
  providedIn: 'root'
})
export class FriendsService {
  private readonly baseUrl = environment.apiUrl + 'friends';
  private readonly http = inject(HttpClient);
  private readonly accountService = inject(AccountService);
  private readonly presenceService = inject(PresenceService);
  private readonly changed = new Subject<void>();

  /** Friends, requests and invitations of the signed in user, always current. Null while loading and for guests. */
  friends$ = this.accountService.currentUser$.pipe(
    map(user => user?.username),
    distinctUntilChanged(),
    switchMap(username => username ? merge(this.changed, this.presenceService.friendsChanged$).pipe(
      startWith(undefined),
      switchMap(() => this.http.get<Friends>(this.baseUrl).pipe(catchError(() => EMPTY))),
      startWith(null)
    ) : of(null)),
    shareReplay(1)
  );

  /** Asks somebody to be friends, or accepts their request */
  add(username: string) {
    return this.http.put(this.baseUrl + '/' + encodeURIComponent(username), {}).pipe(tap(() => this.changed.next()));
  }

  /** Takes a request back, declines one or ends a friendship */
  remove(username: string) {
    return this.http.delete(this.baseUrl + '/' + encodeURIComponent(username)).pipe(tap(() => this.changed.next()));
  }
}
