import { Component, inject, OnInit } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { Competition } from 'src/app/models/competition';
import { ModeratorService } from 'src/app/services/moderator.service';

@Component({
    selector: 'app-verify-competition-detail',
    templateUrl: './verify-competition-detail.component.html',
    standalone: false
})
export class VerifyCompetitionDetailComponent implements OnInit {
  competition: Competition;
  private readonly id = Number(inject(ActivatedRoute).snapshot.paramMap.get('id'));

  constructor(private readonly moderatorService: ModeratorService) { }

  ngOnInit(): void {
    this.moderatorService.getCompetitionToVerify(this.id).subscribe(competition => this.competition = competition);
  }
}
