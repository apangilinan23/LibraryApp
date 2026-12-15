using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace LibraryApp.Tests;

[Trait("Category", "System")]
public sealed class HttpGrpcSqlSystemTests : IAsyncLifetime
{
    private static readonly DateTimeOffset February = new(2026, 2, 1, 12, 0, 0, TimeSpan.Zero);
    private LibrarySystemHarness system = null!;

    public async Task InitializeAsync() => system = await LibrarySystemHarness.StartAsync();

    public async Task DisposeAsync() => await system.DisposeAsync();

    [Fact]
    public async Task LendingFlowBorrowsReturnsAndReportsReadingPace()
    {
        var book = await system.CreatedAsync<SystemBook>("/api/books", new { title = "A System Test Book", author = "Test Author", pageCount = 360 });
        var reader = await system.CreatedAsync<SystemBorrower>("/api/borrowers", new { name = "System Test Reader" });
        var other = await system.CreatedAsync<SystemBorrower>("/api/borrowers", new { name = "Second Reader" });

        var loan = await system.CreatedAsync<SystemLoan>("/api/loans", new { bookId = book.Id, borrowerId = reader.Id, borrowedAt = February });
        var books = await system.OkAsync<SystemBook[]>(await system.Http.GetAsync("/api/books"));
        Assert.False(Assert.Single(books, item => item.Id == book.Id).IsAvailable);

        // The business rule travels back through gRPC as FailedPrecondition and out of the API as 409.
        var conflict = await system.Http.PostAsJsonAsync("/api/loans", new { bookId = book.Id, borrowerId = other.Id, borrowedAt = February.AddHours(1) });
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);

        var returnedAt = February.AddDays(2);
        var returned = await system.OkAsync<SystemLoan>(await system.Http.PutAsJsonAsync($"/api/loans/{loan.Id}/return", new { returnedAt }));
        Assert.Equal(returnedAt.UtcDateTime, returned.ReturnedAt);

        var pace = await system.OkAsync<SystemPace>(await system.Http.GetAsync($"/api/insights/loans/{loan.Id}/reading-pace"));
        Assert.Equal(2, pace.Days);
        Assert.Equal(180, pace.PagesPerDay);

        await using var db = system.CreateDbContext();
        var persisted = await db.Loans.SingleAsync(item => item.Id == loan.Id);
        Assert.Equal((book.Id, reader.Id, returnedAt.UtcDateTime), (persisted.BookId, persisted.BorrowerId, persisted.ReturnedAt));
    }

    [Fact]
    public async Task InsightsReflectLoansRecordedThroughTheApi()
    {
        var dune = await system.CreatedAsync<SystemBook>("/api/books", new { title = "Dune", author = "Frank Herbert", pageCount = 412 });
        var emma = await system.CreatedAsync<SystemBook>("/api/books", new { title = "Emma", author = "Jane Austen", pageCount = 474 });
        var alice = await system.CreatedAsync<SystemBorrower>("/api/borrowers", new { name = "Alice" });
        var bob = await system.CreatedAsync<SystemBorrower>("/api/borrowers", new { name = "Bob" });

        await BorrowAndReturnAsync(dune.Id, alice.Id, February);
        await BorrowAndReturnAsync(emma.Id, alice.Id, February.AddDays(9));
        await BorrowAndReturnAsync(dune.Id, bob.Id, February.AddDays(10));
        await BorrowAndReturnAsync(emma.Id, bob.Id, February.AddDays(28)); // outside the time frame below

        var mostBorrowed = await system.OkAsync<SystemBookRanking[]>(await system.Http.GetAsync("/api/insights/most-borrowed-books?limit=10"));
        Assert.Equal([(dune.Id, 2), (emma.Id, 2)], mostBorrowed.Select(ranking => (ranking.BookId, ranking.BorrowCount)));

        var topBorrowers = await system.OkAsync<SystemBorrowerRanking[]>(await system.Http.GetAsync(
            "/api/insights/top-borrowers?from=2026-02-01T00%3A00%3A00Z&to=2026-02-15T00%3A00%3A00Z&limit=10"));
        Assert.Equal([(alice.Id, 2), (bob.Id, 1)], topBorrowers.Select(ranking => (ranking.BorrowerId, ranking.BorrowCount)));

        var related = await system.OkAsync<SystemBookRanking[]>(await system.Http.GetAsync($"/api/insights/books/{dune.Id}/related?limit=10"));
        Assert.Equal([(emma.Id, 2)], related.Select(ranking => (ranking.BookId, ranking.BorrowCount)));
    }

    [Fact]
    public async Task MissingRecordsAndInvalidInputMapToProblemResponsesThroughEveryLayer()
    {
        var missing = await system.Http.GetAsync("/api/insights/loans/999/reading-pace");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal("application/problem+json", missing.Content.Headers.ContentType?.MediaType);

        var invalidLimit = await system.Http.GetAsync("/api/insights/most-borrowed-books?limit=0");
        Assert.Equal(HttpStatusCode.BadRequest, invalidLimit.StatusCode);
    }

    private async Task BorrowAndReturnAsync(int bookId, int borrowerId, DateTimeOffset borrowedAt)
    {
        var loan = await system.CreatedAsync<SystemLoan>("/api/loans", new { bookId, borrowerId, borrowedAt });
        await system.OkAsync<SystemLoan>(await system.Http.PutAsJsonAsync($"/api/loans/{loan.Id}/return", new { returnedAt = borrowedAt.AddDays(1) }));
    }

    private sealed record SystemBook(int Id, string Title, string Author, int PageCount, bool IsAvailable);
    private sealed record SystemBorrower(int Id, string Name);
    private sealed record SystemLoan(int Id, int BookId, int BorrowerId, DateTime BorrowedAt, DateTime? ReturnedAt);
    private sealed record SystemPace(int LoanId, int BorrowerId, int BookId, double Days, double PagesPerDay);
    private sealed record SystemBookRanking(int BookId, string Title, int BorrowCount);
    private sealed record SystemBorrowerRanking(int BorrowerId, string Name, int BorrowCount);
}
