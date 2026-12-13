import { Component, OnInit, inject } from '@angular/core';
import { AbstractControl, NonNullableFormBuilder, ValidationErrors, Validators } from '@angular/forms';

import { extractApiError } from '../../api-error';
import { toIsoTimestamp } from '../../date-utils';
import { LibraryApiService } from '../../library-api.service';
import { Book, MostBorrowedBook, ReadingPace, RelatedBook, TopBorrower } from '../../models';
import { positiveInteger, validTimestamp } from '../../form-validators';

function dateRangeValidator(group: AbstractControl): ValidationErrors | null {
  const from = group.get('from')?.value;
  const to = group.get('to')?.value;
  return from && to && Date.parse(from) > Date.parse(to) ? { dateRange: true } : null;
}

@Component({
  selector: 'app-insights-page',
  templateUrl: './insights-page.html',
  standalone: false,
})
export class InsightsPage implements OnInit {
  private readonly api = inject(LibraryApiService);
  private readonly fb = inject(NonNullableFormBuilder);

  books: Book[] = [];
  booksLoading = false;
  booksError = '';

  mostBorrowed: MostBorrowedBook[] = [];
  mostBorrowedLoading = false;
  mostBorrowedError = '';
  mostBorrowedLoaded = false;
  readonly mostBorrowedForm = this.fb.group({
    limit: [10, [Validators.required, positiveInteger]],
  });

  topBorrowers: TopBorrower[] = [];
  topBorrowersLoading = false;
  topBorrowersError = '';
  topBorrowersLoaded = false;
  readonly topBorrowersForm = this.fb.group(
    {
      from: ['', [Validators.required, validTimestamp]],
      to: ['', [Validators.required, validTimestamp]],
      limit: [10, [Validators.required, positiveInteger]],
    },
    { validators: dateRangeValidator },
  );

  readingPace: ReadingPace | null = null;
  readingPaceLoading = false;
  readingPaceError = '';
  readonly readingPaceForm = this.fb.group({
    loanId: [null as number | null, [Validators.required, positiveInteger]],
  });

  relatedBooks: RelatedBook[] = [];
  relatedLoading = false;
  relatedError = '';
  relatedLoaded = false;
  readonly relatedForm = this.fb.group({
    bookId: [null as number | null, [Validators.required, positiveInteger]],
    limit: [10, [Validators.required, positiveInteger]],
  });

  ngOnInit(): void {
    this.loadMostBorrowed();
    this.loadBooks();
  }

  loadBooks(): void {
    this.booksLoading = true;
    this.booksError = '';
    this.api.getBooks().subscribe({
      next: (books) => {
        this.books = books;
        this.booksLoading = false;
      },
      error: (err) => {
        this.booksError = extractApiError(err);
        this.booksLoading = false;
      },
    });
  }

  loadMostBorrowed(): void {
    if (this.mostBorrowedLoading) return;
    if (this.mostBorrowedForm.invalid) {
      this.mostBorrowedForm.markAllAsTouched();
      return;
    }
    this.mostBorrowedLoading = true;
    this.mostBorrowedError = '';
    this.mostBorrowed = [];
    this.mostBorrowedLoaded = false;
    this.api.getMostBorrowedBooks(this.mostBorrowedForm.getRawValue().limit).subscribe({
      next: (result) => {
        this.mostBorrowed = result;
        this.mostBorrowedLoaded = true;
        this.mostBorrowedLoading = false;
      },
      error: (err) => {
        this.mostBorrowedError = extractApiError(err);
        this.mostBorrowedLoading = false;
      },
    });
  }

  loadTopBorrowers(): void {
    if (this.topBorrowersLoading) return;
    if (this.topBorrowersForm.invalid) {
      this.topBorrowersForm.markAllAsTouched();
      return;
    }
    const value = this.topBorrowersForm.getRawValue();
    this.topBorrowersLoading = true;
    this.topBorrowersError = '';
    this.topBorrowers = [];
    this.topBorrowersLoaded = false;
    this.api
      .getTopBorrowers(toIsoTimestamp(value.from), toIsoTimestamp(value.to), value.limit)
      .subscribe({
        next: (result) => {
          this.topBorrowers = result;
          this.topBorrowersLoaded = true;
          this.topBorrowersLoading = false;
        },
        error: (err) => {
          this.topBorrowersError = extractApiError(err);
          this.topBorrowersLoading = false;
        },
      });
  }

  loadReadingPace(): void {
    if (this.readingPaceLoading) return;
    if (this.readingPaceForm.invalid) {
      this.readingPaceForm.markAllAsTouched();
      return;
    }
    this.readingPaceLoading = true;
    this.readingPaceError = '';
    this.readingPace = null;
    this.api.getReadingPace(Number(this.readingPaceForm.getRawValue().loanId)).subscribe({
      next: (result) => {
        this.readingPace = result;
        this.readingPaceLoading = false;
      },
      error: (err) => {
        this.readingPaceError = extractApiError(err);
        this.readingPaceLoading = false;
      },
    });
  }

  loadRelatedBooks(): void {
    if (this.relatedLoading) return;
    if (this.relatedForm.invalid) {
      this.relatedForm.markAllAsTouched();
      return;
    }
    const value = this.relatedForm.getRawValue();
    this.relatedLoading = true;
    this.relatedError = '';
    this.relatedBooks = [];
    this.relatedLoaded = false;
    this.api.getRelatedBooks(Number(value.bookId), value.limit).subscribe({
      next: (result) => {
        this.relatedBooks = result;
        this.relatedLoaded = true;
        this.relatedLoading = false;
      },
      error: (err) => {
        this.relatedError = extractApiError(err);
        this.relatedLoading = false;
      },
    });
  }

  bookTitle(bookId: number): string {
    const book = this.books.find((b) => b.id === bookId);
    return book ? book.title : `Book #${bookId}`;
  }
}
