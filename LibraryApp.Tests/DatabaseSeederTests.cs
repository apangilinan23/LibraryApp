using Google.Protobuf.WellKnownTypes;
using LibraryApp.Contracts;
using LibraryApp.Service.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace LibraryApp.Tests;

[Trait("Category", "Integration")]
public sealed class DatabaseSeederTests
{
    [Fact]
    public async Task SeedCreatesConnectedDataForAllInsightsAndAvailability()
    {
        await using var app = new TestApplication();
        var duneId = 0;
        var readerId = 0;
        var loanId = 0;
        await app.WithDatabase(async db =>
        {
            Assert.True(await DatabaseSeeder.SeedAsync(db, NullLogger.Instance));
            db.ChangeTracker.Clear();
            var books = await db.Books.ToListAsync();
            var borrowers = await db.Borrowers.ToListAsync();
            var loans = await db.Loans.Include(loan => loan.Book).Include(loan => loan.Borrower).ToListAsync();
            Assert.Equal(5, books.Count);
            Assert.Equal(3, borrowers.Count);
            Assert.Equal(10, loans.Count);
            Assert.All(loans, loan =>
            {
                Assert.Contains(books, book => book.Id == loan.BookId);
                Assert.Contains(borrowers, borrower => borrower.Id == loan.BorrowerId);
                Assert.NotNull(loan.Book);
                Assert.NotNull(loan.Borrower);
                Assert.Equal(DateTimeKind.Utc, loan.BorrowedAt.Kind);
                Assert.True(loan.ReturnedAt is null || loan.ReturnedAt > loan.BorrowedAt);
            });
            var active = loans.Where(loan => loan.ReturnedAt is null).ToArray();
            Assert.Equal(2, active.Length);
            Assert.Equal(active.Length, active.Select(loan => loan.BookId).Distinct().Count());
            var dune = books.Single(book => book.Title == "Dune");
            var reader = borrowers.Single(borrower => borrower.Name == "Demo Reader One");
            duneId = dune.Id;
            readerId = reader.Id;
            loanId = loans.Single(loan => loan.BookId == duneId && loan.BorrowerId == readerId).Id;
        });
        var rankings = await app.Rpc.MostBorrowedBooksAsync(new LimitRequest { Limit = 10 });
        Assert.Equal(4, rankings.Books.Count);
        Assert.Equal(duneId, rankings.Books[0].BookId);
        Assert.Equal(3, rankings.Books[0].BorrowCount);
        var pace = await app.Rpc.ReadingPaceAsync(new IdRequest { Id = loanId });
        Assert.Equal(readerId, pace.BorrowerId);
        Assert.Equal(100, pace.PagesPerDay);
        var related = await app.Rpc.RelatedBooksAsync(new RelatedBooksRequest { BookId = duneId, Limit = 10 });
        Assert.Equal("Foundation", related.Books[0].Title);
        Assert.Equal(3, related.Books[0].BorrowCount);
        var borrowers = await app.Rpc.TopBorrowersAsync(new TimeFrameRequest
        {
            From = Timestamp.FromDateTime(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)),
            To = Timestamp.FromDateTime(new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc)),
            Limit = 10
        });
        Assert.Equal(readerId, borrowers.Borrowers[0].BorrowerId);
        Assert.Equal(new[] { 4, 3, 3 }, borrowers.Borrowers.Select(borrower => borrower.BorrowCount));
        var inventory = await app.Rpc.GetBooksAsync(new Empty());
        Assert.False(inventory.Books.Single(book => book.Title == "Foundation").IsAvailable);
        Assert.False(inventory.Books.Single(book => book.Title == "The Hobbit").IsAvailable);
        Assert.True(inventory.Books.Single(book => book.Title == "Pride and Prejudice").IsAvailable);
    }

    [Fact]
    public async Task RunningSeederTwiceDoesNotDuplicateOrChangeRecords()
    {
        await using var app = new TestApplication();
        await app.WithDatabase(async db => Assert.True(await DatabaseSeeder.SeedAsync(db, NullLogger.Instance)));
        await app.WithDatabase(async db =>
        {
            var before = await db.Loans.OrderBy(loan => loan.Id).Select(loan => new
            {
                loan.Id, loan.BookId, loan.BorrowerId, loan.BorrowedAt, loan.ReturnedAt
            }).ToArrayAsync();
            Assert.False(await DatabaseSeeder.SeedAsync(db, NullLogger.Instance));
            var after = await db.Loans.OrderBy(loan => loan.Id).Select(loan => new
            {
                loan.Id, loan.BookId, loan.BorrowerId, loan.BorrowedAt, loan.ReturnedAt
            }).ToArrayAsync();
            Assert.Equal(before, after);
            Assert.Equal(5, await db.Books.CountAsync());
            Assert.Equal(3, await db.Borrowers.CountAsync());
        });
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ExistingDataInEitherParentTableIsPreserved(bool existingBook)
    {
        await using var app = new TestApplication();
        await app.WithDatabase(async db =>
        {
            if (existingBook)
                db.Books.Add(new Book { Title = "Existing Book", Author = "Existing Author", PageCount = 120 });
            else
                db.Borrowers.Add(new Borrower { Name = "Existing Borrower" });
            await db.SaveChangesAsync();
            Assert.False(await DatabaseSeeder.SeedAsync(db, NullLogger.Instance));
            Assert.Empty(await db.Loans.ToListAsync());
            if (existingBook)
            {
                Assert.Equal("Existing Book", (await db.Books.SingleAsync()).Title);
                Assert.Empty(await db.Borrowers.ToListAsync());
            }
            else
            {
                Assert.Equal("Existing Borrower", (await db.Borrowers.SingleAsync()).Name);
                Assert.Empty(await db.Books.ToListAsync());
            }
        });
    }
}
