using LibraryApp.Service.Data;

namespace LibraryApp.Service.Business;

public interface IBookService
{
    Task<BookDetails> CreateAsync(string title, string author, int pageCount, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BookDetails>> GetAsync(CancellationToken cancellationToken = default);
}

public sealed class BookService(ILibraryRepository repository) : IBookService
{
    public async Task<BookDetails> CreateAsync(string title, string author, int pageCount, CancellationToken cancellationToken = default)
    {
        title = BusinessValidation.RequiredText(title, "Title");
        author = BusinessValidation.RequiredText(author, "Author");
        if (pageCount <= 0) throw LibraryBusinessException.Invalid("Page count must be positive.");
        var book = new Book { Title = title, Author = author, PageCount = pageCount };
        repository.AddBook(book);
        await repository.SaveChangesAsync(cancellationToken);
        return new BookDetails(book.Id, title, author, pageCount, true);
    }

    public Task<IReadOnlyList<BookDetails>> GetAsync(CancellationToken cancellationToken = default) =>
        repository.GetBooksAsync(cancellationToken);
}
