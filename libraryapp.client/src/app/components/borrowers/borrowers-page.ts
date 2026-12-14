import { Component, ElementRef, OnInit, ViewChild, inject } from '@angular/core';
import { NonNullableFormBuilder, Validators } from '@angular/forms';

import { extractApiError } from '../../api-error';
import { BorrowerService } from '../../borrower-service';
import { Borrower } from '../../models';
import { nonBlank } from '../../form-validators';

@Component({
  selector: 'app-borrowers-page',
  templateUrl: './borrowers-page.html',
  standalone: false,
})
export class BorrowersPage implements OnInit {
  private readonly borrowerService = inject(BorrowerService);
  private readonly fb = inject(NonNullableFormBuilder);

  @ViewChild('addBorrowerDialog', { static: true }) private addBorrowerDialog!: ElementRef<HTMLDialogElement>;

  borrowers: Borrower[] = [];
  sortDirection: 'ascending' | 'descending' | null = null;
  loading = false;
  loadError = '';

  listError = '';
  listSuccess = '';
  addModalOpen = false;
  addingBorrower = false;
  editingBorrowerId: number | null = null;
  savingEdit = false;
  deletingBorrowerId: number | null = null;

  readonly editForm = this.fb.group({
    name: ['', [Validators.required, nonBlank]],
  });

  ngOnInit(): void {
    this.loadBorrowers();
  }

  loadBorrowers(): void {
    this.loading = true;
    this.loadError = '';
    this.borrowerService.getBorrowers().subscribe({
      next: (borrowers) => {
        this.borrowers = this.sortBorrowers(borrowers);
        this.loading = false;
      },
      error: (err) => {
        this.loadError = extractApiError(err);
        this.loading = false;
      },
    });
  }

  sortByName(): void {
    this.sortDirection = this.sortDirection === 'ascending' ? 'descending' : 'ascending';
    this.borrowers = this.sortBorrowers(this.borrowers);
  }

  private sortBorrowers(borrowers: Borrower[]): Borrower[] {
    const direction = this.sortDirection === 'ascending' ? 1 : -1;
    return [...borrowers].sort((left, right) => {
      if (this.sortDirection === null) return right.id - left.id;
      return left.name.localeCompare(right.name, undefined, { sensitivity: 'base', numeric: true }) * direction
        || right.id - left.id;
    });
  }

  openAddModal(): void {
    this.addModalOpen = true;
    this.addBorrowerDialog.nativeElement.showModal();
  }

  closeAddModal(): void {
    if (this.addBorrowerDialog.nativeElement.open) {
      this.addBorrowerDialog.nativeElement.close();
    }
  }

  onAddModalClosed(): void {
    this.addModalOpen = false;
  }

  preventCloseWhileAdding(event: Event): void {
    if (this.addingBorrower) {
      event.preventDefault();
    }
  }

  closeOnBackdrop(event: MouseEvent): void {
    if (!this.addingBorrower && event.target === this.addBorrowerDialog.nativeElement) {
      this.closeAddModal();
    }
  }

  onBorrowerAdded(borrower: Borrower): void {
    this.closeAddModal();
    this.listSuccess = `Added borrower "${borrower.name}".`;
    this.listError = '';
    this.sortDirection = null;
    this.loadBorrowers();
  }

  startEdit(borrower: Borrower): void {
    this.listError = '';
    this.listSuccess = '';
    this.editingBorrowerId = borrower.id;
    this.editForm.setValue({ name: borrower.name });
  }

  cancelEdit(): void {
    if (this.savingEdit) return;
    this.editingBorrowerId = null;
    this.editForm.reset();
  }

  saveEdit(borrower: Borrower): void {
    if (this.savingEdit || this.deletingBorrowerId !== null || this.editingBorrowerId !== borrower.id) return;
    if (this.editForm.invalid) {
      this.editForm.markAllAsTouched();
      return;
    }

    this.savingEdit = true;
    this.listError = '';
    this.listSuccess = '';
    this.borrowerService.updateBorrower(borrower.id, { name: this.editForm.getRawValue().name.trim() }).subscribe({
      next: (updatedBorrower) => {
        this.savingEdit = false;
        this.editingBorrowerId = null;
        this.editForm.reset();
        this.listSuccess = `Updated "${updatedBorrower.name}".`;
        this.loadBorrowers();
      },
      error: (err) => {
        this.savingEdit = false;
        this.listError = extractApiError(err);
      },
    });
  }

  deleteBorrower(borrower: Borrower): void {
    if (this.deletingBorrowerId !== null || this.savingEdit) return;
    if (!window.confirm(`Delete borrower "${borrower.name}"? This cannot be undone.`)) return;

    this.deletingBorrowerId = borrower.id;
    this.listError = '';
    this.listSuccess = '';
    this.borrowerService.deleteBorrower(borrower.id).subscribe({
      next: () => {
        this.deletingBorrowerId = null;
        if (this.editingBorrowerId === borrower.id) this.cancelEdit();
        this.listSuccess = `Deleted borrower "${borrower.name}".`;
        this.loadBorrowers();
      },
      error: (err) => {
        this.deletingBorrowerId = null;
        this.listError = extractApiError(err);
      },
    });
  }

}
