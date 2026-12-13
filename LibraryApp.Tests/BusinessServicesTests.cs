using LibraryApp.Service.Business;
using LibraryApp.Service.Data;
using Moq;
using Xunit;

namespace LibraryApp.Tests;

[Trait("Category", "Unit")]
public sealed class BusinessServicesTests
{
    [Fact]
    public async Task CreateBookTrimsFieldsAndReturnsPersistedIdentity()
    {
        var repository = new Mock<ILibraryRepository>(MockBehavior.Strict);
        repository.Setup(store => store.AddBook(It.Is<Book>(book => book.Title == "Dune" && book.Author == "Frank Herbert" && book.PageCount == 300)))
            .Callback<Book>(book => book.Id = 7);
        repository.Setup(store => store.SaveChangesAsync(CancellationToken.None)).ReturnsAsync(1);
        var result = await new BookService(repository.Object).CreateAsync(" Dune ", " Frank Herbert ", 300);
        Assert.Equal(new BookDetails(7, "Dune", "Frank Herbert", 300, true), result);
        repository.Verify(store => store.AddBook(It.IsAny<Book>()), Times.Once);
        repository.Verify(store => store.SaveChangesAsync(CancellationToken.None), Times.Once);
    }

    [Fact]
    public async Task CreateBorrowerTrimsNameAndReturnsPersistedIdentity()
    {
        var repository = new Mock<ILibraryRepository>(MockBehavior.Strict);
        repository.Setup(store => store.AddBorrower(It.Is<Borrower>(borrower => borrower.Name == "Demo Reader")))
            .Callback<Borrower>(borrower => borrower.Id = 4);
        repository.Setup(store => store.SaveChangesAsync(CancellationToken.None)).ReturnsAsync(1);
        var result = await new BorrowerService(repository.Object).CreateAsync(" Demo Reader ");
        Assert.Equal(new BorrowerDetails(4, "Demo Reader"), result);
        repository.Verify(store => store.AddBorrower(It.IsAny<Borrower>()), Times.Once);
        repository.Verify(store => store.SaveChangesAsync(CancellationToken.None), Times.Once);
    }

    [Theory]
    [InlineData(" ", 300)]
    [InlineData("Dune", 0)]
    public async Task InvalidBookDoesNotReachPersistence(string title, int pages)
    {
        var repository = new Mock<ILibraryRepository>(MockBehavior.Strict);
        var error = await Assert.ThrowsAsync<LibraryBusinessException>(() => new BookService(repository.Object).CreateAsync(title, "Author", pages));
        Assert.Equal(BusinessErrorKind.InvalidInput, error.Kind);
        repository.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task UpdatesValidateAndPersistFieldsWithoutChangingAvailability()
    {
        var repository = new Mock<ILibraryRepository>(MockBehavior.Strict);
        var book = new Book { Id = 7, Title = "Old", Author = "Old", PageCount = 1 };
        var borrower = new Borrower { Id = 4, Name = "Old" };
        repository.Setup(store => store.FindBookAsync(7, CancellationToken.None)).ReturnsAsync(book);
        repository.Setup(store => store.FindBorrowerAsync(4, CancellationToken.None)).ReturnsAsync(borrower);
        repository.Setup(store => store.HasActiveLoanAsync(7, CancellationToken.None)).ReturnsAsync(true);
        repository.Setup(store => store.SaveChangesAsync(CancellationToken.None)).ReturnsAsync(1);
        Assert.Equal(new BookDetails(7, "Dune", "Herbert", 300, false),
            await new BookService(repository.Object).UpdateAsync(7, " Dune ", " Herbert ", 300));
        Assert.Equal(new BorrowerDetails(4, "Alice"), await new BorrowerService(repository.Object).UpdateAsync(4, " Alice "));
        Assert.Equal("Dune", book.Title);
        Assert.Equal("Herbert", book.Author);
        Assert.Equal(300, book.PageCount);
        Assert.Equal("Alice", borrower.Name);
        repository.Verify(store => store.SaveChangesAsync(CancellationToken.None), Times.Exactly(2));
        var invalid = await Assert.ThrowsAsync<LibraryBusinessException>(() => new BookService(repository.Object).UpdateAsync(7, "Dune", "Herbert", 0));
        Assert.Equal(BusinessErrorKind.InvalidInput, invalid.Kind);
        var invalidName = await Assert.ThrowsAsync<LibraryBusinessException>(() => new BorrowerService(repository.Object).UpdateAsync(4, "  "));
        Assert.Equal(BusinessErrorKind.InvalidInput, invalidName.Kind);
        repository.Verify(store => store.SaveChangesAsync(CancellationToken.None), Times.Exactly(2));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DeletingParentsWithLoanHistoryIsRejected(bool isBook)
    {
        var repository = new Mock<ILibraryRepository>(MockBehavior.Strict);
        repository.Setup(store => store.FindBookAsync(7, CancellationToken.None)).ReturnsAsync(new Book { Id = 7 });
        repository.Setup(store => store.FindBorrowerAsync(7, CancellationToken.None)).ReturnsAsync(new Borrower { Id = 7 });
        repository.Setup(store => store.HasBookLoansAsync(7, CancellationToken.None)).ReturnsAsync(true);
        repository.Setup(store => store.HasBorrowerLoansAsync(7, CancellationToken.None)).ReturnsAsync(true);
        var error = isBook
            ? await Assert.ThrowsAsync<LibraryBusinessException>(() => new BookService(repository.Object).DeleteAsync(7))
            : await Assert.ThrowsAsync<LibraryBusinessException>(() => new BorrowerService(repository.Object).DeleteAsync(7));
        Assert.Equal(BusinessErrorKind.Conflict, error.Kind);
        repository.Verify(store => store.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task DeletingParentsWithoutLoansAndMissingRecords()
    {
        var repository = new Mock<ILibraryRepository>(MockBehavior.Strict);
        var book = new Book { Id = 7 };
        var borrower = new Borrower { Id = 4 };
        repository.Setup(store => store.FindBookAsync(7, CancellationToken.None)).ReturnsAsync(book);
        repository.Setup(store => store.FindBorrowerAsync(4, CancellationToken.None)).ReturnsAsync(borrower);
        repository.Setup(store => store.FindBookAsync(8, CancellationToken.None)).ReturnsAsync((Book?)null);
        repository.Setup(store => store.HasBookLoansAsync(7, CancellationToken.None)).ReturnsAsync(false);
        repository.Setup(store => store.HasBorrowerLoansAsync(4, CancellationToken.None)).ReturnsAsync(false);
        repository.Setup(store => store.RemoveBook(book));
        repository.Setup(store => store.RemoveBorrower(borrower));
        repository.Setup(store => store.SaveChangesAsync(CancellationToken.None)).ReturnsAsync(1);
        await new BookService(repository.Object).DeleteAsync(7);
        await new BorrowerService(repository.Object).DeleteAsync(4);
        var error = await Assert.ThrowsAsync<LibraryBusinessException>(() => new BookService(repository.Object).DeleteAsync(8));
        Assert.Equal(BusinessErrorKind.NotFound, error.Kind);
        repository.Verify(store => store.RemoveBook(book), Times.Once);
        repository.Verify(store => store.RemoveBorrower(borrower), Times.Once);
        repository.Verify(store => store.SaveChangesAsync(CancellationToken.None), Times.Exactly(2));
    }
}
