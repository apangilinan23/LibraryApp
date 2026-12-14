import { Component, OnInit, inject } from '@angular/core';
import {
  AbstractControl,
  NonNullableFormBuilder,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { forkJoin } from 'rxjs';

import { extractApiError } from '../../api-error';
import { BooksService } from '../../books-service';
import { BorrowerService } from '../../borrower-service';
import { toDateTimeLocalValue, toIsoTimestamp } from '../../date-utils';
import { LoansService } from '../../loans-service';
import { Book, Borrower, Loan } from '../../models';
import { positiveInteger, validTimestamp } from '../../form-validators';

@Component({
  selector: 'app-loans-page',
  templateUrl: './loans-page.html',
  standalone: false,
})
export class LoansPage implements OnInit {
  private readonly booksService = inject(BooksService);
  private readonly borrowerService = inject(BorrowerService);
  private readonly loansService = inject(LoansService);
  private readonly fb = inject(NonNullableFormBuilder);

  books: Book[] = [];
  borrowers: Borrower[] = [];
  loans: Loan[] = [];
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
    borrowedAt: [toDateTimeLocalValue(new Date()).slice(0, 10), [Validators.required, validTimestamp]],
  });

  readonly returnForm = this.fb.group({
    bookId: [null as number | null, [Validators.required, positiveInteger]],
    returnedAt: [toDateTimeLocalValue(new Date()).slice(0, 10), [Validators.required, validTimestamp]],
  }, {
    validators: (group: AbstractControl) => this.validateReturnDate(group),
  });

  ngOnInit(): void {
    this.loadOptions();
  }

  loadOptions(): void {
    this.loading = true;
    this.loadError = '';
    forkJoin({
      books: this.booksService.getBooks(),
      borrowers: this.borrowerService.getBorrowers(),
      loans: this.loansService.getLoans(),
    }).subscribe({
      next: ({ books, borrowers, loans }) => {
        this.books = books;
        this.borrowers = borrowers;
        this.loans = loans;
        this.returnForm.updateValueAndValidity();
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
    this.loansService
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
            borrowedAt: toDateTimeLocalValue(new Date()).slice(0, 10),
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
    if (this.returning || this.borrowing || this.loading || this.loadError) return;
    if (this.returnForm.invalid) {
      this.returnForm.markAllAsTouched();
      return;
    }
    const value = this.returnForm.getRawValue();
    const loan = this.loans.find(
      (item) => item.bookId === value.bookId && item.returnedAt === null,
    );
    if (!loan) {
      this.returnError = 'This book no longer has an active loan. Refresh the list and try again.';
      this.loadOptions();
      return;
    }

    this.returning = true;
    this.returnError = '';
    this.returnedLoan = null;
    this.loansService
      .returnBook(loan.id, { returnedAt: toIsoTimestamp(value.returnedAt) })
      .subscribe({
        next: (loan) => {
          this.returnedLoan = loan;
          this.returning = false;
          this.returnForm.reset({
            bookId: null,
            returnedAt: toDateTimeLocalValue(new Date()).slice(0, 10),
          });
          this.loadOptions();
        },
        error: (err) => {
          this.returnError = extractApiError(err);
          this.returning = false;
        },
      });
  }

  get activeLoanBooks(): Book[] {
    const activeBookIds = new Set(
      this.loans.filter((loan) => loan.returnedAt === null).map((loan) => loan.bookId),
    );
    return this.books.filter((book) => activeBookIds.has(book.id));
  }

  get availableBookCount(): number {
    return this.books.filter((book) => book.isAvailable).length;
  }

  bookTitle(bookId: number): string {
    const book = this.books.find((b) => b.id === bookId);
    return book ? book.title : `book #${bookId}`;
  }

  borrowerName(borrowerId: number): string {
    const borrower = this.borrowers.find((item) => item.id === borrowerId);
    return borrower ? borrower.name : `borrower #${borrowerId}`;
  }

  isBorrowInvalid(controlName: 'bookId' | 'borrowerId' | 'borrowedAt'): boolean {
    const control = this.borrowForm.controls[controlName];
    return control.invalid && (control.touched || control.dirty);
  }

  isReturnInvalid(controlName: 'bookId' | 'returnedAt'): boolean {
    const control = this.returnForm.controls[controlName];
    return control.invalid && (control.touched || control.dirty);
  }

  private validateReturnDate(group: AbstractControl): ValidationErrors | null {
    const bookId: unknown = group.get('bookId')?.value;
    const returnedAt: unknown = group.get('returnedAt')?.value;
    if (typeof bookId !== 'number' || typeof returnedAt !== 'string') return null;

    const loan = this.loans.find((item) => item.bookId === bookId && item.returnedAt === null);
    if (!loan) return null;

    const borrowedTime = Date.parse(loan.borrowedAt);
    const returnedTime = Date.parse(returnedAt.length === 10 ? `${returnedAt}T00:00:00` : returnedAt);
    if (!Number.isFinite(borrowedTime) || !Number.isFinite(returnedTime)) return null;

    return returnedTime > borrowedTime ? null : { returnNotAfterBorrowedAt: true };
  }
}
