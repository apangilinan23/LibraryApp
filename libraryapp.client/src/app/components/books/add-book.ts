import { Component, EventEmitter, Output, inject } from '@angular/core';
import { NonNullableFormBuilder, Validators } from '@angular/forms';

import { extractApiError } from '../../api-error';
import { LibraryApiService } from '../../library-api.service';
import { Book } from '../../models';
import { nonBlank, positiveInteger } from '../../form-validators';

@Component({
  selector: 'app-add-book',
  templateUrl: './add-book.html',
  standalone: false,
})
export class AddBookComponent {
  private readonly api = inject(LibraryApiService);
  private readonly fb = inject(NonNullableFormBuilder);

  @Output() added = new EventEmitter<Book>();
  @Output() cancelled = new EventEmitter<void>();
  @Output() busyChange = new EventEmitter<boolean>();

  submitting = false;
  submitError = '';

  readonly form = this.fb.group({
    title: ['', [Validators.required, nonBlank]],
    author: ['', [Validators.required, nonBlank]],
    pageCount: [null as number | null, [Validators.required, positiveInteger]],
  });

  addBook(): void {
    if (this.submitting) return;
    const value = this.form.getRawValue();
    if (this.form.invalid || value.pageCount === null) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting = true;
    this.busyChange.emit(true);
    this.submitError = '';
    this.api
      .addBook({
        title: value.title.trim(),
        author: value.author.trim(),
        pageCount: value.pageCount,
      })
      .subscribe({
        next: (book) => {
          this.submitting = false;
          this.busyChange.emit(false);
          this.form.reset();
          this.added.emit(book);
        },
        error: (err) => {
          this.submitting = false;
          this.busyChange.emit(false);
          this.submitError = extractApiError(err);
        },
      });
  }

  isInvalid(controlName: 'title' | 'author' | 'pageCount'): boolean {
    const control = this.form.controls[controlName];
    return control.invalid && (control.touched || control.dirty);
  }
}
