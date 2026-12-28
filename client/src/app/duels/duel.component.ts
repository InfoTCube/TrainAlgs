import { Component, DestroyRef, inject, Input, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router } from '@angular/router';
import { filter, interval } from 'rxjs';
import { countdown } from '../models/competition';
import { Duel } from '../models/duel';
import { AccountService } from '../services/account.service';
import { DuelsService } from '../services/duels.service';
import { PresenceService } from '../services/presence.service';

/** One duel: the invitation, then both trains on the line of tests. A page of its own, or a strip above the task. */
@Component({
    selector: 'app-duel',
    templateUrl: './duel.component.html',
    styleUrls: ['./duel.component.scss'],
    standalone: false
})
export class DuelComponent implements OnInit {
  /** Without it the code comes from the address and the duel is a page of its own */
  @Input() code = '';
  strip = true;
  duel: Duel;
  remaining = '';
  errors: string[] = [];
  copied = false;
  link: string;
  me = inject(AccountService).currentUser.username;
  private readonly pageCode = inject(ActivatedRoute).snapshot.paramMap.get('code');
  private readonly destroyRef = inject(DestroyRef);

  constructor(private readonly duelsService: DuelsService, private readonly presenceService: PresenceService, private readonly router: Router) { }

  ngOnInit(): void {
    if(!this.code) {
      this.code = this.pageCode;
      this.strip = false;
    }
    this.link = location.origin + '/duels/' + this.code;
    this.load();
    this.presenceService.duelChanged$.pipe(filter(code => code == this.code), takeUntilDestroyed(this.destroyRef)).subscribe(() => this.load());
    interval(1000).pipe(takeUntilDestroyed(this.destroyRef)).subscribe(second => this.tick(second));
  }

  join() {
    this.duelsService.join(this.code).subscribe({
      next: () => this.load(),
      error: errors => this.errors = errors
    });
  }

  cancel() {
    this.duelsService.cancel(this.code).subscribe({
      next: () => this.router.navigateByUrl('/duels'),
      error: errors => this.errors = errors
    });
  }

  async copy(input: HTMLInputElement) {
    input.select();
    // Browsers give the clipboard only to HTTPS pages. Elsewhere the link stays selected, ready for Ctrl+C.
    await navigator.clipboard?.writeText(this.link).then(() => this.copied = true, () => {});
  }

  private load() {
    this.duelsService.getDuel(this.code).subscribe({
      next: duel => {
        this.duel = duel;
        this.tick(0);
      },
      error: errors => {
        this.errors = errors;
        if(this.duel?.state == 'Waiting') this.duel = undefined; // declined or taken back
      }
    });
  }

  private tick(second: number) {
    if(this.duel?.state != 'Running') return;
    const left = Date.parse(this.duel.endDate) - Date.now();
    this.remaining = countdown(left);
    // Nobody announces the end of the time, and the last solutions may still be with the judge
    if(left <= 0 && second % 3 == 2) this.load();
  }
}
