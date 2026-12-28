import { DestroyRef, Directive, inject, Input, OnInit, TemplateRef, ViewContainerRef } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AccountService } from '../services/account.service';

@Directive({
    selector: '[appHasRole]',
    standalone: false
})
export class HasRoleDirective implements OnInit {
  @Input() appHasRole: string[];
  private readonly destroyRef = inject(DestroyRef);

  constructor(private readonly viewContainerRef: ViewContainerRef, private readonly templateRef: TemplateRef<any>, private readonly accountService: AccountService) {}

  // Follows sign in and sign out, so the menu is right without reloading the page.
  ngOnInit(): void {
    this.accountService.currentUser$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(user => {
      this.viewContainerRef.clear();
      if(user?.roles?.some(role => this.appHasRole.includes(role))) this.viewContainerRef.createEmbeddedView(this.templateRef);
    });
  }
}
