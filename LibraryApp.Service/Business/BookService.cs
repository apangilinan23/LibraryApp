using LibraryApp.Service.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace LibraryApp.Service.Business;

public interface IBookService
{
    Task<BookDetails> CreateAsync(string title, string author, int pageCount, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BookDetails>> GetAsync(CancellationToken cancellationToken = default);
    Task<BookDetails> UpdateAsync(int id, string title, string author, int pageCount, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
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

    public async Task<BookDetails> UpdateAsync(int id, string title, string author, int pageCount, CancellationToken cancellationToken = default)
    {
        BusinessValidation.PositiveId(id);
        title = BusinessValidation.RequiredText(title, "Title");
        author = BusinessValidation.RequiredText(author, "Author");
        if (pageCount <= 0) throw LibraryBusinessException.Invalid("Page count must be positive.");
        var book = await repository.FindBookAsync(id, cancellationToken) ?? throw LibraryBusinessException.Missing("Book");
        book.Title = title;
        book.Author = author;
        book.PageCount = pageCount;
        var available = !await repository.HasActiveLoanAsync(id, cancellationToken);
        try
        {
            await repository.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw LibraryBusinessException.Conflict("Book was changed by another request.", exception);
        }
        return new BookDetails(book.Id, title, author, pageCount, available);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        BusinessValidation.PositiveId(id);
        var book = await repository.FindBookAsync(id, cancellationToken) ?? throw LibraryBusinessException.Missing("Book");
        if (await repository.HasBookLoansAsync(id, cancellationToken))
            throw LibraryBusinessException.Conflict("Book has loans and cannot be deleted.");
        repository.RemoveBook(book);
        try
        {
            await repository.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 })
        {
            throw LibraryBusinessException.Conflict("Book has loans and cannot be deleted.", exception);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw LibraryBusinessException.Conflict("Book was changed by another request.", exception);
        }
    }
}
