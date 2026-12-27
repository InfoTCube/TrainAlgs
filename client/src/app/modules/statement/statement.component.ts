import { Component, Input } from '@angular/core';
import { Test } from 'src/app/models/test';

/** Problem statement with its example tests: the same on the task page, in the preview and for moderators. */
@Component({
    selector: 'app-statement',
    templateUrl: './statement.component.html',
    standalone: false
})
export class StatementComponent {
  @Input() content = '';
  @Input() tests: Test[] = [];
}
