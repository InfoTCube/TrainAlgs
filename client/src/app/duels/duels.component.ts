import { Component, inject } from '@angular/core';
import { Router } from '@angular/router';
import { Duel } from '../models/duel';
import { AccountService } from '../services/account.service';
import { DuelsService } from '../services/duels.service';
import { allTags } from '../tags';

/** Starts a duel and lists the recent ones. */
@Component({
    selector: 'app-duels',
    templateUrl: './duels.component.html',
    standalone: false
})
export class DuelsComponent {
  tags = allTags;
  minutes = 30;
  tag: string | null = null;
  errors: string[] = [];
  me = inject(AccountService).currentUser.username;
  recent$ = inject(DuelsService).getRecent();

  constructor(private readonly duelsService: DuelsService, private readonly router: Router) { }

  create() {
    this.duelsService.create(this.minutes, this.tag).subscribe({
      next: duel => this.router.navigate(['/duels', duel.code]),
      error: errors => this.errors = errors
    });
  }

  rival(duel: Duel) {
    return duel.players.find(player => player.username != this.me)?.username;
  }

  /** Translation key */
  result(duel: Duel) {
    if(duel.state != 'Finished') return 'Duels.' + duel.state;
    if(!duel.winner) return 'Duels.Draw';
    return duel.winner == this.me ? 'Duels.Won' : 'Duels.Lost';
  }
}
