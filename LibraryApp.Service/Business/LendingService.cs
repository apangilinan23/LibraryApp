using LibraryApp.Service.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace LibraryApp.Service.Business;

public interface ILendingService
{
    Task<LoanDetails> BorrowAsync(int bookId, int borrowerId, DateTime? borrowedAt, CancellationToken cancellationToken = default);
    Task<LoanDetails> ReturnAsync(int loanId, DateTime? returnedAt, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<LoanDetails>> GetAsync(CancellationToken cancellationToken = default);
    Task<LoanDetails> GetAsync(int id, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public sealed class LendingService(ILibraryRepository repository) : ILendingService
{
    public async Task<LoanDetails> BorrowAsync(int bookId, int borrowerId, DateTime? borrowedAt, CancellationToken cancellationToken = default)
    {
        BusinessValidation.PositiveId(bookId);
        BusinessValidation.PositiveId(borrowerId);
        var borrowTime = BusinessValidation.RequiredTime(borrowedAt, "Borrow time");
        if (!await repository.BookExistsAsync(bookId, cancellationToken)) throw LibraryBusinessException.Missing("Book");
        if (!await repository.BorrowerExistsAsync(borrowerId, cancellationToken)) throw LibraryBusinessException.Missing("Borrower");
        if (await repository.HasActiveLoanAsync(bookId, cancellationToken))
            throw LibraryBusinessException.Conflict("Book is already on loan.");
        var loan = new Loan { BookId = bookId, BorrowerId = borrowerId, BorrowedAt = borrowTime };
        repository.AddLoan(loan);
        try
        {
            await repository.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            // The filtered unique index also protects against simultaneous borrow requests.
            throw LibraryBusinessException.Conflict("Book is already on loan.", exception);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 })
        {
            throw LibraryBusinessException.Conflict("Book or borrower no longer exists.", exception);
        }
        return ToDetails(loan);
    }

    public async Task<LoanDetails> ReturnAsync(int loanId, DateTime? returnedAt, CancellationToken cancellationToken = default)
    {
        BusinessValidation.PositiveId(loanId);
        var returnTime = BusinessValidation.RequiredTime(returnedAt, "Return time");
        var loan = await repository.FindLoanAsync(loanId, cancellationToken) ?? throw LibraryBusinessException.Missing("Loan");
        if (loan.ReturnedAt is not null) throw LibraryBusinessException.Conflict("Loan has already been returned.");
        if (returnTime <= loan.BorrowedAt) throw LibraryBusinessException.Invalid("Return time must be after borrow time.");
        loan.ReturnedAt = returnTime;
        try
        {
            await repository.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw LibraryBusinessException.Conflict("Loan was changed by another return request.", exception);
        }
        return ToDetails(loan);
    }

    public Task<IReadOnlyList<LoanDetails>> GetAsync(CancellationToken cancellationToken = default) =>
        repository.GetLoansAsync(cancellationToken);

    public async Task<LoanDetails> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        BusinessValidation.PositiveId(id);
        var loan = await repository.FindLoanAsync(id, cancellationToken) ?? throw LibraryBusinessException.Missing("Loan");
        return ToDetails(loan);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        BusinessValidation.PositiveId(id);
        var loan = await repository.FindLoanAsync(id, cancellationToken) ?? throw LibraryBusinessException.Missing("Loan");
        repository.RemoveLoan(loan);
        try
        {
            await repository.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw LibraryBusinessException.Conflict("Loan was changed by another request.", exception);
        }
    }

    private static LoanDetails ToDetails(Loan loan) => new(loan.Id, loan.BookId, loan.BorrowerId, loan.BorrowedAt, loan.ReturnedAt);
}
