import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { environment } from 'src/environments/environment';
import { Duel } from '../models/duel';

@Injectable({
  providedIn: 'root'
})
export class DuelsService {
  private readonly baseUrl = environment.apiUrl + 'duels';

  constructor(private readonly http: HttpClient) { }

  getRecent() {
    return this.http.get<Duel[]>(this.baseUrl);
  }

  getDuel(code: string) {
    return this.http.get<Duel>(this.baseUrl + '/' + encodeURIComponent(code));
  }

  /** Anybody with the link can join when there is no friend */
  create(minutes: number, tag: string | null, friend: string | null) {
    return this.http.post<{ code: string }>(this.baseUrl, { minutes, tag, friend });
  }

  join(code: string) {
    return this.http.post(this.baseUrl + '/' + encodeURIComponent(code) + '/join', {});
  }

  /** Takes the invitation back, or declines it */
  cancel(code: string) {
    return this.http.delete(this.baseUrl + '/' + encodeURIComponent(code));
  }
}
