import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, Validators } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { switchMap } from 'rxjs';
import { Member } from 'src/app/models/member';
import { AccountService } from 'src/app/services/account.service';
import { MembersService } from 'src/app/services/members.service';
import { PresenceService } from 'src/app/services/presence.service';
import { calendarFor, CalendarWeek, monthLabel } from './calendar';
import { countries } from './country-data-store';
import { theme } from './theme';

@Component({
    selector: 'app-member-detail',
    templateUrl: './member-detail.component.html',
    styleUrls: ['./member-detail.component.scss'],
    standalone: false
})
export class MemberDetailComponent implements OnInit {
  member: Member;
  calendar: CalendarWeek[] = [];
  heatmapMax = 1;
  years: string[] = [];
  countries = countries;
  colorScheme: any = theme;
  monthLabel = monthLabel;
  editProfileForm: FormGroup | null = null;
  errors: string[] = [];
  private readonly destroyRef = inject(DestroyRef);

  constructor(private readonly membersService: MembersService, private readonly route: ActivatedRoute,
      public accountService: AccountService, public presenceService: PresenceService) { }

  ngOnInit() {
    // The page stays when the address changes from one member to another
    this.route.paramMap.pipe(
      switchMap(params => this.membersService.getMember(params.get('username'))),
      takeUntilDestroyed(this.destroyRef)
    ).subscribe(member => {
      this.member = member;
      this.editProfileForm = null;
      this.years = [...new Set(member.graphChart.solutions.map(day => day.item1.slice(-4)))];
      this.showYear('');
    });
  }

  /** Empty means the last 52 weeks */
  showYear(year: string) {
    this.calendar = calendarFor(this.member.graphChart.solutions, Number(year) || null);
    this.heatmapMax = Math.max(1, ...this.calendar.flatMap(week => week.series.map(day => day.value)));
  }

  tooltip(cell): string {
    return `<span class="tooltip-label">${cell.cell.date.toLocaleDateString()}</span><span class="tooltip-val">${cell.data}</span>`;
  }

  toggleEditing() {
    this.errors = [];
    this.editProfileForm = this.editProfileForm ? null : new FormGroup({
      description: new FormControl(this.member.description ?? '', [Validators.required, Validators.maxLength(500)]),
      country: new FormControl(this.member.country ?? '', Validators.required)
    });
  }

  editProfile() {
    const profile = this.editProfileForm.value;
    this.membersService.updateMember(profile).subscribe({
      next: () => {
        Object.assign(this.member, profile);
        this.editProfileForm = null;
      },
      error: errors => this.errors = errors
    });
  }
}
