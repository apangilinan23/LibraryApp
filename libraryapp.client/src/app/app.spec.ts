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
      .toEqual(['Insights', 'Books', 'Borrowers', 'Loans']);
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
    const olderBooks = [
      { id: 1, title: 'Animal Farm', author: 'George Orwell', pageCount: 112, isAvailable: true },
      { id: 2, title: 'Foundation', author: 'Isaac Asimov', pageCount: 240, isAvailable: true },
    ];
    http.expectOne('/api/books').flush(olderBooks);
    fixture.componentInstance.sortBy('title');
    fixture.componentInstance.openAddModal();
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('dialog').open).toBeTrue();
    const component = fixture.debugElement.query(By.directive(AddBookComponent)).componentInstance as AddBookComponent;
    component.form.setValue({ title: 'Dune', author: 'Frank Herbert', pageCount: 300 });
    component.addBook();
    http.expectOne('/api/books').flush({
      id: 3, title: 'Dune', author: 'Frank Herbert', pageCount: 300, isAvailable: true,
    });
    http.expectOne('/api/books').flush([
      ...olderBooks,
      { id: 3, title: 'Dune', author: 'Frank Herbert', pageCount: 300, isAvailable: true },
    ]);
    fixture.detectChanges();
    expect(fixture.componentInstance.books.map((book) => book.id)).toEqual([3, 2, 1]);
    expect(fixture.componentInstance.sortColumn).toBeNull();
    expect(fixture.nativeElement.querySelector('tbody tr td').textContent).toBe('Dune');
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
    const olderBorrowers = [{ id: 1, name: 'Aaron' }, { id: 2, name: 'Bob' }];
    http.expectOne('/api/borrowers').flush(olderBorrowers);
    fixture.componentInstance.sortByName();
    fixture.componentInstance.openAddModal();
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('dialog').open).toBeTrue();
    const component = fixture.debugElement.query(By.directive(AddBorrowerComponent)).componentInstance as AddBorrowerComponent;
    component.form.setValue({ name: 'Alice' });
    component.addBorrower();
    http.expectOne('/api/borrowers').flush({ id: 3, name: 'Alice' });
    http.expectOne('/api/borrowers').flush([...olderBorrowers, { id: 3, name: 'Alice' }]);
    fixture.detectChanges();
    expect(fixture.componentInstance.borrowers.map((borrower) => borrower.id)).toEqual([3, 2, 1]);
    expect(fixture.componentInstance.sortDirection).toBeNull();
    expect(fixture.nativeElement.querySelector('tbody tr td').textContent).toBe('Alice');
    expect(fixture.nativeElement.querySelector('dialog').open).toBeFalse();
  });

  it('sorts book columns in both directions and keeps the sort after a refresh', () => {
    const fixture = TestBed.createComponent(BooksPage);
    fixture.detectChanges();
    const books = [
      { id: 1, title: 'Charlie', author: 'Zoe', pageCount: 100, isAvailable: false },
      { id: 2, title: 'alpha', author: 'Ben', pageCount: 2, isAvailable: true },
      { id: 3, title: 'Bravo', author: 'Amy', pageCount: 10, isAvailable: true },
    ];
    http.expectOne('/api/books').flush(books);
    const page = fixture.componentInstance;
    expect(page.books.map((book) => book.id)).toEqual([3, 2, 1]);
    fixture.detectChanges();
    const element: HTMLElement = fixture.nativeElement;
    const title = element.querySelector<HTMLButtonElement>('thead button[title="Sort by Title"]')!;
    title.click();
    fixture.detectChanges();
    expect(page.books.map((book) => book.id)).toEqual([2, 3, 1]);
    expect(title.closest('th')?.getAttribute('aria-sort')).toBe('ascending');
    title.click();
    fixture.detectChanges();
    expect(page.books.map((book) => book.id)).toEqual([1, 3, 2]);
    expect(title.closest('th')?.getAttribute('aria-sort')).toBe('descending');
    page.sortBy('author');
    expect(page.books.map((book) => book.id)).toEqual([3, 2, 1]);
    page.sortBy('author');
    expect(page.books.map((book) => book.id)).toEqual([1, 2, 3]);
    page.sortBy('pageCount');
    expect(page.books.map((book) => book.pageCount)).toEqual([2, 10, 100]);
    page.sortBy('pageCount');
    expect(page.books.map((book) => book.pageCount)).toEqual([100, 10, 2]);
    page.loadBooks();
    http.expectOne('/api/books').flush(books);
    expect(page.books.map((book) => book.pageCount)).toEqual([100, 10, 2]);
    page.sortBy('isAvailable');
    expect(page.books.map((book) => book.id)).toEqual([3, 2, 1]);
    page.sortBy('isAvailable');
    expect(page.books.map((book) => book.id)).toEqual([1, 3, 2]);
    expect(books.map((book) => book.id)).toEqual([1, 2, 3]);
  });

  it('sorts borrowers by name in both directions and keeps the sort after a refresh', () => {
    const fixture = TestBed.createComponent(BorrowersPage);
    fixture.detectChanges();
    const borrowers = [{ id: 1, name: 'Charlie' }, { id: 2, name: 'alice' }, { id: 3, name: 'Bob' }];
    http.expectOne('/api/borrowers').flush(borrowers);
    expect(fixture.componentInstance.borrowers.map((borrower) => borrower.id)).toEqual([3, 2, 1]);
    fixture.detectChanges();
    const element: HTMLElement = fixture.nativeElement;
    const name = element.querySelector<HTMLButtonElement>('thead button')!;
    name.click();
    fixture.detectChanges();
    expect(fixture.componentInstance.borrowers.map((borrower) => borrower.id)).toEqual([2, 3, 1]);
    expect(name.closest('th')?.getAttribute('aria-sort')).toBe('ascending');
    name.click();
    fixture.detectChanges();
    expect(fixture.componentInstance.borrowers.map((borrower) => borrower.id)).toEqual([1, 3, 2]);
    expect(name.closest('th')?.getAttribute('aria-sort')).toBe('descending');
    fixture.componentInstance.loadBorrowers();
    http.expectOne('/api/borrowers').flush(borrowers);
    expect(fixture.componentInstance.borrowers.map((borrower) => borrower.id)).toEqual([1, 3, 2]);
    expect(borrowers.map((borrower) => borrower.id)).toEqual([1, 2, 3]);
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
    page.borrowForm.setValue({ bookId: 1, borrowerId: 2, borrowedAt: '2026-01-01' });
    page.borrow();
    const request = http.expectOne('/api/loans');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({
      bookId: 1,
      borrowerId: 2,
      borrowedAt: new Date(2026, 0, 1).toISOString(),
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
    page.returnForm.setValue({ bookId: 1, returnedAt: '2026-01-04' });
    page.returnLoan();
    const request = http.expectOne('/api/loans/11/return');
    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual({ returnedAt: new Date(2026, 0, 4).toISOString() });
    request.flush({ id: 11, bookId: 1, borrowerId: 2, borrowedAt: '', returnedAt: '2026-01-04T00:00:00Z' });
    http.expectOne('/api/books').flush([]);
    http.expectOne('/api/borrowers').flush([]);
    http.expectOne('/api/loans').flush([]);
    expect(page.returnedLoan?.id).toBe(11);
  });

  it('requires the return date to be later than the active loan borrowed date', () => {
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

    page.returnForm.setValue({ bookId: 1, returnedAt: '2026-01-05' });
    expect(page.returnForm.valid).toBeTrue();
    page.returnForm.controls.returnedAt.setValue('2026-01-04');
    expect(page.returnForm.hasError('returnNotAfterBorrowedAt')).toBeTrue();
    page.returnLoan();
    expect(page.returnForm.controls.returnedAt.touched).toBeTrue();
    http.expectNone('/api/loans/11/return');
    page.returnForm.controls.returnedAt.setValue('2026-01-03');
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

  it('validates the dashboard date range and loads top borrowers for that time', () => {
    const page = TestBed.createComponent(InsightsPage).componentInstance;
    page.topBorrowersForm.setValue({ from: '2026-01-04', to: '2026-01-01' });
    page.loadTopBorrowers();
    expect(page.topBorrowersForm.hasError('dateRange')).toBeTrue();
    http.expectNone((request) => request.url.includes('top-borrowers'));
    page.topBorrowersForm.setValue({ from: '2026-01-01', to: '2026-01-04' });
    page.loadTopBorrowers();
    const request = http.expectOne((req) => req.url === '/api/insights/top-borrowers');
    expect(request.request.params.get('from')).toBe(new Date(2026, 0, 1).toISOString());
    expect(request.request.params.get('to')).toBe(new Date(2026, 0, 5).toISOString());
    expect(request.request.params.get('limit')).toBe('10');
    request.flush([{ borrowerId: 2, name: 'Alice', borrowCount: 3 }]);
    expect(page.topBorrowersLoaded).toBeTrue();
    expect(page.topBorrowersLoading).toBeFalse();
    expect(page.topBorrowers[0].name).toBe('Alice');
  });

  it('switches borrower charts without reloading and plots counts including a single or zero result', () => {
    const page = TestBed.createComponent(InsightsPage).componentInstance;
    page.topBorrowers = [
      { borrowerId: 1, name: 'Alice', borrowCount: 10 },
      { borrowerId: 2, name: 'Bob', borrowCount: 5 },
      { borrowerId: 3, name: 'Carol', borrowCount: 0 },
    ];
    expect(page.topBorrowersChartType.value).toBe('column');
    expect(page.borrowerColumnHeight(5)).toBe(50);
    page.topBorrowersChartType.setValue('line');
    expect(page.borrowerLinePoints.map((point) => point.y)).toEqual([5, 72.5, 140]);
    expect(page.borrowerLinePoints[0].x).toBeCloseTo(1000 / 6);
    expect(page.borrowerLinePoints[2].x).toBeCloseTo(5000 / 6);
    expect(page.borrowerLinePolyline.split(' ').length).toBe(3);
    page.topBorrowers = [{ borrowerId: 3, name: 'Carol', borrowCount: 0 }];
    expect(page.borrowerLinePoints).toEqual([{ x: 500, y: 140 }]);
    page.topBorrowers = [];
    expect(page.borrowerLinePolyline).toBe('');
    http.expectNone((request) => request.url.includes('top-borrowers'));
  });

  it('switches borrower chart types with accessible icon buttons', () => {
    const fixture = TestBed.createComponent(InsightsPage);
    spyOn(fixture.componentInstance, 'ngOnInit');
    fixture.componentInstance.topBorrowers = [{ borrowerId: 1, name: 'Alice', borrowCount: 3 }];
    fixture.detectChanges();
    const element: HTMLElement = fixture.nativeElement;
    const columns = element.querySelector<HTMLButtonElement>('button[aria-label="Vertical columns"]')!;
    const line = element.querySelector<HTMLButtonElement>('button[aria-label="Line graph"]')!;
    expect(columns.getAttribute('aria-pressed')).toBe('true');
    expect(element.querySelector('.borrower-chart .chart-bar')).not.toBeNull();
    line.click();
    fixture.detectChanges();
    expect(line.getAttribute('aria-pressed')).toBe('true');
    expect(columns.getAttribute('aria-pressed')).toBe('false');
    expect(element.querySelector('.borrower-line-chart')).not.toBeNull();
    expect(element.querySelector('.borrower-chart .chart-bar')).toBeNull();
    columns.click();
    fixture.detectChanges();
    expect(element.querySelector('.borrower-line-chart')).toBeNull();
    expect(element.querySelector('.borrower-chart .chart-bar')).not.toBeNull();
  });

  it('ranks fastest readers using average pages per day from returned loans only', () => {
    const page = TestBed.createComponent(InsightsPage).componentInstance;
    page.loadFastestReaders();
    http.expectOne('/api/loans').flush([
      { id: 11, bookId: 1, borrowerId: 1, borrowedAt: '', returnedAt: '2026-01-02T00:00:00Z' },
      { id: 12, bookId: 2, borrowerId: 1, borrowedAt: '', returnedAt: '2026-01-03T00:00:00Z' },
      { id: 13, bookId: 3, borrowerId: 2, borrowedAt: '', returnedAt: '2026-01-04T00:00:00Z' },
      { id: 14, bookId: 4, borrowerId: 2, borrowedAt: '', returnedAt: null },
    ]);
    http.expectOne('/api/borrowers').flush([
      { id: 1, name: 'Alice' },
      { id: 2, name: 'Bob' },
    ]);
    http.expectOne('/api/insights/loans/11/reading-pace').flush({
      loanId: 11, borrowerId: 1, bookId: 1, days: 2, pagesPerDay: 50,
    });
    http.expectOne('/api/insights/loans/12/reading-pace').flush({
      loanId: 12, borrowerId: 1, bookId: 2, days: 1, pagesPerDay: 100,
    });
    http.expectOne('/api/insights/loans/13/reading-pace').flush({
      loanId: 13, borrowerId: 2, bookId: 3, days: 1, pagesPerDay: 80,
    });
    http.expectNone('/api/insights/loans/14/reading-pace');
    expect(page.fastestReaders.map((reader) => reader.name)).toEqual(['Bob', 'Alice']);
    expect(page.fastestReaders[0].averagePagesPerDay).toBe(80);
    expect(page.fastestReaders[1].averagePagesPerDay).toBe(75);
    expect(page.fastestReaders[1].returnedLoanCount).toBe(2);
    expect(page.fastestReadersLoaded).toBeTrue();
  });

  it('requests the selected borrower limit and restores selection after an API error', () => {
    const page = TestBed.createComponent(InsightsPage).componentInstance;
    page.topBorrowersLimit.setValue(5);
    page.loadTopBorrowers();
    expect(page.topBorrowersLimit.disabled).toBeTrue();
    const request = http.expectOne((req) => req.url === '/api/insights/top-borrowers');
    expect(request.request.params.get('limit')).toBe('5');
    request.flush({ detail: 'Activity unavailable.' }, { status: 500, statusText: 'Server Error' });
    expect(page.topBorrowersError).toContain('Activity unavailable.');
    expect(page.topBorrowersLimit.enabled).toBeTrue();
    page.topBorrowersLimit.setValue(20);
    page.loadTopBorrowers();
    const retry = http.expectOne((req) => req.url === '/api/insights/top-borrowers');
    expect(retry.request.params.get('limit')).toBe('20');
    retry.flush([]);
    expect(page.topBorrowersLoaded).toBeTrue();
    expect(page.topBorrowersLimit.enabled).toBeTrue();
  });

  it('changes the fastest reader limit without discarding rankings or refetching', () => {
    const page = TestBed.createComponent(InsightsPage).componentInstance;
    page.loadFastestReaders();
    const borrowers = Array.from({ length: 12 }, (_, index) => ({
      id: index + 1,
      name: `Reader ${index + 1}`,
    }));
    http.expectOne('/api/loans').flush(borrowers.map((borrower) => ({
      id: borrower.id, bookId: 1, borrowerId: borrower.id,
      borrowedAt: '2026-01-01T00:00:00Z', returnedAt: '2026-01-02T00:00:00Z',
    })));
    http.expectOne('/api/borrowers').flush(borrowers);
    for (const borrower of borrowers) {
      http.expectOne(`/api/insights/loans/${borrower.id}/reading-pace`).flush({
        loanId: borrower.id, borrowerId: borrower.id, bookId: 1,
        days: 1, pagesPerDay: borrower.id,
      });
    }
    expect(page.visibleFastestReaders.length).toBe(10);
    page.fastestReadersLimit.setValue(5);
    expect(page.visibleFastestReaders.map((reader) => reader.borrowerId)).toEqual([12, 11, 10, 9, 8]);
    page.fastestReadersLimit.setValue(20);
    expect(page.visibleFastestReaders.length).toBe(12);
    http.expectNone('/api/loans');
    http.expectNone('/api/borrowers');
  });

  it('shows borrowing patterns as a pie based on the most-borrowed-books endpoint', () => {
    const page = TestBed.createComponent(InsightsPage).componentInstance;
    page.loadBorrowingPatterns();
    http.expectOne('/api/insights/most-borrowed-books?limit=10').flush([
      { bookId: 1, title: 'Dune', borrowCount: 3 },
      { bookId: 2, title: 'Foundation', borrowCount: 1 },
    ]);
    expect(page.borrowingPatternsLoaded).toBeTrue();
    expect(page.patternPercentage(3)).toBe(75);
    expect(page.borrowingPatternsGradient).toContain('#234d3e 0% 75%');
  });
});
