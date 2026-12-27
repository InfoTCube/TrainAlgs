import { HttpClient } from '@angular/common/http';
import { map, Observable } from 'rxjs';
import { ListingParams } from '../models/listingParams';
import { PaginatedResult } from '../models/pagination';

/** Loads one page of a list. The API sends the page numbers in a header. */
export function getPage<T>(http: HttpClient, url: string, params: ListingParams): Observable<PaginatedResult<T[]>> {
  return http.get<T[]>(url, { observe: 'response', params: { ...params } }).pipe(
    map(response => ({ result: response.body, pagination: JSON.parse(response.headers.get('Pagination')) }))
  );
}
