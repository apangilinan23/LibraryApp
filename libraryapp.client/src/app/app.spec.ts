import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ReactiveFormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { App } from './app';
import { BooksPage } from './components/books/books-page';
import { BorrowersPage } from './components/borrowers/borrowers-page';
import { LoansPage } from './components/loans/loans-page';
import { InsightsPage } from './components/insights/insights-page';

describe('Library client', () => {
  let http: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      declarations: [App, BooksPage, BorrowersPage, LoansPage, InsightsPage],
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
    const page = TestBed.createComponent(BooksPage).componentInstance;
    page.form.setValue({ title: '   ', author: 'Writer', pageCount: 100 });
    page.addBook();
    expect(page.form.controls.title.invalid).toBeTrue();
    page.form.patchValue({ title: 'Book', pageCount: 1.5 });
    page.addBook();
    expect(page.form.controls.pageCount.invalid).toBeTrue();
    page.form.patchValue({ pageCount: 2147483648 });
    page.addBook();
    expect(page.form.controls.pageCount.invalid).toBeTrue();
    http.expectNone('/api/books');
  });

  it('adds a trimmed book and refreshes the collection', () => {
    const page = TestBed.createComponent(BooksPage).componentInstance;
    page.form.setValue({ title: ' Dune ', author: ' Frank Herbert ', pageCount: 300 });
    page.addBook();
    const request = http.expectOne('/api/books');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ title: 'Dune', author: 'Frank Herbert', pageCount: 300 });
    const book = { id: 1, title: 'Dune', author: 'Frank Herbert', pageCount: 300, isAvailable: true };
    request.flush(book);
    http.expectOne('/api/books').flush([book]);
    expect(page.books).toEqual([book]);
    expect(page.submitSuccess).toContain('Dune');
  });

  it('adds a borrower and refreshes the list', () => {
    const page = TestBed.createComponent(BorrowersPage).componentInstance;
    page.form.setValue({ name: ' Alice ' });
    page.addBorrower();
    const request = http.expectOne('/api/borrowers');
    expect(request.request.body).toEqual({ name: 'Alice' });
    request.flush({ id: 1, name: 'Alice' });
    http.expectOne('/api/borrowers').flush([{ id: 1, name: 'Alice' }]);
    expect(page.borrowers).toEqual([{ id: 1, name: 'Alice' }]);
  });

  it('displays API validation errors and permits another submission', () => {
    const page = TestBed.createComponent(BooksPage).componentInstance;
    page.form.setValue({ title: 'Book', author: 'Writer', pageCount: 100 });
    page.addBook();
    http.expectOne('/api/books').flush(
      { errors: { Title: ['This title already exists.'] } },
      { status: 400, statusText: 'Bad Request' },
    );
    expect(page.submitError).toBe('This title already exists.');
    expect(page.submitting).toBeFalse();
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
    expect(page.createdLoan?.id).toBe(11);
    page.useCreatedLoanId();
    expect(page.returnForm.controls.loanId.value).toBe(11);
  });

  it('returns a manually entered loan ID without requesting a loan list', () => {
    const page = TestBed.createComponent(LoansPage).componentInstance;
    page.returnForm.setValue({ loanId: 11, returnedAt: '2026-01-04T10:30' });
    page.returnLoan();
    const request = http.expectOne('/api/loans/11/return');
    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual({ returnedAt: new Date(2026, 0, 4, 10, 30).toISOString() });
    request.flush({ id: 11, bookId: 1, borrowerId: 2, borrowedAt: '', returnedAt: '2026-01-04T00:00:00Z' });
    http.expectOne('/api/books').flush([]);
    http.expectOne('/api/borrowers').flush([]);
    expect(page.returnedLoan?.id).toBe(11);
    http.expectNone('/api/loans');
  });

  it('rejects fractional loan IDs and invalid dates without sending requests', () => {
    const page = TestBed.createComponent(LoansPage).componentInstance;
    page.returnForm.setValue({ loanId: 1.5, returnedAt: '2026-01-04T10:30' });
    page.returnLoan();
    expect(page.returnForm.invalid).toBeTrue();
    page.borrowForm.setValue({ bookId: 1, borrowerId: 2, borrowedAt: 'not-a-date' });
    page.borrow();
    expect(page.borrowForm.controls.borrowedAt.invalid).toBeTrue();
    http.expectNone((request) => request.url.startsWith('/api/loans'));
  });

  it('aligns loan buttons and card heights with unequal feedback, while stacking on mobile', () => {
    const fixture = TestBed.createComponent(LoansPage);
    fixture.detectChanges();
    http.expectOne('/api/books').flush([]);
    http.expectOne('/api/borrowers').flush([]);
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
