using System.ComponentModel.DataAnnotations;
using LibraryApp.Contracts;

namespace LibraryApp.Server.Models;

public sealed record CreateBookRequest(
    [Required, StringLength(200)] string Title,
    [Required, StringLength(200)] string Author,
    [Range(1, int.MaxValue)] int PageCount);

public sealed record CreateBorrowerRequest([Required, StringLength(200)] string Name);

public sealed record BorrowBookRequest(
    [Range(1, int.MaxValue)] int BookId,
    [Range(1, int.MaxValue)] int BorrowerId,
    [Required] DateTimeOffset? BorrowedAt);

public sealed record ReturnBookRequest([Required] DateTimeOffset? ReturnedAt);

public sealed record BookResponse(int Id, string Title, string Author, int PageCount, bool IsAvailable)
{
    public static BookResponse From(BookReply book) => new(book.Id, book.Title, book.Author, book.PageCount, book.IsAvailable);
}

public sealed record BorrowerResponse(int Id, string Name)
{
    public static BorrowerResponse From(BorrowerReply borrower) => new(borrower.Id, borrower.Name);
}

public sealed record LoanResponse(int Id, int BookId, int BorrowerId, DateTime BorrowedAt, DateTime? ReturnedAt)
{
    public static LoanResponse From(LoanReply loan) => new(loan.Id, loan.BookId, loan.BorrowerId,
        loan.BorrowedAt.ToDateTime(), loan.ReturnedAt?.ToDateTime());
}

public sealed record BookRankingResponse(int BookId, string Title, int BorrowCount)
{
    public static BookRankingResponse From(BookRankingReply book) => new(book.BookId, book.Title, book.BorrowCount);
}

public sealed record BorrowerRankingResponse(int BorrowerId, string Name, int BorrowCount);
public sealed record ReadingPaceResponse(int LoanId, int BorrowerId, int BookId, double Days, double PagesPerDay);
