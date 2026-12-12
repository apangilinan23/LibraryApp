using LibraryApp.Service.Business;
using LibraryApp.Service.Data;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace LibraryApp.Tests;

public sealed class BusinessServicesTests
{
    private static readonly DateTime Start = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    [Fact]
    [Trait("Category", "Integration")]
    public async Task BusinessServicesSupportLendingFlowWithoutGrpcMessages()
    {
        await using var app = new TestApplication();
        await app.WithDatabase(async db =>
        {
            IBookService books = new BookService(db);
            IBorrowerService borrowers = new BorrowerService(db);
            ILendingService lending = new LendingService(db);
            IInsightsService insights = new InsightsService(db);
            var book = await books.CreateAsync(" Dune ", " Frank Herbert ", 300);
            var borrower = await borrowers.CreateAsync(" Demo Reader ");
            Assert.Equal("Dune", book.Title);
            Assert.Equal("Frank Herbert", book.Author);
            Assert.Equal("Demo Reader", borrower.Name);
            var loan = await lending.BorrowAsync(book.Id, borrower.Id, Start);
            Assert.Equal(book.Id, loan.BookId);
            Assert.Equal(borrower.Id, loan.BorrowerId);
            Assert.Equal(Start, loan.BorrowedAt);
            Assert.Null(loan.ReturnedAt);
            Assert.False(Assert.Single(await books.GetAsync()).IsAvailable);
            var conflict = await Assert.ThrowsAsync<LibraryBusinessException>(() => lending.BorrowAsync(book.Id, borrower.Id, Start));
            Assert.Equal(BusinessErrorKind.Conflict, conflict.Kind);
            Assert.Equal("Book is already on loan.", conflict.Message);
            var returned = await lending.ReturnAsync(loan.Id, Start.AddDays(3));
            Assert.Equal(Start.AddDays(3), returned.ReturnedAt);
            Assert.True(Assert.Single(await books.GetAsync()).IsAvailable);
            var pace = await insights.ReadingPaceAsync(loan.Id);
            Assert.Equal(borrower.Id, pace.BorrowerId);
            Assert.Equal(3, pace.Days);
            Assert.Equal(100, pace.PagesPerDay);
            Assert.Equal(1, Assert.Single(await insights.MostBorrowedBooksAsync(10)).BorrowCount);
            var top = Assert.Single(await insights.TopBorrowersAsync(Start, Start.AddMonths(1), 10));
            Assert.Equal(borrower.Id, top.BorrowerId);
            Assert.Equal(1, top.BorrowCount);
            Assert.Empty(await insights.RelatedBooksAsync(book.Id, 10));
        });
    }

    [Fact]
    [Trait("Category", "Integration")]
    public async Task MissingBookProducesBusinessErrorWithoutInsertingLoan()
    {
        await using var app = new TestApplication();
        await app.WithDatabase(async db =>
        {
            var error = await Assert.ThrowsAsync<LibraryBusinessException>(() => new LendingService(db).BorrowAsync(999, 1, Start));
            Assert.Equal(BusinessErrorKind.NotFound, error.Kind);
            Assert.Equal("Book was not found.", error.Message);
            Assert.Equal(0, await db.Loans.CountAsync());
        });
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    [Trait("Category", "Unit")]
    public async Task InvalidReportLimitProducesBusinessErrorBeforeDatabaseAccess(int limit)
    {
        using var db = new LibraryDbContext(new DbContextOptionsBuilder<LibraryDbContext>().Options);
        var error = await Assert.ThrowsAsync<LibraryBusinessException>(() => new InsightsService(db).MostBorrowedBooksAsync(limit));
        Assert.Equal(BusinessErrorKind.InvalidInput, error.Kind);
        Assert.Equal("Limit must be between 1 and 100.", error.Message);
    }
}
