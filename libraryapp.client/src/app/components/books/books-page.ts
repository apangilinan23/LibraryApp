import { Component, OnInit, inject } from '@angular/core';
import { NonNullableFormBuilder, Validators } from '@angular/forms';

import { extractApiError } from '../../api-error';
import { LibraryApiService } from '../../library-api.service';
import { Book } from '../../models';
import { nonBlank, positiveInteger } from '../../form-validators';

@Component({
  selector: 'app-books-page',
  templateUrl: './books-page.html',
  standalone: false,
})
export class BooksPage implements OnInit {
  private readonly api = inject(LibraryApiService);
  private readonly fb = inject(NonNullableFormBuilder);

  books: Book[] = [];
  loading = false;
  loadError = '';

  submitting = false;
  submitError = '';
  submitSuccess = '';

  readonly form = this.fb.group({
    title: ['', [Validators.required, nonBlank]],
    author: ['', [Validators.required, nonBlank]],
    pageCount: [null as number | null, [Validators.required, positiveInteger]],
  });

  ngOnInit(): void {
    this.loadBooks();
  }

  loadBooks(): void {
    this.loading = true;
    this.loadError = '';
    this.api.getBooks().subscribe({
      next: (books) => {
        this.books = books;
        this.loading = false;
      },
      error: (err) => {
        this.loadError = extractApiError(err);
        this.loading = false;
      },
    });
  }

  addBook(): void {
    if (this.submitting) return;
    const value = this.form.getRawValue();
    if (this.form.invalid || value.pageCount === null) {
      this.form.markAllAsTouched();
      return;
    }
    this.submitting = true;
    this.submitError = '';
    this.submitSuccess = '';
    this.api
      .addBook({
        title: value.title.trim(),
        author: value.author.trim(),
        pageCount: value.pageCount,
      })
      .subscribe({
        next: (book) => {
          this.submitSuccess = `Added "${book.title}" by ${book.author}.`;
          this.submitting = false;
          this.form.reset();
          this.loadBooks();
        },
        error: (err) => {
          this.submitError = extractApiError(err);
          this.submitting = false;
        },
      });
  }

  isInvalid(controlName: 'title' | 'author' | 'pageCount'): boolean {
    const control = this.form.controls[controlName];
    return control.invalid && (control.touched || control.dirty);
  }
}
