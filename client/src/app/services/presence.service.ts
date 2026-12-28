import { Injectable } from '@angular/core';
import { HubConnection, HubConnectionBuilder } from '@microsoft/signalr';
import { BehaviorSubject, Subject } from 'rxjs';
import { environment } from 'src/environments/environment';
import { RunResult } from '../models/run';
import { User } from '../models/user';

@Injectable({
  providedIn: 'root'
})
export class PresenceService {
  private hubConnection: HubConnection;
  private readonly onlineUsersSource = new BehaviorSubject<string[]>([]);
  onlineUsers$ = this.onlineUsersSource.asObservable();
  private readonly solutionJudgedSource = new Subject<number>();
  solutionJudged$ = this.solutionJudgedSource.asObservable();

  private readonly runFinishedSource = new Subject<RunResult>();
  runFinished$ = this.runFinishedSource.asObservable();
  private readonly duelChangedSource = new Subject<string>();
  /** Code of a duel somebody joined, sent a solution in or got a result in */
  duelChanged$ = this.duelChangedSource.asObservable();

  private readonly friendsChangedSource = new Subject<void>();
  /** A friend, a request or an invitation to a duel came or went */
  friendsChanged$ = this.friendsChangedSource.asObservable();

  createHubConnection(user: User) {
    this.hubConnection = new HubConnectionBuilder()
      .withUrl(environment.hubUrl + 'presence', { accessTokenFactory: () => user.token })
      .withAutomaticReconnect()
      .build();

    // Before start, so that nothing sent right after connecting is missed
    this.hubConnection.on('GetOnlineUsers', (usernames: string[]) => this.onlineUsersSource.next(usernames));
    this.hubConnection.on('UserIsOnline', (username: string) => this.onlineUsersSource.next([...this.onlineUsersSource.value, username]));
    this.hubConnection.on('UserIsOffline', (username: string) => this.onlineUsersSource.next(this.onlineUsersSource.value.filter(x => x !== username)));
    this.hubConnection.on('SolutionJudged', (id: number) => this.solutionJudgedSource.next(id));
    this.hubConnection.on('RunFinished', (result: RunResult) => this.runFinishedSource.next(result));
    this.hubConnection.on('DuelChanged', (code: string) => this.duelChangedSource.next(code));
    this.hubConnection.on('FriendsChanged', () => this.friendsChangedSource.next());
    this.hubConnection.onreconnected(() => this.friendsChangedSource.next()); // something may have been missed

    this.hubConnection.start().catch(error => console.error(error));
  }

  stopHubConnection() {
    this.hubConnection?.stop().catch(error => console.error(error));
  }
}
