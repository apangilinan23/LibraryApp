import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ReactiveFormsModule } from '@angular/forms';
import { By } from '@angular/platform-browser';
import { RouterModule } from '@angular/router';
import { App } from './app';
import { AddBookComponent } from './components/books/add-book';
import { BooksPage } from './components/books/books-page';
import { AddBorrowerComponent } from './components/borrowers/add-borrower';
import { BorrowersPage } from './components/borrowers/borrowers-page';
import { LoansPage } from './components/loans/loans-page';
import { InsightsPage } from './components/insights/insights-page';

describe('Library client', () => {
  let http: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      declarations: [
        App,
        AddBookComponent,
        BooksPage,
        AddBorrowerComponent,
        BorrowersPage,
        LoansPage,
        InsightsPage,
      ],
      imports: [ReactiveFormsModule, RouterModule.forRoot([])],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('renders navigation for all four pages', () => {
    const fixture = TestBed.createComponent(App);
    fixture.detectChanges();
    const element: HTMLElement = fixture.nativeElement;
    expect(Array.from(element.querySelectorAll('nav a')).map((a) => a.textContent))
      .toEqual(['Books', 'Borrowers', 'Loans', 'Insights']);
  });

  it('shows loading and empty books states using the API', () => {
    const fixture = TestBed.createComponent(BooksPage);
    fixture.detectChanges();
    const element: HTMLElement = fixture.nativeElement;
    expect(element.textContent).toContain('Loading books');
    http.expectOne('/api/books').flush([]);
    fixture.detectChanges();
    expect(element.textContent).toContain('No books yet');
  });

  it('rejects blank text, fractional pages, and pages outside the API integer range', () => {
    const component = TestBed.createComponent(AddBookComponent).componentInstance;
    component.form.setValue({ title: '   ', author: 'Writer', pageCount: 100 });
    component.addBook();
    expect(component.form.controls.title.invalid).toBeTrue();
    component.form.patchValue({ title: 'Book', pageCount: 1.5 });
    component.addBook();
    expect(component.form.controls.pageCount.invalid).toBeTrue();
    component.form.patchValue({ pageCount: 2147483648 });
    component.addBook();
    expect(component.form.controls.pageCount.invalid).toBeTrue();
    http.expectNone('/api/books');
  });

  it('adds a trimmed book from the modal component and emits it to the list', () => {
    const component = TestBed.createComponent(AddBookComponent).componentInstance;
    const added = jasmine.createSpy('added');
    component.added.subscribe(added);
    component.form.setValue({ title: ' Dune ', author: ' Frank Herbert ', pageCount: 300 });
    component.addBook();
    const request = http.expectOne('/api/books');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ title: 'Dune', author: 'Frank Herbert', pageCount: 300 });
    const book = { id: 1, title: 'Dune', author: 'Frank Herbert', pageCount: 300, isAvailable: true };
    request.flush(book);
    expect(added).toHaveBeenCalledWith(book);
    expect(component.form.controls.title.value).toBe('');
  });

  it('opens the add-book modal and refreshes books after adding', () => {
    const fixture = TestBed.createComponent(BooksPage);
    fixture.detectChanges();
    http.expectOne('/api/books').flush([]);
    fixture.componentInstance.openAddModal();
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('dialog').open).toBeTrue();
    const component = fixture.debugElement.query(By.directive(AddBookComponent)).componentInstance as AddBookComponent;
    component.form.setValue({ title: 'Dune', author: 'Frank Herbert', pageCount: 300 });
    component.addBook();
    http.expectOne('/api/books').flush({
      id: 1, title: 'Dune', author: 'Frank Herbert', pageCount: 300, isAvailable: true,
    });
    http.expectOne('/api/books').flush([
      { id: 1, title: 'Dune', author: 'Frank Herbert', pageCount: 300, isAvailable: true },
    ]);
    fixture.detectChanges();
    expect(fixture.componentInstance.books.length).toBe(1);
    expect(fixture.nativeElement.querySelector('dialog').open).toBeFalse();
  });

  it('adds a borrower and refreshes the list', () => {
    const component = TestBed.createComponent(AddBorrowerComponent).componentInstance;
    const added = jasmine.createSpy('added');
    component.added.subscribe(added);
    component.form.setValue({ name: ' Alice ' });
    component.addBorrower();
    const request = http.expectOne('/api/borrowers');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ name: 'Alice' });
    request.flush({ id: 1, name: 'Alice' });
    expect(added).toHaveBeenCalledWith({ id: 1, name: 'Alice' });
  });

  it('opens the add-borrower modal and refreshes after a successful add', () => {
    const fixture = TestBed.createComponent(BorrowersPage);
    fixture.detectChanges();
    http.expectOne('/api/borrowers').flush([]);
    fixture.componentInstance.openAddModal();
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('dialog').open).toBeTrue();
    const component = fixture.debugElement.query(By.directive(AddBorrowerComponent)).componentInstance as AddBorrowerComponent;
    component.form.setValue({ name: 'Alice' });
    component.addBorrower();
    http.expectOne('/api/borrowers').flush({ id: 1, name: 'Alice' });
    http.expectOne('/api/borrowers').flush([{ id: 1, name: 'Alice' }]);
    fixture.detectChanges();
    expect(fixture.componentInstance.borrowers).toEqual([{ id: 1, name: 'Alice' }]);
    expect(fixture.nativeElement.querySelector('dialog').open).toBeFalse();
  });

  it('updates a book with validated fields and refreshes the table', () => {
    const page = TestBed.createComponent(BooksPage).componentInstance;
    const book = { id: 4, title: '1984', author: 'George Orwell', pageCount: 328, isAvailable: true };
    page.books = [book];
    page.startEdit(book);
    page.editForm.setValue({ title: ' Animal Farm ', author: ' George Orwell ', pageCount: 112 });
    page.saveEdit(book);
    const request = http.expectOne('/api/books/4');
    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual({ title: 'Animal Farm', author: 'George Orwell', pageCount: 112 });
    request.flush({ ...book, title: 'Animal Farm', pageCount: 112 });
    http.expectOne('/api/books').flush([{ ...book, title: 'Animal Farm', pageCount: 112 }]);
    expect(page.editingBookId).toBeNull();
    expect(page.listSuccess).toContain('Animal Farm');
  });

  it('validates book edits and reports API errors', () => {
    const page = TestBed.createComponent(BooksPage).componentInstance;
    const book = { id: 4, title: '1984', author: 'George Orwell', pageCount: 328, isAvailable: true };
    page.startEdit(book);
    page.editForm.patchValue({ title: '   ', pageCount: 1.5 });
    page.saveEdit(book);
    expect(page.editForm.invalid).toBeTrue();
    http.expectNone('/api/books/4');
    page.editForm.setValue({ title: 'Novel', author: 'Writer', pageCount: 100 });
    page.saveEdit(book);
    http.expectOne('/api/books/4').flush(
      { detail: 'Book cannot be updated.' }, { status: 409, statusText: 'Conflict' },
    );
    expect(page.listError).toBe('Book cannot be updated.');
    expect(page.savingEdit).toBeFalse();
  });

  it('deletes a book only after confirmation and refreshes the list', () => {
    const page = TestBed.createComponent(BooksPage).componentInstance;
    const book = { id: 4, title: '1984', author: 'George Orwell', pageCount: 328, isAvailable: true };
    const confirm = spyOn(window, 'confirm').and.returnValue(false);
    page.deleteBook(book);
    expect(confirm).toHaveBeenCalled();
    http.expectNone('/api/books/4');
    confirm.and.returnValue(true);
    page.deleteBook(book);
    const request = http.expectOne('/api/books/4');
    expect(request.request.method).toBe('DELETE');
    request.flush(null, { status: 204, statusText: 'No Content' });
    http.expectOne('/api/books').flush([]);
    expect(page.listSuccess).toContain('Deleted');
  });

  it('updates and deletes borrowers through their API routes', () => {
    const page = TestBed.createComponent(BorrowersPage).componentInstance;
    const borrower = { id: 2, name: 'Alice' };
    page.startEdit(borrower);
    page.editForm.setValue({ name: ' Bob ' });
    page.saveEdit(borrower);
    const update = http.expectOne('/api/borrowers/2');
    expect(update.request.method).toBe('PUT');
    expect(update.request.body).toEqual({ name: 'Bob' });
    update.flush({ id: 2, name: 'Bob' });
    http.expectOne('/api/borrowers').flush([{ id: 2, name: 'Bob' }]);
    expect(page.listSuccess).toContain('Bob');

    spyOn(window, 'confirm').and.returnValue(true);
    page.deleteBorrower({ id: 2, name: 'Bob' });
    const remove = http.expectOne('/api/borrowers/2');
    expect(remove.request.method).toBe('DELETE');
    remove.flush(null, { status: 204, statusText: 'No Content' });
    http.expectOne('/api/borrowers').flush([]);
    expect(page.listSuccess).toContain('Deleted');
  });

  it('displays API validation errors and permits another submission', () => {
    const component = TestBed.createComponent(AddBookComponent).componentInstance;
    component.form.setValue({ title: 'Book', author: 'Writer', pageCount: 100 });
    component.addBook();
    http.expectOne('/api/books').flush(
      { errors: { Title: ['This title already exists.'] } },
      { status: 400, statusText: 'Bad Request' },
    );
    expect(component.submitError).toBe('This title already exists.');
    expect(component.submitting).toBeFalse();
  });

  it('borrows with an ISO timestamp, displays the ID, and refreshes availability', () => {
    const page = TestBed.createComponent(LoansPage).componentInstance;
    page.borrowForm.setValue({ bookId: 1, borrowerId: 2, borrowedAt: '2026-01-01T10:30' });
    page.borrow();
    const request = http.expectOne('/api/loans');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({
      bookId: 1,
      borrowerId: 2,
      borrowedAt: new Date(2026, 0, 1, 10, 30).toISOString(),
    });
    request.flush({
      id: 11, bookId: 1, borrowerId: 2,
      borrowedAt: new Date(2026, 0, 1, 10, 30).toISOString(), returnedAt: null,
    });
    http.expectOne('/api/books').flush([]);
    http.expectOne('/api/borrowers').flush([]);
    http.expectOne('/api/loans').flush([]);
    expect(page.createdLoan?.id).toBe(11);
  });

  it('returns the active loan for a selected book ID', () => {
    const page = TestBed.createComponent(LoansPage).componentInstance;
    page.books = [{ id: 1, title: 'Dune', author: 'Frank Herbert', pageCount: 300, isAvailable: false }];
    page.loans = [{
      id: 11, bookId: 1, borrowerId: 2, borrowedAt: '2026-01-01T10:30', returnedAt: null,
    }];
    page.returnForm.setValue({ bookId: 1, returnedAt: '2026-01-04T10:30' });
    page.returnLoan();
    const request = http.expectOne('/api/loans/11/return');
    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual({ returnedAt: new Date(2026, 0, 4, 10, 30).toISOString() });
    request.flush({ id: 11, bookId: 1, borrowerId: 2, borrowedAt: '', returnedAt: '2026-01-04T00:00:00Z' });
    http.expectOne('/api/books').flush([]);
    http.expectOne('/api/borrowers').flush([]);
    http.expectOne('/api/loans').flush([]);
    expect(page.returnedLoan?.id).toBe(11);
  });

  it('requires the return timestamp to be later than the active loan borrowed timestamp', () => {
    const page = TestBed.createComponent(LoansPage).componentInstance;
    page.books = [{ id: 1, title: 'Dune', author: 'Frank Herbert', pageCount: 300, isAvailable: false }];
    const borrowedAt = new Date(2026, 0, 4, 10, 30).toISOString();
    page.loans = [{
      id: 11,
      bookId: 1,
      borrowerId: 2,
      borrowedAt,
      returnedAt: null,
    }];

    page.returnForm.setValue({ bookId: 1, returnedAt: '2026-01-04T10:31' });
    expect(page.returnForm.valid).toBeTrue();
    page.returnForm.controls.returnedAt.setValue('2026-01-04T10:30');
    expect(page.returnForm.hasError('returnNotAfterBorrowedAt')).toBeTrue();
    page.returnLoan();
    expect(page.returnForm.controls.returnedAt.touched).toBeTrue();
    http.expectNone('/api/loans/11/return');
    page.returnForm.controls.returnedAt.setValue('2026-01-04T10:29');
    expect(page.returnForm.hasError('returnNotAfterBorrowedAt')).toBeTrue();
    http.expectNone('/api/loans/11/return');
  });

  it('rejects fractional book IDs and invalid dates without sending requests', () => {
    const page = TestBed.createComponent(LoansPage).componentInstance;
    page.returnForm.setValue({ bookId: 1.5, returnedAt: '2026-01-04T10:30' });
    page.returnLoan();
    expect(page.returnForm.invalid).toBeTrue();
    page.borrowForm.setValue({ bookId: 1, borrowerId: 2, borrowedAt: 'not-a-date' });
    page.borrow();
    expect(page.borrowForm.controls.borrowedAt.invalid).toBeTrue();
    http.expectNone((request) => request.url.startsWith('/api/loans'));
  });

  it('loads books and loans, and returns only books with active loans', () => {
    const fixture = TestBed.createComponent(LoansPage);
    fixture.detectChanges();
    http.expectOne('/api/books').flush([
      { id: 1, title: 'Dune', author: 'Frank Herbert', pageCount: 300, isAvailable: false },
      { id: 2, title: 'Foundation', author: 'Isaac Asimov', pageCount: 240, isAvailable: true },
    ]);
    http.expectOne('/api/borrowers').flush([]);
    http.expectOne('/api/loans').flush([
      { id: 11, bookId: 1, borrowerId: 2, borrowedAt: '', returnedAt: null },
      { id: 12, bookId: 2, borrowerId: 3, borrowedAt: '', returnedAt: '2026-01-04T00:00:00Z' },
    ]);
    fixture.detectChanges();
    const page = fixture.componentInstance;
    expect(page.activeLoanBooks.map((book) => book.title)).toEqual(['Dune']);
    const options = Array.from(
      (fixture.nativeElement as HTMLElement).querySelectorAll('#return-book option'),
    );
    expect(options.map((option) => option.textContent?.trim())).toEqual(['Select a book to return…', 'Dune']);
  });

  it('does not return a book if its loan is no longer active', () => {
    const page = TestBed.createComponent(LoansPage).componentInstance;
    page.books = [{ id: 1, title: 'Dune', author: 'Frank Herbert', pageCount: 300, isAvailable: false }];
    page.loans = [{
      id: 11, bookId: 1, borrowerId: 2, borrowedAt: '', returnedAt: '2026-01-04T00:00:00Z',
    }];
    page.returnForm.setValue({ bookId: 1, returnedAt: '2026-01-04T10:30' });
    page.returnLoan();
    expect(page.returnError).toContain('no longer has an active loan');
    http.expectOne('/api/books').flush([]);
    http.expectOne('/api/borrowers').flush([]);
    http.expectOne('/api/loans').flush([]);
    http.expectNone('/api/loans/11/return');
  });

  it('aligns loan buttons and card heights with unequal feedback, while stacking on mobile', () => {
    const fixture = TestBed.createComponent(LoansPage);
    fixture.detectChanges();
    http.expectOne('/api/books').flush([]);
    http.expectOne('/api/borrowers').flush([]);
    http.expectOne('/api/loans').flush([]);
    const page = fixture.componentInstance;
    const frame = document.createElement('iframe');
    frame.style.width = '1200px';
    frame.style.height = '1200px';
    document.body.appendChild(frame);
    try {
      const frameDocument = frame.contentDocument;
      if (!frameDocument) throw new Error('Unable to create layout test document.');
      const style = frameDocument.createElement('style');
      style.textContent = Array.from(document.styleSheets)
        .flatMap((sheet) => Array.from(sheet.cssRules, (rule) => rule.cssText))
        .join('\n');
      frameDocument.head.appendChild(style);

      const measure = () => {
        fixture.detectChanges();
        const element: HTMLElement = fixture.nativeElement;
        frameDocument.body.replaceChildren(element.cloneNode(true));
        const cards = Array.from(frameDocument.querySelectorAll('.loans-grid > .card'));
        const buttons = Array.from(frameDocument.querySelectorAll('form > button[type="submit"]'));
        return {
          cards: cards.map((card) => card.getBoundingClientRect()),
          buttons: buttons.map((button) => button.getBoundingClientRect()),
        };
      };

      for (const feedback of ['none', 'success', 'validation']) {
        if (feedback === 'success') {
          page.createdLoan = { id: 11, bookId: 1, borrowerId: 2, borrowedAt: '', returnedAt: null };
          page.returnedLoan = { ...page.createdLoan, returnedAt: '2026-01-04T00:00:00Z' };
        }
        if (feedback === 'validation') {
          page.borrowForm.markAllAsTouched();
          page.returnForm.markAllAsTouched();
          page.returnError = 'Loan was not found.';
        }
        const result = measure();
        expect(result.cards[0].height).toBeGreaterThan(0);
        expect(Math.abs(result.cards[0].height - result.cards[1].height)).toBeLessThanOrEqual(1);
        expect(Math.abs(result.buttons[0].top - result.buttons[1].top)).toBeLessThanOrEqual(1);
      }

      frame.style.width = '375px';
      const mobile = measure();
      expect(mobile.cards[1].top).toBeGreaterThanOrEqual(mobile.cards[0].bottom);
    } finally {
      frame.remove();
    }
  });

  it('validates the insight range and sends ISO timestamps and limits', () => {
    const page = TestBed.createComponent(InsightsPage).componentInstance;
    page.topBorrowersForm.setValue({ from: '2026-01-04T00:00', to: '2026-01-01T00:00', limit: 10 });
    page.loadTopBorrowers();
    expect(page.topBorrowersForm.hasError('dateRange')).toBeTrue();
    http.expectNone((request) => request.url.includes('top-borrowers'));
    page.topBorrowersForm.setValue({ from: '2026-01-01T00:00', to: '2026-01-04T23:59', limit: 3 });
    page.loadTopBorrowers();
    const request = http.expectOne((req) => req.url === '/api/insights/top-borrowers');
    expect(request.request.params.get('from')).toBe(new Date(2026, 0, 1).toISOString());
    expect(request.request.params.get('to')).toBe(new Date(2026, 0, 4, 23, 59).toISOString());
    expect(request.request.params.get('limit')).toBe('3');
    request.flush([]);
    expect(page.topBorrowersLoaded).toBeTrue();
    expect(page.topBorrowersLoading).toBeFalse();
  });

  it('shows ProblemDetails for unknown loan IDs and clears stale results', () => {
    const page = TestBed.createComponent(InsightsPage).componentInstance;
    page.readingPaceForm.setValue({ loanId: 9999 });
    page.loadReadingPace();
    http.expectOne('/api/insights/loans/9999/reading-pace').flush(
      { detail: 'Loan was not found.' }, { status: 404, statusText: 'Not Found' },
    );
    expect(page.readingPaceError).toBe('Loan was not found.');
    expect(page.readingPace).toBeNull();
    expect(page.readingPaceLoading).toBeFalse();
  });

  it('loads ranking and related books using only supported endpoints', () => {
    const page = TestBed.createComponent(InsightsPage).componentInstance;
    page.loadMostBorrowed();
    const ranking = http.expectOne('/api/insights/most-borrowed-books?limit=10');
    ranking.flush([{ bookId: 1, title: 'Dune', borrowCount: 3 }]);
    page.relatedForm.setValue({ bookId: 1, limit: 5 });
    page.loadRelatedBooks();
    http.expectOne('/api/insights/books/1/related?limit=5').flush([]);
    expect(page.mostBorrowed[0].borrowCount).toBe(3);
    expect(page.relatedLoaded).toBeTrue();
  });
});
