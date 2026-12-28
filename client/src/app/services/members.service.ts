import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { environment } from 'src/environments/environment';
import { ListingParams } from '../models/listingParams';
import { Member } from '../models/member';
import { SearchedMember } from '../models/searchedMember';
import { getPage } from './page';

@Injectable({
  providedIn: 'root'
})
export class MembersService {
  private readonly baseUrl = environment.apiUrl + 'users';

  constructor(private readonly http: HttpClient) { }

  getMember(username: string) {
    return this.http.get<Member>(this.baseUrl + '/' + username);
  }

  updateMember(profile: { description: string, country: string }) {
    return this.http.put(this.baseUrl, profile);
  }

  searchMembers(params: ListingParams, searchText: string) {
    return getPage<SearchedMember>(this.http, this.baseUrl + '/search/' + encodeURIComponent(searchText), params);
  }
}
