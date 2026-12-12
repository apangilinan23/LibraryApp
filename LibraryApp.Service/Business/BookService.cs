using LibraryApp.Service.Data;
using Microsoft.EntityFrameworkCore;

namespace LibraryApp.Service.Business;

public interface IBookService
{
    Task<BookDetails> CreateAsync(string title, string author, int pageCount, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BookDetails>> GetAsync(CancellationToken cancellationToken = default);
}

public sealed class BookService(LibraryDbContext db) : IBookService
{
    public async Task<BookDetails> CreateAsync(string title, string author, int pageCount, CancellationToken cancellationToken = default)
    {
        title = BusinessValidation.RequiredText(title, "Title");
        author = BusinessValidation.RequiredText(author, "Author");
        if (pageCount <= 0) throw LibraryBusinessException.Invalid("Page count must be positive.");
        var book = new Book { Title = title, Author = author, PageCount = pageCount };
        db.Books.Add(book);
        await db.SaveChangesAsync(cancellationToken);
        return new BookDetails(book.Id, title, author, pageCount, true);
    }

    public async Task<IReadOnlyList<BookDetails>> GetAsync(CancellationToken cancellationToken = default) =>
        await db.Books.AsNoTracking().OrderBy(book => book.Id).Select(book => new BookDetails(
            book.Id, book.Title, book.Author, book.PageCount, !book.Loans.Any(loan => loan.ReturnedAt == null)))
            .ToListAsync(cancellationToken);
}
