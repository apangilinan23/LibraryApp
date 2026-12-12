using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using LibraryApp.Contracts;
using LibraryApp.Service.Data;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace LibraryApp.Tests;

[Trait("Category", "Integration")]
public sealed class LibraryServiceTests
{
    private static readonly DateTime Start = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private static Timestamp At(int day) => Timestamp.FromDateTime(Start.AddDays(day));

    private static Task Seed(TestApplication app) => app.WithDatabase(async db =>
    {
        db.Books.AddRange(
            new Book { Id = 1, Title = "Dune", Author = "Frank Herbert", PageCount = 300 },
            new Book { Id = 2, Title = "Foundation", Author = "Isaac Asimov", PageCount = 200 },
            new Book { Id = 3, Title = "Unborrowed", Author = "Author", PageCount = 100 });
        db.Borrowers.AddRange(new Borrower { Id = 1, Name = "Alice" }, new Borrower { Id = 2, Name = "Bob" });
        db.Loans.AddRange(
            new Loan { Id = 1, BookId = 1, BorrowerId = 1, BorrowedAt = Start, ReturnedAt = Start.AddDays(3) },
            new Loan { Id = 2, BookId = 1, BorrowerId = 2, BorrowedAt = Start.AddDays(3), ReturnedAt = Start.AddDays(4) },
            new Loan { Id = 3, BookId = 2, BorrowerId = 1, BorrowedAt = Start.AddDays(1), ReturnedAt = Start.AddDays(2) },
            new Loan { Id = 4, BookId = 2, BorrowerId = 1, BorrowedAt = Start.AddDays(2), ReturnedAt = Start.AddDays(3) });
        await db.SaveChangesAsync();
    });

    [Fact]
    public async Task MostBorrowedOrdersTiesByIdAndExcludesUnborrowedBooks()
    {
        await using var app = new TestApplication();
        await Seed(app);
        var result = await app.Rpc.MostBorrowedBooksAsync(new LimitRequest { Limit = 10 });
        Assert.Equal(new[] { 1, 2 }, result.Books.Select(book => book.BookId));
        Assert.All(result.Books, book => Assert.Equal(2, book.BorrowCount));
        Assert.Single((await app.Rpc.MostBorrowedBooksAsync(new LimitRequest { Limit = 1 })).Books);
    }

    [Fact]
    public async Task TopBorrowersUsesInclusiveFromAndExclusiveTo()
    {
        await using var app = new TestApplication();
        await Seed(app);
        var result = await app.Rpc.TopBorrowersAsync(new TimeFrameRequest { From = At(0), To = At(3), Limit = 10 });
        var borrower = Assert.Single(result.Borrowers);
        Assert.Equal(1, borrower.BorrowerId);
        Assert.Equal(3, borrower.BorrowCount);
    }

    [Fact]
    public async Task RelatedBooksCountsDistinctSharedBorrowersNotRepeatedLoans()
    {
        await using var app = new TestApplication();
        await Seed(app);
        var result = await app.Rpc.RelatedBooksAsync(new RelatedBooksRequest { BookId = 1, Limit = 10 });
        var book = Assert.Single(result.Books);
        Assert.Equal(2, book.BookId);
        Assert.Equal(1, book.BorrowCount);
    }

    [Fact]
    public async Task ReturnedLoanPaceIncludesUserAndElapsedDays()
    {
        await using var app = new TestApplication();
        await Seed(app);
        var pace = await app.Rpc.ReadingPaceAsync(new IdRequest { Id = 1 });
        Assert.Equal(1, pace.BorrowerId);
        Assert.Equal(1, pace.BookId);
        Assert.Equal(3, pace.Days);
        Assert.Equal(100, pace.PagesPerDay);
    }

    [Fact]
    public async Task BorrowAndReturnUpdatesAvailabilityAndAllowsNextLoan()
    {
        await using var app = new TestApplication();
        await Seed(app);
        var loan = await app.Rpc.BorrowBookAsync(new BorrowBookRequest { BookId = 1, BorrowerId = 1, BorrowedAt = At(5) });
        Assert.Null(loan.ReturnedAt);
        Assert.False((await app.Rpc.GetBooksAsync(new Empty())).Books.Single(book => book.Id == 1).IsAvailable);
        var conflict = await Assert.ThrowsAsync<RpcException>(async () =>
            await app.Rpc.BorrowBookAsync(new BorrowBookRequest { BookId = 1, BorrowerId = 2, BorrowedAt = At(5) }));
        Assert.Equal(StatusCode.FailedPrecondition, conflict.StatusCode);
        var returned = await app.Rpc.ReturnBookAsync(new ReturnBookRequest { LoanId = loan.Id, ReturnedAt = At(6) });
        Assert.Equal(At(6), returned.ReturnedAt);
        Assert.True((await app.Rpc.GetBooksAsync(new Empty())).Books.Single(book => book.Id == 1).IsAvailable);
        var next = await app.Rpc.BorrowBookAsync(new BorrowBookRequest { BookId = 1, BorrowerId = 2, BorrowedAt = At(7) });
        Assert.NotEqual(loan.Id, next.Id);
    }

    [Fact]
    public async Task UnreturnedLoanHasNoReadingPaceAndCannotReturnTwice()
    {
        await using var app = new TestApplication();
        await Seed(app);
        var loan = await app.Rpc.BorrowBookAsync(new BorrowBookRequest { BookId = 1, BorrowerId = 1, BorrowedAt = At(5) });
        var paceError = await Assert.ThrowsAsync<RpcException>(async () => await app.Rpc.ReadingPaceAsync(new IdRequest { Id = loan.Id }));
        Assert.Equal(StatusCode.FailedPrecondition, paceError.StatusCode);
        var dateError = await Assert.ThrowsAsync<RpcException>(async () =>
            await app.Rpc.ReturnBookAsync(new ReturnBookRequest { LoanId = loan.Id, ReturnedAt = At(5) }));
        Assert.Equal(StatusCode.InvalidArgument, dateError.StatusCode);
        await app.Rpc.ReturnBookAsync(new ReturnBookRequest { LoanId = loan.Id, ReturnedAt = At(6) });
        var duplicate = await Assert.ThrowsAsync<RpcException>(async () =>
            await app.Rpc.ReturnBookAsync(new ReturnBookRequest { LoanId = loan.Id, ReturnedAt = At(7) }));
        Assert.Equal(StatusCode.FailedPrecondition, duplicate.StatusCode);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public async Task InvalidReportLimitsAreRejected(int limit)
    {
        await using var app = new TestApplication();
        var error = await Assert.ThrowsAsync<RpcException>(async () => await app.Rpc.MostBorrowedBooksAsync(new LimitRequest { Limit = limit }));
        Assert.Equal(StatusCode.InvalidArgument, error.StatusCode);
    }

    [Fact]
    public async Task InvalidTimeFrameAndUnknownBookAreRejected()
    {
        await using var app = new TestApplication();
        var timeError = await Assert.ThrowsAsync<RpcException>(async () =>
            await app.Rpc.TopBorrowersAsync(new TimeFrameRequest { From = At(1), To = At(0), Limit = 10 }));
        Assert.Equal(StatusCode.InvalidArgument, timeError.StatusCode);
        var missing = await Assert.ThrowsAsync<RpcException>(async () =>
            await app.Rpc.RelatedBooksAsync(new RelatedBooksRequest { BookId = 999, Limit = 10 }));
        Assert.Equal(StatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task MissingBorrowerCannotCreateLoan()
    {
        await using var app = new TestApplication();
        await Seed(app);
        var error = await Assert.ThrowsAsync<RpcException>(async () =>
            await app.Rpc.BorrowBookAsync(new BorrowBookRequest { BookId = 1, BorrowerId = 999, BorrowedAt = At(5) }));
        Assert.Equal(StatusCode.NotFound, error.StatusCode);
        await app.WithDatabase(async db => Assert.Equal(4, await db.Loans.CountAsync()));
    }

    [Theory]
    [InlineData(true, "Borrow time must be a valid timestamp.")]
    [InlineData(false, "Borrow time is required.")]
    public async Task InvalidOrMissingProtobufTimestampIsRejected(bool malformed, string expectedDetail)
    {
        await using var app = new TestApplication();
        var error = await Assert.ThrowsAsync<RpcException>(async () => await app.Rpc.BorrowBookAsync(new BorrowBookRequest
        {
            BookId = 1, BorrowerId = 1, BorrowedAt = malformed ? new Timestamp { Seconds = long.MaxValue } : null
        }));
        Assert.Equal(StatusCode.InvalidArgument, error.StatusCode);
        Assert.Equal(expectedDetail, error.Status.Detail);
        await app.WithDatabase(async db => Assert.Equal(0, await db.Loans.CountAsync()));
    }

    [Fact]
    public async Task RelationalDatabaseRejectsConcurrentActiveLoansForSameBook()
    {
        await using var app = new TestApplication();
        await Seed(app);
        await app.WithDatabase(async db =>
        {
            db.Loans.Add(new Loan { BookId = 1, BorrowerId = 1, BorrowedAt = Start.AddDays(5) });
            await db.SaveChangesAsync();
            db.Loans.Add(new Loan { BookId = 1, BorrowerId = 2, BorrowedAt = Start.AddDays(5) });
            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        });
    }
}
