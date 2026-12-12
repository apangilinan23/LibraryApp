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
}
