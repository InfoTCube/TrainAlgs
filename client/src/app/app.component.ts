import { Component, OnInit } from '@angular/core';
import { AccountService } from './services/account.service';

@Component({
    selector: 'app-root',
    templateUrl: './app.component.html',
    standalone: false
})
export class AppComponent implements OnInit {
  constructor(private readonly accountService: AccountService) {}

  ngOnInit(): void {
    this.accountService.restore();
  }

  // A plain #main link would go to the home page because of <base href="/">.
  skip(event: Event, main: HTMLElement) {
    event.preventDefault();
    main.focus();
  }
}
