import { Component, OnInit } from '@angular/core';
import { User } from './models/user';
import { AccountService } from './services/account.service';
import { PresenceService } from './services/presence.service';

@Component({
    selector: 'app-root',
    templateUrl: './app.component.html',
    standalone: false
})
export class AppComponent implements OnInit {
  constructor(private accountService: AccountService, private presenceService: PresenceService) {}

  ngOnInit(): void {
    const user: User = JSON.parse(sessionStorage.getItem('user') ?? localStorage.getItem('user'));
    if(user) {
      this.accountService.setCurrentUser(user, false);
      this.presenceService.createHubConnection(user);
    }
  }

  // A plain #main link would go to the home page because of <base href="/">.
  skip(event: Event, main: HTMLElement) {
    event.preventDefault();
    main.focus();
  }
}
