import { Component, DestroyRef, inject, Input, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { languageById } from 'src/app/languages';
import { ListedSolution } from 'src/app/models/listedSolutions';
import { ListingParams } from 'src/app/models/listingParams';
import { Pagination } from 'src/app/models/pagination';
import { PresenceService } from 'src/app/services/presence.service';
import { SolutionsService } from 'src/app/services/solutions.service';
import { pointsTone, statusKey } from 'src/app/tone';

@Component({
    selector: 'app-solutions',
    templateUrl: './solutions.component.html',
    standalone: false
})
export class SolutionsComponent implements OnInit {
  /** Only solutions of this task. Empty: all of the user's solutions, as a page of its own. */
  @Input() taskTag = '';
  solutions: ListedSolution[];
  pagination: Pagination;
  params = new ListingParams();
  tone = pointsTone;
  statusKey = statusKey;
  languageById = languageById;
  private readonly destroyRef = inject(DestroyRef);

  constructor(private readonly solutionsService: SolutionsService, private readonly presenceService: PresenceService) { }

  ngOnInit(): void {
    this.load();
    this.presenceService.solutionJudged$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.load());
  }

  load() {
    const page = this.taskTag
      ? this.solutionsService.getSolutionsForCurrentUserAndTask(this.params, this.taskTag)
      : this.solutionsService.getSolutionsForCurrentUser(this.params);
    page.subscribe(response => {
      this.solutions = response.result;
      this.pagination = response.pagination;
    });
  }

  pageChanged(page: number) {
    this.params.pageNumber = page;
    this.load();
  }
}
