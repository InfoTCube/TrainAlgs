import { Component, DestroyRef, ElementRef, inject, OnInit, ViewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { debounceTime, distinctUntilChanged, filter, fromEvent, map } from 'rxjs';
import { ListingParams } from 'src/app/models/listingParams';
import { Pagination } from 'src/app/models/pagination';
import { SearchedMember } from 'src/app/models/searchedMember';
import { AdminService } from 'src/app/services/admin.service';
import { MembersService } from 'src/app/services/members.service';
import { PresenceService } from 'src/app/services/presence.service';

@Component({
    selector: 'app-users',
    templateUrl: './users.component.html',
    standalone: false
})
export class UsersComponent implements OnInit {
  @ViewChild('usersSearchInput', { static: true }) usersSearchInput: ElementRef<HTMLInputElement>;
  users: SearchedMember[] = [];
  pagination: Pagination;
  params = new ListingParams();
  searchText = '';
  selected = '';
  private destroyRef = inject(DestroyRef);

  constructor(private membersService: MembersService, private adminService: AdminService, public presenceService: PresenceService) { }

  ngOnInit(): void {
    fromEvent(this.usersSearchInput.nativeElement, 'input').pipe(
      map(() => this.usersSearchInput.nativeElement.value.trim()),
      filter(text => text.length > 2),
      debounceTime(300),
      distinctUntilChanged(),
      takeUntilDestroyed(this.destroyRef)
    ).subscribe(text => {
      this.searchText = text;
      this.pageChanged(1);
    });
  }

  pageChanged(page: number) {
    this.params.pageNumber = page;
    this.search();
  }

  search() {
    this.membersService.searchMembers(this.params, this.searchText).subscribe(response => {
      this.users = response.result;
      this.pagination = response.pagination;
    });
  }

  grantModerator() {
    this.adminService.assignModerator(this.selected).subscribe(() => this.search());
  }

  deleteUser() {
    this.adminService.deleteUser(this.selected).subscribe(() => this.search());
  }
}
