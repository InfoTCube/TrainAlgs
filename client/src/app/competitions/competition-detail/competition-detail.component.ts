import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';
import { interval } from 'rxjs';
import { Competition, CompetitionStatus, countdown, RankingRow, statusOf } from 'src/app/models/competition';
import { AccountService } from 'src/app/services/account.service';
import { CompetitionsService } from 'src/app/services/competitions.service';
import { pointsTone } from 'src/app/tone';

@Component({
    selector: 'app-competition-detail',
    templateUrl: './competition-detail.component.html',
    standalone: false
})
export class CompetitionDetailComponent implements OnInit {
  competition: Competition;
  ranking: RankingRow[];
  status: CompetitionStatus;
  remaining = '';
  errors: string[] = [];
  tone = pointsTone;
  private readonly id = Number(inject(ActivatedRoute).snapshot.paramMap.get('id'));
  private readonly destroyRef = inject(DestroyRef);

  constructor(private readonly competitionsService: CompetitionsService, public accountService: AccountService) { }

  ngOnInit(): void {
    this.load();
    interval(1000).pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => this.tick());
  }

  join() {
    this.competitionsService.join(this.id).subscribe({
      next: () => this.load(),
      error: errors => this.errors = errors
    });
  }

  private load() {
    this.competitionsService.getCompetition(this.id).subscribe(competition => {
      this.competition = competition;
      this.status = statusOf(competition);
      this.tick();
      if(this.status == 'Past') this.competitionsService.getRanking(this.id).subscribe(ranking => this.ranking = ranking);
    });
  }

  private tick() {
    if(!this.competition || this.status == 'Past') return;
    const next = this.status == 'Future' ? this.competition.startDate : this.competition.endDate;
    this.remaining = countdown(Date.parse(next) - Date.now());
    // The tasks or the ranking have just appeared
    if(statusOf(this.competition) != this.status) this.load();
  }
}
