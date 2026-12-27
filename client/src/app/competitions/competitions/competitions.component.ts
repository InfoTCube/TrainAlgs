import { Component, OnInit } from '@angular/core';
import { ListedCompetitions } from 'src/app/models/listedCompetitions';
import { ListingParams } from 'src/app/models/listingParams';
import { Pagination } from 'src/app/models/pagination';
import { CompetitionsService } from 'src/app/services/competitions.service';

@Component({
    selector: 'app-competitions',
    templateUrl: './competitions.component.html',
    standalone: false
})
export class CompetitionsComponent implements OnInit {
  comps: ListedCompetitions[];
  pagination: Pagination;
  params = new ListingParams();

  constructor(private competitionsService: CompetitionsService) { }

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

  status(comp: ListedCompetitions): 'Active' | 'Past' | 'Future' {
    const now = Date.now();
    if(now < Date.parse(comp.startDate.toString())) return 'Future';
    return now > Date.parse(comp.endDate.toString()) ? 'Past' : 'Active';
  }
}
