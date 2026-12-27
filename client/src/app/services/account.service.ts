import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { BehaviorSubject, tap } from 'rxjs';
import { environment } from 'src/environments/environment';
import { User } from '../models/user';
import { PresenceService } from './presence.service';

/** The API puts one role into the token as text and several as a list. */
export function rolesFromToken(token: string): string[] {
  // Tokens use base64url, atob only knows plain base64
  const payload = token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/');
  return [JSON.parse(atob(payload)).role ?? []].flat();
}

@Injectable({
  providedIn: 'root'
})
export class AccountService {
  private baseUrl = environment.apiUrl + 'account/';
  private currentUserSource = new BehaviorSubject<User>(null);
  currentUser$ = this.currentUserSource.asObservable();

  constructor(private http: HttpClient, private presenceService: PresenceService) { }

  get currentUser(): User | null {
    return this.currentUserSource.value;
  }

  login(model: { username: string, password: string, rememberMe: boolean }) {
    return this.http.post<User>(this.baseUrl + 'login', model).pipe(tap(user => this.signIn(user, model.rememberMe)));
  }

  register(model: object) {
    return this.http.post<User>(this.baseUrl + 'register', model).pipe(tap(user => this.signIn(user)));
  }

  /** Signs in the user this browser remembers, if there is one. */
  restore() {
    const user: User = JSON.parse(sessionStorage.getItem('user') ?? localStorage.getItem('user'));
    if(user) this.signIn(user);
  }

  logout() {
    sessionStorage.removeItem('user');
    localStorage.removeItem('user');
    this.currentUserSource.next(null);
    this.presenceService.stopHubConnection();
  }

  private signIn(user: User, rememberMe = false) {
    user.roles = rolesFromToken(user.token);
    sessionStorage.setItem('user', JSON.stringify(user));
    if(rememberMe) localStorage.setItem('user', JSON.stringify(user));
    this.currentUserSource.next(user);
    this.presenceService.createHubConnection(user);
  }
}
