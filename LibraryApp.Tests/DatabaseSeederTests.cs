using LibraryApp.Service.Data;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace LibraryApp.Tests;

[Trait("Category", "Unit")]
public sealed class DatabaseSeederTests
{
    [Fact]
    public async Task SeederPassesAConnectedGraphToPersistence()
    {
        var repository = new Mock<ILibraryRepository>(MockBehavior.Strict);
        var logger = new Mock<ILogger>();
        repository.Setup(store => store.TrySeedAsync(It.IsAny<IReadOnlyList<Book>>(), It.IsAny<IReadOnlyList<Borrower>>(),
                It.IsAny<IReadOnlyList<Loan>>(), CancellationToken.None))
            .Callback<IReadOnlyList<Book>, IReadOnlyList<Borrower>, IReadOnlyList<Loan>, CancellationToken>((books, borrowers, loans, _) =>
            {
                Assert.Equal(50, books.Count);
                Assert.Equal(30, borrowers.Count);
                Assert.Equal(20, loans.Count);
                Assert.Equal(50, books.Select(book => book.Title).Distinct().Count());
                Assert.Equal(30, borrowers.Select(borrower => borrower.Name).Distinct().Count());
                Assert.All(books, book =>
                {
                    Assert.False(string.IsNullOrWhiteSpace(book.Title));
                    Assert.False(string.IsNullOrWhiteSpace(book.Author));
                    Assert.True(book.PageCount > 0);
                });
                Assert.All(loans, loan =>
                {
                    Assert.Contains(loan.Book, books);
                    Assert.Contains(loan.Borrower, borrowers);
                    Assert.Equal(DateTimeKind.Utc, loan.BorrowedAt.Kind);
                    Assert.True(loan.BorrowedAt >= new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc));
                    Assert.True(loan.BorrowedAt < new DateTime(2026, 12, 16, 0, 0, 0, DateTimeKind.Utc));
                    Assert.True(loan.ReturnedAt is null || loan.ReturnedAt > loan.BorrowedAt);
                    Assert.True(loan.ReturnedAt is null || loan.ReturnedAt < new DateTime(2026, 12, 16, 0, 0, 0, DateTimeKind.Utc));
                });
                Assert.Equal(new[] { (2026, 11), (2026, 12) },
                    loans.Select(loan => (loan.BorrowedAt.Year, loan.BorrowedAt.Month)).Distinct().OrderBy(month => month));
                var active = loans.Where(loan => loan.ReturnedAt is null).ToArray();
                Assert.Equal(6, active.Length);
                Assert.Equal(6, active.Select(loan => loan.Book).Distinct().Count());
                Assert.Equal(14, loans.Count(loan => loan.ReturnedAt is not null));
                Assert.DoesNotContain(loans, loan => loan.Book == books[49]);
                foreach (var group in loans.GroupBy(loan => loan.Book))
                {
                    var periods = group.OrderBy(loan => loan.BorrowedAt).ToArray();
                    for (var index = 1; index < periods.Length; index++)
                    {
                        Assert.NotNull(periods[index - 1].ReturnedAt);
                        Assert.True(periods[index - 1].ReturnedAt <= periods[index].BorrowedAt);
                    }
                }
                Assert.Equal(3, loans.Count(loan => loan.Book.Title == "Dune"));
                Assert.Equal(4, loans.Count(loan => loan.Borrower.Name == "Demo Reader One"));
            }).ReturnsAsync(true);
        Assert.True(await DatabaseSeeder.SeedAsync(repository.Object, logger.Object));
        repository.Verify(store => store.TrySeedAsync(It.IsAny<IReadOnlyList<Book>>(), It.IsAny<IReadOnlyList<Borrower>>(),
            It.IsAny<IReadOnlyList<Loan>>(), CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task SeederHonorsAnAlreadyPopulatedRepositoryOnRepeat()
    {
        var repository = new Mock<ILibraryRepository>(MockBehavior.Strict);
        var logger = new Mock<ILogger>();
        repository.SetupSequence(store => store.TrySeedAsync(It.IsAny<IReadOnlyList<Book>>(), It.IsAny<IReadOnlyList<Borrower>>(),
            It.IsAny<IReadOnlyList<Loan>>(), CancellationToken.None)).ReturnsAsync(true).ReturnsAsync(false);
        Assert.True(await DatabaseSeeder.SeedAsync(repository.Object, logger.Object));
        Assert.False(await DatabaseSeeder.SeedAsync(repository.Object, logger.Object));
        repository.Verify(store => store.TrySeedAsync(It.IsAny<IReadOnlyList<Book>>(), It.IsAny<IReadOnlyList<Borrower>>(),
            It.IsAny<IReadOnlyList<Loan>>(), CancellationToken.None), Times.Exactly(2));
    }

    [Fact]
    public async Task PersistenceFailureIsNotReportedAsSuccessfulSeeding()
    {
        var repository = new Mock<ILibraryRepository>(MockBehavior.Strict);
        var logger = new Mock<ILogger>();
        var failure = new InvalidOperationException("Seed persistence failed.");
        repository.Setup(store => store.TrySeedAsync(It.IsAny<IReadOnlyList<Book>>(), It.IsAny<IReadOnlyList<Borrower>>(),
            It.IsAny<IReadOnlyList<Loan>>(), CancellationToken.None)).ThrowsAsync(failure);
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => DatabaseSeeder.SeedAsync(repository.Object, logger.Object));
        Assert.Same(failure, error);
        logger.VerifyNoOtherCalls();
    }
}
