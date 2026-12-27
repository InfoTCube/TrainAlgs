import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { environment } from 'src/environments/environment';
import { ListedCompetitions } from '../models/listedCompetitions';
import { ListingParams } from '../models/listingParams';
import { getPage } from './page';

@Injectable({
  providedIn: 'root'
})
export class CompetitionsService {
  private baseUrl = environment.apiUrl + 'competitions';

  constructor(private http: HttpClient) { }

  getCompetitions(params: ListingParams) {
    return getPage<ListedCompetitions>(this.http, this.baseUrl, params);
  }
}
