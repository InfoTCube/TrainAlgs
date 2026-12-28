import { Component } from '@angular/core';

@Component({
    selector: 'app-moderator-tabs',
    template: `
      <h1>{{ 'Moderator.Title' | translate }}</h1>
      <nav class="tabs mt-6" [attr.aria-label]="'Moderator.Title' | translate">
        <a class="tab" routerLink="/moderator/verify-tasks" routerLinkActive="active" ariaCurrentWhenActive="page">{{ 'Menu.Tasks' | translate }}</a>
        <a class="tab" routerLink="/moderator/verify-competitions" routerLinkActive="active" ariaCurrentWhenActive="page">{{ 'Menu.Competitions' | translate }}</a>
      </nav>`,
    standalone: false
})
export class ModeratorTabsComponent { }
