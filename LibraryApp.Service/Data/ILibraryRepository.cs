using LibraryApp.Service.Business;

namespace LibraryApp.Service.Data;

public interface ILibraryRepository
{
    void AddBook(Book book);
    void AddBorrower(Borrower borrower);
    void AddLoan(Loan loan);
    void RemoveBook(Book book);
    void RemoveBorrower(Borrower borrower);
    void RemoveLoan(Loan loan);
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BookDetails>> GetBooksAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BorrowerDetails>> GetBorrowersAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LoanDetails>> GetLoansAsync(CancellationToken cancellationToken = default);
    Task<Book?> FindBookAsync(int bookId, CancellationToken cancellationToken = default);
    Task<Borrower?> FindBorrowerAsync(int borrowerId, CancellationToken cancellationToken = default);
    Task<bool> HasBookLoansAsync(int bookId, CancellationToken cancellationToken = default);
    Task<bool> HasBorrowerLoansAsync(int borrowerId, CancellationToken cancellationToken = default);
    Task<bool> BookExistsAsync(int bookId, CancellationToken cancellationToken = default);
    Task<bool> BorrowerExistsAsync(int borrowerId, CancellationToken cancellationToken = default);
    Task<bool> HasActiveLoanAsync(int bookId, CancellationToken cancellationToken = default);
    Task<Loan?> FindLoanAsync(int loanId, CancellationToken cancellationToken = default);
    Task<Loan?> GetLoanWithBookAsync(int loanId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BookRanking>> MostBorrowedBooksAsync(int limit, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BorrowerRanking>> TopBorrowersAsync(DateTime from, DateTime to, int limit, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BookRanking>> RelatedBooksAsync(int bookId, int limit, CancellationToken cancellationToken = default);
    Task<bool> TrySeedAsync(IReadOnlyList<Book> books, IReadOnlyList<Borrower> borrowers, IReadOnlyList<Loan> loans,
        CancellationToken cancellationToken = default);
}
