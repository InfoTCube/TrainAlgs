import { Component, DestroyRef, inject, Input, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router } from '@angular/router';
import { ListedSolution } from 'src/app/models/listedSolutions';
import { ListingParams } from 'src/app/models/listingParams';
import { Pagination } from 'src/app/models/pagination';
import { AccountService } from 'src/app/services/account.service';
import { PresenceService } from 'src/app/services/presence.service';
import { SolutionsService } from 'src/app/services/solutions.service';

@Component({
    selector: 'app-solutions',
    templateUrl: './solutions.component.html',
    styleUrls: ['./solutions.component.scss'],
    standalone: false
})
export class SolutionsComponent implements OnInit {
  solutions: ListedSolution[];
  pagination: Pagination;
  solutionParams: ListingParams;
  @Input() taskTag: string = "";

  private destroyRef = inject(DestroyRef);

  constructor(private solutionsService: SolutionsService, private presenceService: PresenceService, private router: Router) {
    this.solutionParams = this.solutionsService.getSolutionParams();
  }

  ngOnInit(): void {
    this.load();
    this.presenceService.solutionJudged$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.load());
  }

  load() {
    if(this.taskTag == "")
      this.loadAllSolutions();
    else
      this.loadSolutionsForTask();
  }

  async loadAllSolutions() {
    this.solutionsService.getSolutionsForCurrentUser(this.solutionParams).subscribe(response => {
      this.pagination = response.pagination;
      this.solutions = response.result;
    });
  }

  async loadSolutionsForTask() {
    this.solutionsService.getSolutionsForCurrentUserAndTask(this.solutionParams, this.taskTag).subscribe(response => {
      this.solutions = response.result;
      this.pagination = response.pagination;
    })
  }

  solutionPage(id: number) {
    this.router.navigateByUrl('/solutions/' + id);
  }

  pageChanged(event: any) {
    this.solutionParams.pageNumber = event;
    this.solutionsService.setSolutionParams(this.solutionParams);
    this.load();
  }

}
