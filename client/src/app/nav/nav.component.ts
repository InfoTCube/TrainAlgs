import { Component } from '@angular/core';
import { NavigationEnd, Router } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { AccountService } from '../services/account.service';
import { BusyService } from '../services/busy.service';
import { FriendsService } from '../services/friends.service';

@Component({
    selector: 'app-nav',
    templateUrl: './nav.component.html',
    styleUrls: ['./nav.component.scss'],
    standalone: false
})
export class NavComponent {
  open = false;
  dark = localStorage.theme ? localStorage.theme == 'dark' : matchMedia('(prefers-color-scheme: dark)').matches;
  lang = localStorage.lang == 'pl' ? 'pl' : 'en';

  constructor(public accountService: AccountService, public busy: BusyService, public router: Router, public friendsService: FriendsService, private readonly translate: TranslateService) {
    this.applyTheme();
    this.applyLang();
    this.router.events.subscribe(event => {
      if(event instanceof NavigationEnd) this.open = false;
    });
  }

  logout() {
    this.accountService.logout();
    this.router.navigateByUrl('/sign_in');
  }

  switchLang() {
    this.lang = localStorage.lang = this.lang == 'pl' ? 'en' : 'pl';
    this.applyLang();
  }

  switchTheme() {
    this.dark = !this.dark;
    localStorage.theme = this.dark ? 'dark' : 'light';
    this.applyTheme();
  }

  private applyLang() {
    this.translate.use(this.lang);
    document.documentElement.lang = this.lang;
  }

  private applyTheme() {
    document.documentElement.classList.toggle('dark', this.dark);
  }
}
