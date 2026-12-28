import { Component, DestroyRef, inject, OnInit } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';
import { Language, languageById } from 'src/app/languages';
import { Solution } from 'src/app/models/solution';
import { TestGroupSolution } from 'src/app/models/testGroupSolution';
import { Stop } from 'src/app/modules/test-line/test-line.component';
import { PresenceService } from 'src/app/services/presence.service';
import { SolutionsService } from 'src/app/services/solutions.service';
import { pointsTone, statusKey, verdictTone } from 'src/app/tone';

@Component({
    selector: 'app-solution-detail',
    templateUrl: './solution-detail.component.html',
    standalone: false
})
export class SolutionDetailComponent implements OnInit {
  solution: Solution;
  stops: Stop[] = [];
  reports: { title: string, scored: boolean, groups: TestGroupSolution[] }[] = [];
  /** The result came in while the page was open */
  live = false;
  language: Language;
  fileUrl = '';
  tone = pointsTone;
  statusKey = statusKey;
  verdict = verdictTone;
  private readonly route = inject(ActivatedRoute);
  private readonly id = Number(this.route.snapshot.paramMap.get('id'));
  private readonly destroyRef = inject(DestroyRef);

  constructor(private readonly solutionsService: SolutionsService, private readonly presenceService: PresenceService) { }

  ngOnInit(): void {
    this.getSolution();
    this.presenceService.solutionJudged$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(id => {
      if(id !== this.id) return;
      this.live = true;
      this.getSolution();
    });
    this.destroyRef.onDestroy(() => URL.revokeObjectURL(this.fileUrl));
  }

  getSolution() {
    this.solutionsService.getSolution(this.id).subscribe(solution => {
      const groups = solution.testGroups;
      this.solution = solution;
      this.language = languageById(solution.language);
      this.stops = groups.flatMap(group => group.tests.map(test => ({ label: `${group.number}.${test.number}`, status: test.status })));
      this.reports = [
        { title: 'Solutions.SolutionDetail.FinalTestingReport', scored: true, groups: groups.filter(group => group.number != 0) },
        { title: 'Solutions.SolutionDetail.InitialTestingReport', scored: false, groups: groups.filter(group => group.number == 0) }
      ].filter(report => report.groups.length);

      URL.revokeObjectURL(this.fileUrl);
      this.fileUrl = URL.createObjectURL(new Blob([solution.code]));
    });
  }
}
