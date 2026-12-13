export interface Book {
  id: number;
  title: string;
  author: string;
  pageCount: number;
  isAvailable: boolean;
}

export interface CreateBookRequest {
  title: string;
  author: string;
  pageCount: number;
}

export interface Borrower {
  id: number;
  name: string;
}

export interface CreateBorrowerRequest {
  name: string;
}

export interface Loan {
  id: number;
  bookId: number;
  borrowerId: number;
  borrowedAt: string;
  returnedAt: string | null;
}

export interface CreateLoanRequest {
  bookId: number;
  borrowerId: number;
  borrowedAt: string;
}

export interface ReturnLoanRequest {
  returnedAt: string;
}

export interface MostBorrowedBook {
  bookId: number;
  title: string;
  borrowCount: number;
}

export interface TopBorrower {
  borrowerId: number;
  name: string;
  borrowCount: number;
}

export interface ReadingPace {
  loanId: number;
  borrowerId: number;
  bookId: number;
  days: number;
  pagesPerDay: number;
}

export interface RelatedBook {
  bookId: number;
  title: string;
  borrowCount: number;
}
