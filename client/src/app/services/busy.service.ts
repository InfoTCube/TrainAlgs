import { computed, Injectable, signal } from '@angular/core';

@Injectable({
  providedIn: 'root'
})
export class BusyService {
  private readonly requests = signal(0);
  loading = computed(() => this.requests() > 0);

  busy() {
    this.requests.update(count => count + 1);
  }

  idle() {
    this.requests.update(count => Math.max(0, count - 1));
  }
}
