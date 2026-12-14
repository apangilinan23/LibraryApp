import { Component, ElementRef, OnInit, ViewChild, inject } from '@angular/core';
import { NonNullableFormBuilder, Validators } from '@angular/forms';

import { extractApiError } from '../../api-error';
import { nonBlank, positiveInteger } from '../../form-validators';
import { BooksService } from '../../books-service';
import { Book } from '../../models';

type BookSortColumn = 'title' | 'author' | 'pageCount' | 'isAvailable';

@Component({
  selector: 'app-books-page',
  templateUrl: './books-page.html',
  standalone: false,
})
export class BooksPage implements OnInit {
  private readonly bookService = inject(BooksService);
  private readonly fb = inject(NonNullableFormBuilder);

  @ViewChild('addBookDialog', { static: true }) private addBookDialog!: ElementRef<HTMLDialogElement>;

  books: Book[] = [];
  readonly columns: { key: BookSortColumn; label: string; numeric?: boolean }[] = [
    { key: 'title', label: 'Title' },
    { key: 'author', label: 'Author' },
    { key: 'pageCount', label: 'Pages', numeric: true },
    { key: 'isAvailable', label: 'Availability' },
  ];
  sortColumn: BookSortColumn | null = null;
  sortDirection: 'ascending' | 'descending' = 'ascending';
  loading = false;
  loadError = '';

  listError = '';
  listSuccess = '';
  addModalOpen = false;
  addingBook = false;
  editingBookId: number | null = null;
  savingEdit = false;
  deletingBookId: number | null = null;

  readonly editForm = this.fb.group({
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
    this.bookService.getBooks().subscribe({
      next: (books) => {
        this.books = this.sortBooks(books);
        this.loading = false;
      },
      error: (err) => {
        this.loadError = extractApiError(err);
        this.loading = false;
      },
    });
  }

  sortBy(column: BookSortColumn): void {
    this.sortDirection = this.sortColumn === column && this.sortDirection === 'ascending'
      ? 'descending' : 'ascending';
    this.sortColumn = column;
    this.books = this.sortBooks(this.books);
  }

  private sortBooks(books: Book[]): Book[] {
    const column = this.sortColumn;
    const direction = this.sortDirection === 'ascending' ? 1 : -1;
    return [...books].sort((left, right) => {
      if (column === null) return right.id - left.id;
      let comparison: number;
      if (column === 'pageCount') {
        comparison = left.pageCount - right.pageCount;
      } else if (column === 'isAvailable') {
        comparison = Number(right.isAvailable) - Number(left.isAvailable);
      } else {
        comparison = left[column].localeCompare(right[column], undefined, { sensitivity: 'base', numeric: true });
      }
      return comparison * direction || right.id - left.id;
    });
  }

  openAddModal(): void {
    this.addModalOpen = true;
    this.addBookDialog.nativeElement.showModal();
  }

  closeAddModal(): void {
    if (this.addBookDialog.nativeElement.open) {
      this.addBookDialog.nativeElement.close();
    }
  }

  onAddModalClosed(): void {
    this.addModalOpen = false;
  }

  preventCloseWhileAdding(event: Event): void {
    if (this.addingBook) {
      event.preventDefault();
    }
  }

  onBookAdded(book: Book): void {
    this.closeAddModal();
    this.listSuccess = `Added "${book.title}" by ${book.author}.`;
    this.listError = '';
    this.sortColumn = null;
    this.sortDirection = 'ascending';
    this.loadBooks();
  }

  closeOnBackdrop(event: MouseEvent): void {
    if (!this.addingBook && event.target === this.addBookDialog.nativeElement) {
      this.closeAddModal();
    }
  }

  startEdit(book: Book): void {
    this.listError = '';
    this.listSuccess = '';
    this.editingBookId = book.id;
    this.editForm.setValue({
      title: book.title,
      author: book.author,
      pageCount: book.pageCount,
    });
  }

  cancelEdit(): void {
    if (this.savingEdit) return;
    this.editingBookId = null;
    this.editForm.reset();
  }

  saveEdit(book: Book): void {
    if (this.savingEdit || this.deletingBookId !== null || this.editingBookId !== book.id) return;
    const value = this.editForm.getRawValue();
    if (this.editForm.invalid || value.pageCount === null) {
      this.editForm.markAllAsTouched();
      return;
    }

    this.savingEdit = true;
    this.listError = '';
    this.listSuccess = '';
    this.bookService
      .updateBook(book.id, {
        title: value.title.trim(),
        author: value.author.trim(),
        pageCount: value.pageCount,
      })
      .subscribe({
        next: (updatedBook) => {
          this.savingEdit = false;
          this.editingBookId = null;
          this.editForm.reset();
          this.listSuccess = `Updated "${updatedBook.title}".`;
          this.loadBooks();
        },
        error: (err) => {
          this.savingEdit = false;
          this.listError = extractApiError(err);
        },
      });
  }

  deleteBook(book: Book): void {
    if (this.deletingBookId !== null || this.savingEdit) return;
    if (!window.confirm(`Delete "${book.title}"? This cannot be undone.`)) return;

    this.deletingBookId = book.id;
    this.listError = '';
    this.listSuccess = '';
    this.bookService.deleteBook(book.id).subscribe({
      next: () => {
        this.deletingBookId = null;
        if (this.editingBookId === book.id) this.cancelEdit();
        this.listSuccess = `Deleted "${book.title}".`;
        this.loadBooks();
      },
      error: (err) => {
        this.deletingBookId = null;
        this.listError = extractApiError(err);
      },
    });
  }
}
