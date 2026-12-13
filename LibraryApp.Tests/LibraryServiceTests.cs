using LibraryApp.Service.Business;
using LibraryApp.Service.Data;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

namespace LibraryApp.Tests;

[Trait("Category", "Unit")]
public sealed class LibraryServiceTests
{
    private static readonly DateTime Start = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private readonly Mock<ILibraryRepository> repository = new(MockBehavior.Strict);

    private void AvailableBook(bool active = false)
    {
        repository.Setup(store => store.BookExistsAsync(1, CancellationToken.None)).ReturnsAsync(true);
        repository.Setup(store => store.BorrowerExistsAsync(2, CancellationToken.None)).ReturnsAsync(true);
        repository.Setup(store => store.HasActiveLoanAsync(1, CancellationToken.None)).ReturnsAsync(active);
    }

    [Fact]
    public async Task BorrowPersistsTheRequestedRelationshipAndReturnsGeneratedIdentity()
    {
        AvailableBook();
        repository.Setup(store => store.AddLoan(It.Is<Loan>(loan => loan.BookId == 1 && loan.BorrowerId == 2 && loan.BorrowedAt == Start && loan.ReturnedAt == null)))
            .Callback<Loan>(loan => loan.Id = 7);
        repository.Setup(store => store.SaveChangesAsync(CancellationToken.None)).ReturnsAsync(1);
        var loan = await new LendingService(repository.Object).BorrowAsync(1, 2, Start);
        Assert.Equal(new LoanDetails(7, 1, 2, Start, null), loan);
        repository.Verify(store => store.AddLoan(It.IsAny<Loan>()), Times.Once);
        repository.Verify(store => store.SaveChangesAsync(CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task UnavailableBookCannotCreateAnotherLoan()
    {
        AvailableBook(active: true);
        var error = await Assert.ThrowsAsync<LibraryBusinessException>(() => new LendingService(repository.Object).BorrowAsync(1, 2, Start));
        Assert.Equal(BusinessErrorKind.Conflict, error.Kind);
        Assert.Equal("Book is already on loan.", error.Message);
        repository.Verify(store => store.AddLoan(It.IsAny<Loan>()), Times.Never);
        repository.Verify(store => store.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(true, "Book was not found.")]
    [InlineData(false, "Borrower was not found.")]
    public async Task MissingParentCannotCreateLoan(bool missingBook, string message)
    {
        repository.Setup(store => store.BookExistsAsync(1, CancellationToken.None)).ReturnsAsync(!missingBook);
        if (!missingBook) repository.Setup(store => store.BorrowerExistsAsync(2, CancellationToken.None)).ReturnsAsync(false);
        var error = await Assert.ThrowsAsync<LibraryBusinessException>(() => new LendingService(repository.Object).BorrowAsync(1, 2, Start));
        Assert.Equal(BusinessErrorKind.NotFound, error.Kind);
        Assert.Equal(message, error.Message);
        repository.Verify(store => store.AddLoan(It.IsAny<Loan>()), Times.Never);
        repository.Verify(store => store.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ReturnPersistsTheReturnTime()
    {
        var loan = new Loan { Id = 7, BookId = 1, BorrowerId = 2, BorrowedAt = Start };
        repository.Setup(store => store.FindLoanAsync(7, CancellationToken.None)).ReturnsAsync(loan);
        repository.Setup(store => store.SaveChangesAsync(CancellationToken.None)).ReturnsAsync(1);
        var returned = await new LendingService(repository.Object).ReturnAsync(7, Start.AddDays(3));
        Assert.Equal(new LoanDetails(7, 1, 2, Start, Start.AddDays(3)), returned);
        Assert.Equal(Start.AddDays(3), loan.ReturnedAt);
        repository.Verify(store => store.SaveChangesAsync(CancellationToken.None), Times.Once);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-24)]
    public async Task ReturnAtOrBeforeBorrowTimeDoesNotPersist(int hours)
    {
        repository.Setup(store => store.FindLoanAsync(7, CancellationToken.None))
            .ReturnsAsync(new Loan { Id = 7, BorrowedAt = Start });
        var error = await Assert.ThrowsAsync<LibraryBusinessException>(() => new LendingService(repository.Object).ReturnAsync(7, Start.AddHours(hours)));
        Assert.Equal(BusinessErrorKind.InvalidInput, error.Kind);
        repository.Verify(store => store.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ReturnedLoanCannotBeReturnedAgain()
    {
        repository.Setup(store => store.FindLoanAsync(7, CancellationToken.None))
            .ReturnsAsync(new Loan { Id = 7, BorrowedAt = Start, ReturnedAt = Start.AddDays(1) });
        var error = await Assert.ThrowsAsync<LibraryBusinessException>(() => new LendingService(repository.Object).ReturnAsync(7, Start.AddDays(2)));
        Assert.Equal(BusinessErrorKind.Conflict, error.Kind);
        repository.Verify(store => store.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ConcurrentReturnFailureBecomesBusinessConflict()
    {
        repository.Setup(store => store.FindLoanAsync(7, CancellationToken.None)).ReturnsAsync(new Loan { Id = 7, BorrowedAt = Start });
        var failure = new DbUpdateConcurrencyException("Concurrent update.");
        repository.Setup(store => store.SaveChangesAsync(CancellationToken.None)).ThrowsAsync(failure);
        var error = await Assert.ThrowsAsync<LibraryBusinessException>(() => new LendingService(repository.Object).ReturnAsync(7, Start.AddDays(2)));
        Assert.Equal(BusinessErrorKind.Conflict, error.Kind);
        Assert.Same(failure, error.InnerException);
    }

    [Fact]
    public async Task LoansCanBeListedRetrievedAndDeleted()
    {
        var loan = new Loan { Id = 7, BookId = 1, BorrowerId = 2, BorrowedAt = Start };
        var details = new LoanDetails(7, 1, 2, Start, null);
        repository.Setup(store => store.GetLoansAsync(CancellationToken.None)).ReturnsAsync(new[] { details });
        repository.Setup(store => store.FindLoanAsync(7, CancellationToken.None)).ReturnsAsync(loan);
        repository.Setup(store => store.FindLoanAsync(8, CancellationToken.None)).ReturnsAsync((Loan?)null);
        repository.Setup(store => store.RemoveLoan(loan));
        repository.Setup(store => store.SaveChangesAsync(CancellationToken.None)).ReturnsAsync(1);
        var service = new LendingService(repository.Object);
        Assert.Equal(details, Assert.Single(await service.GetAsync()));
        Assert.Equal(details, await service.GetAsync(7));
        await service.DeleteAsync(7);
        repository.Verify(store => store.RemoveLoan(loan), Times.Once);
        repository.Verify(store => store.SaveChangesAsync(CancellationToken.None), Times.Once);
        var missing = await Assert.ThrowsAsync<LibraryBusinessException>(() => service.GetAsync(8));
        Assert.Equal(BusinessErrorKind.NotFound, missing.Kind);
        var invalid = await Assert.ThrowsAsync<LibraryBusinessException>(() => service.DeleteAsync(0));
        Assert.Equal(BusinessErrorKind.InvalidInput, invalid.Kind);
    }

    [Fact]
    public async Task DeletingLoanChangedByAnotherRequestReturnsConflict()
    {
        var loan = new Loan { Id = 7, BorrowedAt = Start };
        repository.Setup(store => store.FindLoanAsync(7, CancellationToken.None)).ReturnsAsync(loan);
        repository.Setup(store => store.RemoveLoan(loan));
        repository.Setup(store => store.SaveChangesAsync(CancellationToken.None)).ThrowsAsync(new DbUpdateConcurrencyException());
        var error = await Assert.ThrowsAsync<LibraryBusinessException>(() => new LendingService(repository.Object).DeleteAsync(7));
        Assert.Equal(BusinessErrorKind.Conflict, error.Kind);
    }

    [Fact]
    public async Task ReadingPaceUsesReturnedBookAndFractionalDays()
    {
        repository.Setup(store => store.GetLoanWithBookAsync(7, CancellationToken.None)).ReturnsAsync(new Loan
        {
            Id = 7, BookId = 1, BorrowerId = 2, Book = new Book { PageCount = 300 }, BorrowedAt = Start, ReturnedAt = Start.AddHours(36)
        });
        var pace = await new InsightsService(repository.Object).ReadingPaceAsync(7);
        Assert.Equal(new ReadingPaceDetails(7, 2, 1, 1.5, 200), pace);
    }

    [Theory]
    [InlineData(true, BusinessErrorKind.NotFound)]
    [InlineData(false, BusinessErrorKind.Conflict)]
    public async Task MissingOrUnreturnedLoanHasNoReadingPace(bool missing, BusinessErrorKind kind)
    {
        repository.Setup(store => store.GetLoanWithBookAsync(7, CancellationToken.None))
            .ReturnsAsync(missing ? null : new Loan { Id = 7, BorrowedAt = Start });
        var error = await Assert.ThrowsAsync<LibraryBusinessException>(() => new InsightsService(repository.Object).ReadingPaceAsync(7));
        Assert.Equal(kind, error.Kind);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public async Task InvalidReportLimitDoesNotQueryPersistence(int limit)
    {
        var error = await Assert.ThrowsAsync<LibraryBusinessException>(() => new InsightsService(repository.Object).MostBorrowedBooksAsync(limit));
        Assert.Equal(BusinessErrorKind.InvalidInput, error.Kind);
        repository.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task InvalidTimeFrameDoesNotQueryPersistence(int days)
    {
        var error = await Assert.ThrowsAsync<LibraryBusinessException>(() => new InsightsService(repository.Object).TopBorrowersAsync(Start, Start.AddDays(days), 10));
        Assert.Equal(BusinessErrorKind.InvalidInput, error.Kind);
        repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task BorrowerReportPassesTheExactTimeFrameLimitAndCancellation()
    {
        using var cancellation = new CancellationTokenSource();
        var rankings = new[] { new BorrowerRanking(2, "Demo Reader", 3) };
        repository.Setup(store => store.TopBorrowersAsync(Start, Start.AddMonths(1), 2, cancellation.Token)).ReturnsAsync(rankings);
        var result = await new InsightsService(repository.Object).TopBorrowersAsync(Start, Start.AddMonths(1), 2, cancellation.Token);
        Assert.Equal(rankings, result);
        repository.Verify(store => store.TopBorrowersAsync(Start, Start.AddMonths(1), 2, cancellation.Token), Times.Once);
    }

    [Fact]
    public async Task UnknownBookCannotQueryRelatedBooks()
    {
        repository.Setup(store => store.BookExistsAsync(999, CancellationToken.None)).ReturnsAsync(false);
        var error = await Assert.ThrowsAsync<LibraryBusinessException>(() => new InsightsService(repository.Object).RelatedBooksAsync(999, 10));
        Assert.Equal(BusinessErrorKind.NotFound, error.Kind);
        repository.Verify(store => store.RelatedBooksAsync(It.IsAny<int>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
