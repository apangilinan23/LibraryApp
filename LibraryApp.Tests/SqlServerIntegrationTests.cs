using LibraryApp.Service.Business;
using LibraryApp.Service.Data;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace LibraryApp.Tests;

[Trait("Category", "Integration")]
public sealed class SqlServerIntegrationTests : IAsyncLifetime
{
    private static readonly DateTime Start = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
    private SqlServerTestDatabase database = null!;
    private LibraryDbContext db = null!;
    private EfLibraryRepository repository = null!;

    public async Task InitializeAsync()
    {
        database = await SqlServerTestDatabase.CreateAsync();
        db = new LibraryDbContext(new DbContextOptionsBuilder<LibraryDbContext>().UseSqlServer(database.ConnectionString).Options);
        repository = new EfLibraryRepository(db);
    }

    public async Task DisposeAsync()
    {
        await db.DisposeAsync();
        await database.DisposeAsync();
    }

    [Fact]
    public async Task EfRepositoryPersistsAndReadsARealBookBorrowerAndLoanFlow()
    {
        var book = new Book { Title = "Dune", Author = "Frank Herbert", PageCount = 412 };
        var borrower = new Borrower { Name = "Integration Reader" };
        repository.AddBook(book);
        repository.AddBorrower(borrower);
        await repository.SaveChangesAsync();

        var loan = new Loan { BookId = book.Id, BorrowerId = borrower.Id, BorrowedAt = Start };
        repository.AddLoan(loan);
        await repository.SaveChangesAsync();

        db.ChangeTracker.Clear();
        Assert.False(Assert.Single(await repository.GetBooksAsync(), item => item.Id == book.Id).IsAvailable);

        var persistedLoan = await repository.FindLoanAsync(loan.Id);
        Assert.NotNull(persistedLoan);
        persistedLoan.ReturnedAt = persistedLoan.BorrowedAt.AddDays(3);
        await repository.SaveChangesAsync();

        db.ChangeTracker.Clear();
        Assert.True(Assert.Single(await repository.GetBooksAsync(), item => item.Id == book.Id).IsAvailable);
    }

    [Fact]
    public async Task SqlServerEnforcesOneActiveLoanPerBook()
    {
        var book = NewBook("The Left Hand of Darkness");
        var (first, second) = (NewReader("First Reader"), NewReader("Second Reader"));
        await SaveAsync(book, first, second);

        db.Loans.Add(new Loan { BookId = book.Id, BorrowerId = first.Id, BorrowedAt = Start });
        await db.SaveChangesAsync();

        db.Loans.Add(new Loan { BookId = book.Id, BorrowerId = second.Id, BorrowedAt = Start.AddMinutes(1) });
        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());

        db.ChangeTracker.Clear();
        Assert.Equal(1, await db.Loans.CountAsync(loan => loan.BookId == book.Id && loan.ReturnedAt == null));
    }

    [Fact]
    public async Task MostBorrowedBooksRanksByLoanCountBreaksTiesByIdAndSkipsUnborrowedBooks()
    {
        var (first, second, third, unborrowed) = (NewBook("First"), NewBook("Second"), NewBook("Third"), NewBook("Never Borrowed"));
        var reader = NewReader("Reader");
        await SaveAsync(first, second, third, unborrowed, reader);
        await LoansAsync((third, reader, 0), (second, reader, 1), (first, reader, 2), (second, reader, 3), (first, reader, 4));

        var all = await repository.MostBorrowedBooksAsync(10);
        Assert.Equal([(first.Id, 2), (second.Id, 2), (third.Id, 1)], all.Select(ranking => (ranking.BookId, ranking.BorrowCount)));

        var limited = await repository.MostBorrowedBooksAsync(2);
        Assert.Equal([first.Id, second.Id], limited.Select(ranking => ranking.BookId));
    }

    [Fact]
    public async Task TopBorrowersCountsOnlyLoansInsideAHalfOpenTimeFrame()
    {
        var book = NewBook("Shared Copy");
        var (steady, edge, outside) = (NewReader("Steady"), NewReader("Edge"), NewReader("Outside"));
        await SaveAsync(book, steady, edge, outside);
        await LoansAsync(
            (book, edge, 5),     // before the frame
            (book, steady, 10),  // exactly at "from": included
            (book, edge, 12),
            (book, steady, 15),
            (book, outside, 20), // exactly at "to": excluded
            (book, edge, 22));   // after the frame

        var rankings = await repository.TopBorrowersAsync(Start.AddDays(10), Start.AddDays(20), 10);

        Assert.Equal([(steady.Id, 2), (edge.Id, 1)], rankings.Select(ranking => (ranking.BorrowerId, ranking.BorrowCount)));
    }

    [Fact]
    public async Task RelatedBooksCountsDistinctCoReadersAndExcludesTheSourceBook()
    {
        var (source, shared, single, unrelated) = (NewBook("Source"), NewBook("Shared"), NewBook("Single"), NewBook("Unrelated"));
        var (avid, casual, stranger) = (NewReader("Avid"), NewReader("Casual"), NewReader("Stranger"));
        await SaveAsync(source, shared, single, unrelated, avid, casual, stranger);
        await LoansAsync(
            (source, avid, 0), (source, avid, 2), (source, casual, 4),
            (shared, avid, 6), (shared, avid, 8), (shared, casual, 10), // avid twice still counts once
            (single, avid, 12),
            (unrelated, stranger, 14));                               // stranger never read the source

        var related = await repository.RelatedBooksAsync(source.Id, 10);

        Assert.Equal([(shared.Id, 2), (single.Id, 1)], related.Select(ranking => (ranking.BookId, ranking.BorrowCount)));
    }

    [Fact]
    public async Task InsightsServiceReadsReadingPaceFromPersistedLoanAndBook()
    {
        var book = NewBook("Paced", pages: 300);
        var reader = NewReader("Pacer");
        await SaveAsync(book, reader);
        var loan = new Loan { BookId = book.Id, BorrowerId = reader.Id, BorrowedAt = Start, ReturnedAt = Start.AddDays(4) };
        db.Loans.Add(loan);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var pace = await new InsightsService(repository).ReadingPaceAsync(loan.Id);

        Assert.Equal(new ReadingPaceDetails(loan.Id, reader.Id, book.Id, 4, 75), pace);
    }

    private static Book NewBook(string title, int pages = 200) => new() { Title = title, Author = "Author", PageCount = pages };

    private static Borrower NewReader(string name) => new() { Name = name };

    private async Task SaveAsync(params object[] entities)
    {
        db.AddRange(entities);
        await db.SaveChangesAsync();
    }

    /// <summary>Adds returned loans, each borrowed <c>day</c> days after <see cref="Start"/> and returned a day later.</summary>
    private async Task LoansAsync(params (Book Book, Borrower Reader, int Day)[] loans)
    {
        db.Loans.AddRange(loans.Select(loan => new Loan
        {
            BookId = loan.Book.Id,
            BorrowerId = loan.Reader.Id,
            BorrowedAt = Start.AddDays(loan.Day),
            ReturnedAt = Start.AddDays(loan.Day + 1)
        }));
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
    }
}
