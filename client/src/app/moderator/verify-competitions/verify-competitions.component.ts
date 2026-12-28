import { Component, OnInit } from '@angular/core';
import { ListedCompetition } from 'src/app/models/competition';
import { ListingParams } from 'src/app/models/listingParams';
import { Pagination } from 'src/app/models/pagination';
import { ModeratorService } from 'src/app/services/moderator.service';

@Component({
    selector: 'app-verify-competitions',
    templateUrl: './verify-competitions.component.html',
    standalone: false
})
export class VerifyCompetitionsComponent implements OnInit {
  competitions: ListedCompetition[];
  pagination: Pagination;
  params = new ListingParams();

  constructor(private readonly moderatorService: ModeratorService) { }

  ngOnInit(): void {
    this.pageChanged(1);
  }

  pageChanged(page: number) {
    this.params.pageNumber = page;
    this.moderatorService.getCompetitionsToVerify(this.params).subscribe(response => {
      this.competitions = response.result;
      this.pagination = response.pagination;
    });
  }
}
