using LibraryApp.Service.Data;

namespace LibraryApp.Service.Business;

public interface IInsightsService
{
    Task<IReadOnlyList<BookRanking>> MostBorrowedBooksAsync(int limit, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BorrowerRanking>> TopBorrowersAsync(DateTime? from, DateTime? to, int limit, CancellationToken cancellationToken = default);
    Task<ReadingPaceDetails> ReadingPaceAsync(int loanId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BookRanking>> RelatedBooksAsync(int bookId, int limit, CancellationToken cancellationToken = default);
}

public sealed class InsightsService(ILibraryRepository repository) : IInsightsService
{
    public async Task<IReadOnlyList<BookRanking>> MostBorrowedBooksAsync(int limit, CancellationToken cancellationToken = default)
    {
        BusinessValidation.ValidLimit(limit);
        return await repository.MostBorrowedBooksAsync(limit, cancellationToken);
    }

    public async Task<IReadOnlyList<BorrowerRanking>> TopBorrowersAsync(DateTime? from, DateTime? to, int limit,
        CancellationToken cancellationToken = default)
    {
        BusinessValidation.ValidLimit(limit);
        var fromTime = BusinessValidation.RequiredTime(from, "From");
        var toTime = BusinessValidation.RequiredTime(to, "To");
        if (fromTime >= toTime) throw LibraryBusinessException.Invalid("From must be before to.");
        return await repository.TopBorrowersAsync(fromTime, toTime, limit, cancellationToken);
    }

    public async Task<ReadingPaceDetails> ReadingPaceAsync(int loanId, CancellationToken cancellationToken = default)
    {
        BusinessValidation.PositiveId(loanId);
        var loan = await repository.GetLoanWithBookAsync(loanId, cancellationToken) ?? throw LibraryBusinessException.Missing("Loan");
        if (loan.ReturnedAt is not DateTime returnedAt) throw LibraryBusinessException.Conflict("Reading pace requires a returned loan.");
        return new ReadingPaceDetails(loan.Id, loan.BorrowerId, loan.BookId, (returnedAt - loan.BorrowedAt).TotalDays,
            ReadingPaceCalculator.Calculate(loan.Book.PageCount, loan.BorrowedAt, returnedAt));
    }

    public async Task<IReadOnlyList<BookRanking>> RelatedBooksAsync(int bookId, int limit, CancellationToken cancellationToken = default)
    {
        BusinessValidation.PositiveId(bookId);
        BusinessValidation.ValidLimit(limit);
        if (!await repository.BookExistsAsync(bookId, cancellationToken)) throw LibraryBusinessException.Missing("Book");
        return await repository.RelatedBooksAsync(bookId, limit, cancellationToken);
    }
}
