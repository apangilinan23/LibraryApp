using System.Data;
using LibraryApp.Service.Business;
using Microsoft.EntityFrameworkCore;

namespace LibraryApp.Service.Data;

public sealed class EfLibraryRepository(LibraryDbContext db) : ILibraryRepository
{
    public void AddBook(Book book) => db.Books.Add(book);
    public void AddBorrower(Borrower borrower) => db.Borrowers.Add(borrower);
    public void AddLoan(Loan loan) => db.Loans.Add(loan);
    public void RemoveBook(Book book) => db.Books.Remove(book);
    public void RemoveBorrower(Borrower borrower) => db.Borrowers.Remove(borrower);
    public void RemoveLoan(Loan loan) => db.Loans.Remove(loan);
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => db.SaveChangesAsync(cancellationToken);

    public async Task<IReadOnlyList<BookDetails>> GetBooksAsync(CancellationToken cancellationToken = default) =>
        await db.Books.AsNoTracking().OrderBy(book => book.Id).Select(book => new BookDetails(
            book.Id, book.Title, book.Author, book.PageCount, !book.Loans.Any(loan => loan.ReturnedAt == null)))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<BorrowerDetails>> GetBorrowersAsync(CancellationToken cancellationToken = default) =>
        await db.Borrowers.AsNoTracking().OrderBy(borrower => borrower.Id)
            .Select(borrower => new BorrowerDetails(borrower.Id, borrower.Name)).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<LoanDetails>> GetLoansAsync(CancellationToken cancellationToken = default) =>
        await db.Loans.AsNoTracking().OrderBy(loan => loan.Id)
            .Select(loan => new LoanDetails(loan.Id, loan.BookId, loan.BorrowerId, loan.BorrowedAt, loan.ReturnedAt))
            .ToListAsync(cancellationToken);

    public Task<Book?> FindBookAsync(int bookId, CancellationToken cancellationToken = default) =>
        db.Books.SingleOrDefaultAsync(book => book.Id == bookId, cancellationToken);

    public Task<Borrower?> FindBorrowerAsync(int borrowerId, CancellationToken cancellationToken = default) =>
        db.Borrowers.SingleOrDefaultAsync(borrower => borrower.Id == borrowerId, cancellationToken);

    public Task<bool> HasBookLoansAsync(int bookId, CancellationToken cancellationToken = default) =>
        db.Loans.AnyAsync(loan => loan.BookId == bookId, cancellationToken);

    public Task<bool> HasBorrowerLoansAsync(int borrowerId, CancellationToken cancellationToken = default) =>
        db.Loans.AnyAsync(loan => loan.BorrowerId == borrowerId, cancellationToken);

    public Task<bool> BookExistsAsync(int bookId, CancellationToken cancellationToken = default) =>
        db.Books.AnyAsync(book => book.Id == bookId, cancellationToken);

    public Task<bool> BorrowerExistsAsync(int borrowerId, CancellationToken cancellationToken = default) =>
        db.Borrowers.AnyAsync(borrower => borrower.Id == borrowerId, cancellationToken);

    public Task<bool> HasActiveLoanAsync(int bookId, CancellationToken cancellationToken = default) =>
        db.Loans.AnyAsync(loan => loan.BookId == bookId && loan.ReturnedAt == null, cancellationToken);

    public Task<Loan?> FindLoanAsync(int loanId, CancellationToken cancellationToken = default) =>
        db.Loans.SingleOrDefaultAsync(loan => loan.Id == loanId, cancellationToken);

    public Task<Loan?> GetLoanWithBookAsync(int loanId, CancellationToken cancellationToken = default) =>
        db.Loans.AsNoTracking().Include(loan => loan.Book).SingleOrDefaultAsync(loan => loan.Id == loanId, cancellationToken);

    public async Task<IReadOnlyList<BookRanking>> MostBorrowedBooksAsync(int limit, CancellationToken cancellationToken = default) =>
        await db.Books.AsNoTracking().Where(book => book.Loans.Any())
            .OrderByDescending(book => book.Loans.Count).ThenBy(book => book.Id).Take(limit)
            .Select(book => new BookRanking(book.Id, book.Title, book.Loans.Count)).ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<BorrowerRanking>> TopBorrowersAsync(DateTime from, DateTime to, int limit,
        CancellationToken cancellationToken = default) =>
        await db.Borrowers.AsNoTracking()
            .Where(borrower => borrower.Loans.Any(loan => loan.BorrowedAt >= from && loan.BorrowedAt < to))
            .OrderByDescending(borrower => borrower.Loans.Count(loan => loan.BorrowedAt >= from && loan.BorrowedAt < to))
            .ThenBy(borrower => borrower.Id).Take(limit)
            .Select(borrower => new BorrowerRanking(borrower.Id, borrower.Name,
                borrower.Loans.Count(loan => loan.BorrowedAt >= from && loan.BorrowedAt < to)))
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<BookRanking>> RelatedBooksAsync(int bookId, int limit, CancellationToken cancellationToken = default)
    {
        var readers = db.Loans.Where(loan => loan.BookId == bookId).Select(loan => loan.BorrowerId).Distinct();
        return await db.Books.AsNoTracking().Where(book => book.Id != bookId)
            .Select(book => new
            {
                book.Id, book.Title,
                BorrowCount = book.Loans.Where(loan => readers.Contains(loan.BorrowerId))
                    .Select(loan => loan.BorrowerId).Distinct().Count()
            }).Where(book => book.BorrowCount > 0)
            .OrderByDescending(book => book.BorrowCount).ThenBy(book => book.Id).Take(limit)
            .Select(book => new BookRanking(book.Id, book.Title, book.BorrowCount)).ToListAsync(cancellationToken);
    }

    public async Task<bool> TrySeedAsync(IReadOnlyList<Book> books, IReadOnlyList<Borrower> borrowers, IReadOnlyList<Loan> loans,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        if (await db.Books.AnyAsync(cancellationToken) || await db.Borrowers.AnyAsync(cancellationToken)
            || await db.Loans.AnyAsync(cancellationToken)) return false;
        db.Books.AddRange(books);
        db.Borrowers.AddRange(borrowers);
        db.Loans.AddRange(loans);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }
}
