import { Component, EventEmitter, Input, Output } from '@angular/core';

@Component({
    selector: 'app-pager',
    template: `
      <pagination-controls [id]="name" (pageChange)="changed.emit($event)" (pageBoundsCorrection)="changed.emit($event)"
        [maxSize]="7" [autoHide]="true" [responsive]="true" [previousLabel]="'Pagination.Previous' | translate" [nextLabel]="'Pagination.Next' | translate"
        [screenReaderPaginationLabel]="'Pagination.Label' | translate" [screenReaderPageLabel]="'Pagination.Page' | translate"
        [screenReaderCurrentLabel]="'Pagination.Current' | translate">
      </pagination-controls>`,
    standalone: false
})
export class PagerComponent {
  @Input() name: string;
  @Output() changed = new EventEmitter<number>();
}
