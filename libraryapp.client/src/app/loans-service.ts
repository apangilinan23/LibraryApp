import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { API_BASE_URL } from './api-base-url';
import { CreateLoanRequest, Loan, ReturnLoanRequest } from './models';

@Injectable({ providedIn: 'root' })
export class LoansService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL);

  borrowBook(request: CreateLoanRequest): Observable<Loan> {
    return this.http.post<Loan>(`${this.baseUrl}/api/loans`, request);
  }

  getLoans(): Observable<Loan[]> {
    return this.http.get<Loan[]>(`${this.baseUrl}/api/loans`);
  }

  returnBook(loanId: number, request: ReturnLoanRequest): Observable<Loan> {
    return this.http.put<Loan>(`${this.baseUrl}/api/loans/${loanId}/return`, request);
  }
}
