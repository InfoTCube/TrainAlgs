import { Component, Input, OnChanges } from '@angular/core';
import * as Prism from 'prismjs';

@Component({
    selector: 'app-code-viewer',
    templateUrl: './code-viewer.component.html',
    standalone: false
})
export class CodeViewerComponent implements OnChanges {
  @Input() code = '';
  @Input() language = 'cpp';
  html = '';

  ngOnChanges(): void {
    this.html = Prism.highlight(this.code ?? '', Prism.languages[this.language], this.language);
  }
}
