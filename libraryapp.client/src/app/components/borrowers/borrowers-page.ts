import { Component, OnInit, inject } from '@angular/core';
import { NonNullableFormBuilder, Validators } from '@angular/forms';

import { extractApiError } from '../../api-error';
import { LibraryApiService } from '../../library-api.service';
import { Borrower } from '../../models';
import { nonBlank } from '../../form-validators';

@Component({
  selector: 'app-borrowers-page',
  templateUrl: './borrowers-page.html',
  standalone: false,
})
export class BorrowersPage implements OnInit {
  private readonly api = inject(LibraryApiService);
  private readonly fb = inject(NonNullableFormBuilder);

  borrowers: Borrower[] = [];
  loading = false;
  loadError = '';

  submitting = false;
  submitError = '';
  submitSuccess = '';

  readonly form = this.fb.group({
    name: ['', [Validators.required, nonBlank]],
  });

  ngOnInit(): void {
    this.loadBorrowers();
  }

  loadBorrowers(): void {
    this.loading = true;
    this.loadError = '';
    this.api.getBorrowers().subscribe({
      next: (borrowers) => {
        this.borrowers = borrowers;
        this.loading = false;
      },
      error: (err) => {
        this.loadError = extractApiError(err);
        this.loading = false;
      },
    });
  }

  addBorrower(): void {
    if (this.submitting) return;
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    this.submitting = true;
    this.submitError = '';
    this.submitSuccess = '';
    this.api.addBorrower({ name: this.form.getRawValue().name.trim() }).subscribe({
      next: (borrower) => {
        this.submitSuccess = `Added borrower "${borrower.name}".`;
        this.submitting = false;
        this.form.reset();
        this.loadBorrowers();
      },
      error: (err) => {
        this.submitError = extractApiError(err);
        this.submitting = false;
      },
    });
  }

  get nameInvalid(): boolean {
    const control = this.form.controls.name;
    return control.invalid && (control.touched || control.dirty);
  }
}
