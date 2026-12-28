import { Component, OnInit } from '@angular/core';
import { LeaderboardRow } from '../models/competition';
import { ListingParams } from '../models/listingParams';
import { Pagination } from '../models/pagination';
import { rankKey } from '../ranks';
import { AccountService } from '../services/account.service';
import { CompetitionsService } from '../services/competitions.service';

@Component({
    selector: 'app-leaderboard',
    templateUrl: './leaderboard.component.html',
    standalone: false
})
export class LeaderboardComponent implements OnInit {
  rows: LeaderboardRow[];
  pagination: Pagination;
  params = new ListingParams();
  rankKey = rankKey;

  constructor(private readonly competitionsService: CompetitionsService, public accountService: AccountService) { }

  ngOnInit(): void {
    this.load();
  }

  load() {
    this.competitionsService.getLeaderboard(this.params).subscribe(response => {
      this.rows = response.result;
      this.pagination = response.pagination;
    });
  }

  pageChanged(page: number) {
    this.params.pageNumber = page;
    this.load();
  }
}
