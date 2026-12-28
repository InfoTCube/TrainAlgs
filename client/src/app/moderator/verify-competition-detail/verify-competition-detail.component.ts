import { Component, inject, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { Competition } from 'src/app/models/competition';
import { ModeratorService } from 'src/app/services/moderator.service';

@Component({
    selector: 'app-verify-competition-detail',
    templateUrl: './verify-competition-detail.component.html',
    standalone: false
})
export class VerifyCompetitionDetailComponent implements OnInit {
  competition: Competition;
  errors: string[] = [];
  private id = Number(inject(ActivatedRoute).snapshot.paramMap.get('id'));

  constructor(private moderatorService: ModeratorService, private router: Router) { }

  ngOnInit(): void {
    this.moderatorService.getCompetitionToVerify(this.id).subscribe(competition => this.competition = competition);
  }

  verify() {
    this.moderatorService.verifyCompetition(this.id).subscribe({
      next: () => this.router.navigateByUrl('/moderator/verify-competitions'),
      error: errors => this.errors = errors
    });
  }
}
