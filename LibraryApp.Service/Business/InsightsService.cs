using LibraryApp.Service.Data;
using Microsoft.EntityFrameworkCore;

namespace LibraryApp.Service.Business;

public interface IInsightsService
{
    Task<IReadOnlyList<BookRanking>> MostBorrowedBooksAsync(int limit, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BorrowerRanking>> TopBorrowersAsync(DateTime? from, DateTime? to, int limit, CancellationToken cancellationToken = default);
    Task<ReadingPaceDetails> ReadingPaceAsync(int loanId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BookRanking>> RelatedBooksAsync(int bookId, int limit, CancellationToken cancellationToken = default);
}

public sealed class InsightsService(LibraryDbContext db) : IInsightsService
{
    public async Task<IReadOnlyList<BookRanking>> MostBorrowedBooksAsync(int limit, CancellationToken cancellationToken = default)
    {
        BusinessValidation.ValidLimit(limit);
        return await db.Books.AsNoTracking().Where(book => book.Loans.Any())
            .OrderByDescending(book => book.Loans.Count).ThenBy(book => book.Id).Take(limit)
            .Select(book => new BookRanking(book.Id, book.Title, book.Loans.Count)).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<BorrowerRanking>> TopBorrowersAsync(DateTime? from, DateTime? to, int limit,
        CancellationToken cancellationToken = default)
    {
        BusinessValidation.ValidLimit(limit);
        var fromTime = BusinessValidation.RequiredTime(from, "From");
        var toTime = BusinessValidation.RequiredTime(to, "To");
        if (fromTime >= toTime) throw LibraryBusinessException.Invalid("From must be before to.");
        return await db.Borrowers.AsNoTracking()
            .Where(borrower => borrower.Loans.Any(loan => loan.BorrowedAt >= fromTime && loan.BorrowedAt < toTime))
            .OrderByDescending(borrower => borrower.Loans.Count(loan => loan.BorrowedAt >= fromTime && loan.BorrowedAt < toTime))
            .ThenBy(borrower => borrower.Id).Take(limit)
            .Select(borrower => new BorrowerRanking(borrower.Id, borrower.Name,
                borrower.Loans.Count(loan => loan.BorrowedAt >= fromTime && loan.BorrowedAt < toTime)))
            .ToListAsync(cancellationToken);
    }

    public async Task<ReadingPaceDetails> ReadingPaceAsync(int loanId, CancellationToken cancellationToken = default)
    {
        BusinessValidation.PositiveId(loanId);
        var loan = await db.Loans.AsNoTracking().Include(loan => loan.Book)
            .SingleOrDefaultAsync(loan => loan.Id == loanId, cancellationToken) ?? throw LibraryBusinessException.Missing("Loan");
        if (loan.ReturnedAt is not DateTime returnedAt) throw LibraryBusinessException.Conflict("Reading pace requires a returned loan.");
        return new ReadingPaceDetails(loan.Id, loan.BorrowerId, loan.BookId, (returnedAt - loan.BorrowedAt).TotalDays,
            ReadingPaceCalculator.Calculate(loan.Book.PageCount, loan.BorrowedAt, returnedAt));
    }

    public async Task<IReadOnlyList<BookRanking>> RelatedBooksAsync(int bookId, int limit, CancellationToken cancellationToken = default)
    {
        BusinessValidation.PositiveId(bookId);
        BusinessValidation.ValidLimit(limit);
        if (!await db.Books.AnyAsync(book => book.Id == bookId, cancellationToken)) throw LibraryBusinessException.Missing("Book");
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
}
