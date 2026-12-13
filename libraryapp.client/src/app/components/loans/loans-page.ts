import { Component, OnInit, inject } from '@angular/core';
import { NonNullableFormBuilder, Validators } from '@angular/forms';
import { forkJoin } from 'rxjs';

import { extractApiError } from '../../api-error';
import { toDateTimeLocalValue, toIsoTimestamp } from '../../date-utils';
import { LibraryApiService } from '../../library-api.service';
import { Book, Borrower, Loan } from '../../models';
import { positiveInteger, validTimestamp } from '../../form-validators';

@Component({
  selector: 'app-loans-page',
  templateUrl: './loans-page.html',
  standalone: false,
})
export class LoansPage implements OnInit {
  private readonly api = inject(LibraryApiService);
  private readonly fb = inject(NonNullableFormBuilder);

  books: Book[] = [];
  borrowers: Borrower[] = [];
  loading = false;
  loadError = '';

  borrowing = false;
  borrowError = '';
  createdLoan: Loan | null = null;

  returning = false;
  returnError = '';
  returnedLoan: Loan | null = null;

  readonly borrowForm = this.fb.group({
    bookId: [null as number | null, [Validators.required, positiveInteger]],
    borrowerId: [null as number | null, [Validators.required, positiveInteger]],
    borrowedAt: [toDateTimeLocalValue(new Date()), [Validators.required, validTimestamp]],
  });

  readonly returnForm = this.fb.group({
    loanId: [null as number | null, [Validators.required, positiveInteger]],
    returnedAt: [toDateTimeLocalValue(new Date()), [Validators.required, validTimestamp]],
  });

  ngOnInit(): void {
    this.loadOptions();
  }

  loadOptions(): void {
    this.loading = true;
    this.loadError = '';
    forkJoin({ books: this.api.getBooks(), borrowers: this.api.getBorrowers() }).subscribe({
      next: ({ books, borrowers }) => {
        this.books = books;
        this.borrowers = borrowers;
        this.loading = false;
      },
      error: (err) => {
        this.loadError = extractApiError(err);
        this.loading = false;
      },
    });
  }

  borrow(): void {
    if (this.borrowing || this.returning || this.loading || this.loadError) return;
    if (this.borrowForm.invalid) {
      this.borrowForm.markAllAsTouched();
      return;
    }
    const value = this.borrowForm.getRawValue();
    this.borrowing = true;
    this.borrowError = '';
    this.createdLoan = null;
    this.api
      .borrowBook({
        bookId: Number(value.bookId),
        borrowerId: Number(value.borrowerId),
        borrowedAt: toIsoTimestamp(value.borrowedAt),
      })
      .subscribe({
        next: (loan) => {
          this.createdLoan = loan;
          this.borrowing = false;
          this.borrowForm.reset({
            bookId: null,
            borrowerId: null,
            borrowedAt: toDateTimeLocalValue(new Date()),
          });
          this.loadOptions();
        },
        error: (err) => {
          this.borrowError = extractApiError(err);
          this.borrowing = false;
        },
      });
  }

  returnLoan(): void {
    if (this.returning || this.borrowing) return;
    if (this.returnForm.invalid) {
      this.returnForm.markAllAsTouched();
      return;
    }
    const value = this.returnForm.getRawValue();
    this.returning = true;
    this.returnError = '';
    this.returnedLoan = null;
    this.api
      .returnBook(Number(value.loanId), { returnedAt: toIsoTimestamp(value.returnedAt) })
      .subscribe({
        next: (loan) => {
          this.returnedLoan = loan;
          this.returning = false;
          this.returnForm.reset({
            loanId: null,
            returnedAt: toDateTimeLocalValue(new Date()),
          });
          this.loadOptions();
        },
        error: (err) => {
          this.returnError = extractApiError(err);
          this.returning = false;
        },
      });
  }

  useCreatedLoanId(): void {
    if (this.createdLoan) {
      this.returnForm.controls.loanId.setValue(this.createdLoan.id);
    }
  }

  get availableBookCount(): number {
    return this.books.filter((book) => book.isAvailable).length;
  }

  bookTitle(bookId: number): string {
    const book = this.books.find((b) => b.id === bookId);
    return book ? book.title : `book #${bookId}`;
  }

  isBorrowInvalid(controlName: 'bookId' | 'borrowerId' | 'borrowedAt'): boolean {
    const control = this.borrowForm.controls[controlName];
    return control.invalid && (control.touched || control.dirty);
  }

  isReturnInvalid(controlName: 'loanId' | 'returnedAt'): boolean {
    const control = this.returnForm.controls[controlName];
    return control.invalid && (control.touched || control.dirty);
  }
}
