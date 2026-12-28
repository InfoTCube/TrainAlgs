import { Component, Input } from '@angular/core';
import { statusKey, verdictTone } from 'src/app/tone';

export interface Stop {
  label: string;
  status: string;
}

/** One submission drawn as a railway line: every test is a stop, coloured by its verdict. */
@Component({
    selector: 'app-test-line',
    template: `
      <ol [class.run]="animated">
        @for (stop of stops; track stop.label; let i = $index) {
          <li [class]="tone(stop.status)" [style.--i]="i">
            <span class="stop"></span>{{ stop.label }}<span class="status">{{ key(stop.status) | translate }}</span>
          </li>
        }
      </ol>`,
    styleUrls: ['./test-line.component.scss'],
    standalone: false
})
export class TestLineComponent {
  @Input() stops: Stop[] = [];
  /** Lights the stops up one after another, once. */
  @Input() animated = false;
  tone = verdictTone;
  key = statusKey;
}
