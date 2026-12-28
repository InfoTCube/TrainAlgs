import { Component, Input } from '@angular/core';
import { Router } from '@angular/router';
import { Observable } from 'rxjs';
import { ModeratorService, ReviewKind } from 'src/app/services/moderator.service';

/** What a moderator can do with a task or a competition: verify it, send it back or edit it. */
@Component({
    selector: 'app-review',
    templateUrl: './review.component.html',
    standalone: false
})
export class ReviewComponent {
  @Input({ required: true }) kind: ReviewKind;
  @Input({ required: true }) id: string | number;
  /** Translation key: what verifying does */
  @Input({ required: true }) about: string;
  comment = '';
  errors: string[] = [];

  constructor(public moderatorService: ModeratorService, private readonly router: Router) { }

  finish(request: Observable<unknown>) {
    request.subscribe({
      next: () => this.router.navigateByUrl('/moderator/verify-' + this.kind),
      error: errors => this.errors = errors
    });
  }
}
