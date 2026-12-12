using LibraryApp.Service.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace LibraryApp.Service.Business;

public interface ILendingService
{
    Task<LoanDetails> BorrowAsync(int bookId, int borrowerId, DateTime? borrowedAt, CancellationToken cancellationToken = default);
    Task<LoanDetails> ReturnAsync(int loanId, DateTime? returnedAt, CancellationToken cancellationToken = default);
}

public sealed class LendingService(LibraryDbContext db) : ILendingService
{
    public async Task<LoanDetails> BorrowAsync(int bookId, int borrowerId, DateTime? borrowedAt, CancellationToken cancellationToken = default)
    {
        BusinessValidation.PositiveId(bookId);
        BusinessValidation.PositiveId(borrowerId);
        var borrowTime = BusinessValidation.RequiredTime(borrowedAt, "Borrow time");
        if (!await db.Books.AnyAsync(book => book.Id == bookId, cancellationToken)) throw LibraryBusinessException.Missing("Book");
        if (!await db.Borrowers.AnyAsync(borrower => borrower.Id == borrowerId, cancellationToken)) throw LibraryBusinessException.Missing("Borrower");
        if (await db.Loans.AnyAsync(loan => loan.BookId == bookId && loan.ReturnedAt == null, cancellationToken))
            throw LibraryBusinessException.Conflict("Book is already on loan.");
        var loan = new Loan { BookId = bookId, BorrowerId = borrowerId, BorrowedAt = borrowTime };
        db.Loans.Add(loan);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            // The filtered unique index also protects against simultaneous borrow requests.
            throw LibraryBusinessException.Conflict("Book is already on loan.", exception);
        }
        return ToDetails(loan);
    }

    public async Task<LoanDetails> ReturnAsync(int loanId, DateTime? returnedAt, CancellationToken cancellationToken = default)
    {
        BusinessValidation.PositiveId(loanId);
        var returnTime = BusinessValidation.RequiredTime(returnedAt, "Return time");
        var loan = await db.Loans.SingleOrDefaultAsync(loan => loan.Id == loanId, cancellationToken)
            ?? throw LibraryBusinessException.Missing("Loan");
        if (loan.ReturnedAt is not null) throw LibraryBusinessException.Conflict("Loan has already been returned.");
        if (returnTime <= loan.BorrowedAt) throw LibraryBusinessException.Invalid("Return time must be after borrow time.");
        loan.ReturnedAt = returnTime;
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw LibraryBusinessException.Conflict("Loan was changed by another return request.", exception);
        }
        return ToDetails(loan);
    }

    private static LoanDetails ToDetails(Loan loan) => new(loan.Id, loan.BookId, loan.BorrowerId, loan.BorrowedAt, loan.ReturnedAt);
}
