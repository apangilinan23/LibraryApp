import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { API_BASE_URL } from './api-base-url';
import { Borrower, CreateBorrowerRequest } from './models';

@Injectable({ providedIn: 'root' })
export class BorrowerService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL);

  getBorrowers(): Observable<Borrower[]> {
    return this.http.get<Borrower[]>(`${this.baseUrl}/api/borrowers`);
  }

  addBorrower(request: CreateBorrowerRequest): Observable<Borrower> {
    return this.http.post<Borrower>(`${this.baseUrl}/api/borrowers`, request);
  }

  updateBorrower(id: number, request: CreateBorrowerRequest): Observable<Borrower> {
    return this.http.put<Borrower>(`${this.baseUrl}/api/borrowers/${id}`, request);
  }

  deleteBorrower(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/api/borrowers/${id}`);
  }
}
