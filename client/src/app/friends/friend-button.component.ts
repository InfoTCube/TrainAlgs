import { Component, inject, Input } from '@angular/core';
import { Observable } from 'rxjs';
import { relationTo } from '../models/friends';
import { AccountService } from '../services/account.service';
import { FriendsService } from '../services/friends.service';

/** Adds, accepts or removes a friend, whichever makes sense. Nothing for guests and on one's own name. */
@Component({
    selector: 'app-friend-button',
    templateUrl: './friend-button.component.html',
    standalone: false
})
export class FriendButtonComponent {
  @Input({ required: true }) username: string;
  relationTo = relationTo;
  accountService = inject(AccountService);
  friendsService = inject(FriendsService);
  errors: string[] = [];
  sending = false;

  add() {
    this.send(this.friendsService.add(this.username));
  }

  remove() {
    this.send(this.friendsService.remove(this.username));
  }

  private send(request: Observable<object>) {
    this.errors = [];
    this.sending = true;
    request.subscribe({
      next: () => this.sending = false,
      error: errors => {
        this.sending = false;
        this.errors = errors;
      }
    });
  }
}
