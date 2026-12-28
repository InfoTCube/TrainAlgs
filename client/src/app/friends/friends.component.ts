import { Component, inject } from '@angular/core';
import { ListingParams } from '../models/listingParams';
import { Pagination } from '../models/pagination';
import { SearchedMember } from '../models/searchedMember';
import { AccountService } from '../services/account.service';
import { FriendsService } from '../services/friends.service';
import { MembersService } from '../services/members.service';
import { PresenceService } from '../services/presence.service';

/** Friends, requests that wait for an answer and a search for new people. */
@Component({
    selector: 'app-friends',
    templateUrl: './friends.component.html',
    standalone: false
})
export class FriendsComponent {
  friends$ = inject(FriendsService).friends$;
  onlineUsers$ = inject(PresenceService).onlineUsers$;
  me = inject(AccountService).currentUser.username;
  text = '';
  found: SearchedMember[] | null = null;
  pagination: Pagination;
  private searched = '';
  private readonly params = new ListingParams();

  constructor(private readonly membersService: MembersService) { }

  search() {
    this.searched = this.text.trim();
    if(this.searched.length > 2) this.pageChanged(1);
  }

  pageChanged(page: number) {
    this.params.pageNumber = page;
    this.membersService.searchMembers(this.params, this.searched).subscribe(response => {
      this.found = response.result;
      this.pagination = response.pagination;
    });
  }
}
