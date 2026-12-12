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
                Assert.Equal(5, books.Count);
                Assert.Equal(3, borrowers.Count);
                Assert.Equal(10, loans.Count);
                Assert.All(loans, loan =>
                {
                    Assert.Contains(loan.Book, books);
                    Assert.Contains(loan.Borrower, borrowers);
                    Assert.Equal(DateTimeKind.Utc, loan.BorrowedAt.Kind);
                    Assert.True(loan.ReturnedAt is null || loan.ReturnedAt > loan.BorrowedAt);
                });
                var active = loans.Where(loan => loan.ReturnedAt is null).ToArray();
                Assert.Equal(2, active.Length);
                Assert.Equal(2, active.Select(loan => loan.Book).Distinct().Count());
                Assert.DoesNotContain(loans, loan => loan.Book.Title == "Pride and Prejudice");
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
