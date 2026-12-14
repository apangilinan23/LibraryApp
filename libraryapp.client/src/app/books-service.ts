import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { API_BASE_URL } from './api-base-url';
import { Book, CreateBookRequest } from './models';

@Injectable({ providedIn: 'root' })
export class BooksService {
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
}
