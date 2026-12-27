import { Component, EventEmitter, Input, OnChanges, Output } from '@angular/core';
import * as Prism from 'prismjs';

const pairs = { '(': ')', '[': ']', '{': '}', '"': '"', '\'': '\'' };

@Component({
    selector: 'app-code-editor',
    templateUrl: './code-editor.component.html',
    styleUrls: ['./code-editor.component.scss'],
    standalone: false
})
export class CodeEditorComponent implements OnChanges {
  @Input() code = '';
  @Output() codeChange = new EventEmitter<string>();
  @Input() lang = 'cpp';
  @Input() inputId = 'code';
  html = '';
  numbers = '1';
  private leaving = false;

  ngOnChanges(): void {
    this.html = Prism.highlight(this.code, Prism.languages[this.lang], this.lang) + '\n';
    this.numbers = this.code.split('\n').map((_, i) => i + 1).join('\n');
  }

  typed(event: Event) {
    const area = event.target as HTMLTextAreaElement;
    const { inputType, data } = event as InputEvent;
    const closer = inputType == 'insertText' && pairs[data]; // not for pasted text
    if(closer && this.lang != 'markdown') {
      const caret = area.selectionStart;
      // execCommand keeps the browser's undo history. It raises another input event, which saves the text.
      document.execCommand('insertText', false, closer);
      area.setSelectionRange(caret, caret);
    }
    this.code = area.value;
    this.ngOnChanges();
    this.codeChange.emit(this.code);
  }

  /** Typing a bracket or quote that is already there moves past it. */
  skipCloser(event: InputEvent) {
    const area = event.target as HTMLTextAreaElement;
    const caret = area.selectionStart;
    if(this.lang == 'markdown' || caret != area.selectionEnd || !event.data || area.value[caret] != event.data) return;
    if(!Object.values(pairs).includes(event.data)) return;
    event.preventDefault();
    area.setSelectionRange(caret + 1, caret + 1);
  }

  /** Tab indents, but Escape and then Tab leaves the editor, so keyboard users aren't trapped. */
  key(event: KeyboardEvent) {
    if(event.key == 'Tab' && !event.shiftKey && !this.leaving) {
      event.preventDefault();
      document.execCommand('insertText', false, '\t');
    }
    this.leaving = event.key == 'Escape';
  }
}
