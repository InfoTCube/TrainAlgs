import { Component, inject } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { Duel } from '../models/duel';
import { AccountService } from '../services/account.service';
import { DuelsService } from '../services/duels.service';
import { FriendsService } from '../services/friends.service';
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
  /** Username, or null for anybody with the link. The list of friends links here with one chosen. */
  friend = inject(ActivatedRoute).snapshot.queryParamMap.get('friend');
  friends$ = inject(FriendsService).friends$;
  errors: string[] = [];
  me = inject(AccountService).currentUser.username;
  recent$ = inject(DuelsService).getRecent();

  constructor(private readonly duelsService: DuelsService, private readonly router: Router) { }

  create() {
    this.duelsService.create(this.minutes, this.tag, this.friend).subscribe({
      next: duel => this.router.navigate(['/duels', duel.code]),
      error: errors => this.errors = errors
    });
  }

  decline(code: string) {
    // The list hears about it from the server
    this.duelsService.cancel(code).subscribe({ error: errors => this.errors = errors });
  }

  rival(duel: Duel) {
    return duel.players.find(player => player.username != this.me)?.username ?? duel.invited;
  }

  /** Translation key */
  result(duel: Duel) {
    if(duel.state != 'Finished') return 'Duels.' + duel.state;
    if(!duel.winner) return 'Duels.Draw';
    return duel.winner == this.me ? 'Duels.Won' : 'Duels.Lost';
  }
}
