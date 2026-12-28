import { Component, OnInit } from '@angular/core';
import { ListedCompetition, statusOf } from 'src/app/models/competition';
import { AccountService } from 'src/app/services/account.service';
import { ListingParams } from 'src/app/models/listingParams';
import { Pagination } from 'src/app/models/pagination';
import { CompetitionsService } from 'src/app/services/competitions.service';

@Component({
    selector: 'app-competitions',
    templateUrl: './competitions.component.html',
    standalone: false
})
export class CompetitionsComponent implements OnInit {
  comps: ListedCompetition[];
  pagination: Pagination;
  params = new ListingParams();
  status = statusOf;

  constructor(private readonly competitionsService: CompetitionsService, public accountService: AccountService) { }

  ngOnInit(): void {
    this.load();
  }

  load() {
    this.competitionsService.getCompetitions(this.params).subscribe(response => {
      this.comps = response.result;
      this.pagination = response.pagination;
    });
  }

  pageChanged(page: number) {
    this.params.pageNumber = page;
    this.load();
  }
}
