import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { API_BASE_URL } from './api-base-url';
import {
  Book,
  Borrower,
  CreateBookRequest,
  CreateBorrowerRequest,
  CreateLoanRequest,
  Loan,
  MostBorrowedBook,
  ReadingPace,
  RelatedBook,
  ReturnLoanRequest,
  TopBorrower,
} from './models';

@Injectable({ providedIn: 'root' })
export class LibraryApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL);

  getBooks(): Observable<Book[]> {
    return this.http.get<Book[]>(`${this.baseUrl}/api/books`);
  }

  addBook(request: CreateBookRequest): Observable<Book> {
    return this.http.post<Book>(`${this.baseUrl}/api/books`, request);
  }

  updateBook(id: number, request: CreateBookRequest): Observable<Book> {
    return this.http.put<Book>(`${this.baseUrl}/api/books/${id}`, request);
  }

  deleteBook(id: number): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/api/books/${id}`);
  }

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

  borrowBook(request: CreateLoanRequest): Observable<Loan> {
    return this.http.post<Loan>(`${this.baseUrl}/api/loans`, request);
  }

  getLoans(): Observable<Loan[]> {
    return this.http.get<Loan[]>(`${this.baseUrl}/api/loans`);
  }

  returnBook(loanId: number, request: ReturnLoanRequest): Observable<Loan> {
    return this.http.put<Loan>(`${this.baseUrl}/api/loans/${loanId}/return`, request);
  }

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
