import { Injectable } from '@angular/core';
import { HubConnection, HubConnectionBuilder } from '@microsoft/signalr';
import { BehaviorSubject, Subject } from 'rxjs';
import { environment } from 'src/environments/environment';
import { User } from '../models/user';

@Injectable({
  providedIn: 'root'
})
export class PresenceService {
  private hubConnection: HubConnection;
  private onlineUsersSource = new BehaviorSubject<string[]>([]);
  onlineUsers$ = this.onlineUsersSource.asObservable();
  private solutionJudgedSource = new Subject<number>();
  solutionJudged$ = this.solutionJudgedSource.asObservable();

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

    this.hubConnection.start().catch(error => console.error(error));
  }

  stopHubConnection() {
    this.hubConnection?.stop().catch(error => console.error(error));
  }
}
