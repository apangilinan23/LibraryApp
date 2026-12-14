import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { API_BASE_URL } from './api-base-url';
import { MostBorrowedBook, ReadingPace, RelatedBook, TopBorrower } from './models';

@Injectable({ providedIn: 'root' })
export class InsightsService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL);

  getMostBorrowedBooks(limit: number): Observable<MostBorrowedBook[]> {
    const params = new HttpParams().set('limit', limit);
    return this.http.get<MostBorrowedBook[]>(`${this.baseUrl}/api/insights/most-borrowed-books`, {
      params,
    });
  }

  getTopBorrowers(from: string, to: string, limit: number): Observable<TopBorrower[]> {
    const params = new HttpParams().set('from', from).set('to', to).set('limit', limit);
    return this.http.get<TopBorrower[]>(`${this.baseUrl}/api/insights/top-borrowers`, { params });
  }

  getReadingPace(loanId: number): Observable<ReadingPace> {
    return this.http.get<ReadingPace>(`${this.baseUrl}/api/insights/loans/${loanId}/reading-pace`);
  }

  getRelatedBooks(bookId: number, limit: number): Observable<RelatedBook[]> {
    const params = new HttpParams().set('limit', limit);
    return this.http.get<RelatedBook[]>(`${this.baseUrl}/api/insights/books/${bookId}/related`, {
      params,
    });
  }
}
