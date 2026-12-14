import { Component, EventEmitter, Output, inject } from '@angular/core';
import { NonNullableFormBuilder, Validators } from '@angular/forms';

import { extractApiError } from '../../api-error';
import { BorrowerService } from '../../borrower-service';
import { Borrower } from '../../models';
import { nonBlank } from '../../form-validators';

@Component({
  selector: 'app-add-borrower',
  templateUrl: './add-borrower.html',
  standalone: false,
})
export class AddBorrowerComponent {
  private readonly borrowerService = inject(BorrowerService);
  private readonly fb = inject(NonNullableFormBuilder);

  @Output() added = new EventEmitter<Borrower>();
  @Output() cancelled = new EventEmitter<void>();
  @Output() busyChange = new EventEmitter<boolean>();

  submitting = false;
  submitError = '';

  readonly form = this.fb.group({
    name: ['', [Validators.required, nonBlank]],
  });

  addBorrower(): void {
    if (this.submitting) return;
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting = true;
    this.busyChange.emit(true);
    this.submitError = '';
    this.borrowerService.addBorrower({ name: this.form.getRawValue().name.trim() }).subscribe({
      next: (borrower) => {
        this.submitting = false;
        this.busyChange.emit(false);
        this.form.reset();
        this.added.emit(borrower);
      },
      error: (err) => {
        this.submitting = false;
        this.busyChange.emit(false);
        this.submitError = extractApiError(err);
      },
    });
  }

  get nameInvalid(): boolean {
    const control = this.form.controls.name;
    return control.invalid && (control.touched || control.dirty);
  }
}
