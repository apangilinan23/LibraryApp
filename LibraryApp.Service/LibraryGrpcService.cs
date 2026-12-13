using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using LibraryApp.Contracts;
using LibraryApp.Service.Business;

namespace LibraryApp.Service;

public sealed class LibraryGrpcService(IBookService books,
    IBorrowerService borrowers,
    ILendingService lending,
    IInsightsService insights) : LibraryRpc.LibraryRpcBase
{
    public override async Task<BookReply> CreateBook(CreateBookRequest request, ServerCallContext context) =>
        ToReply(await books.CreateAsync(request.Title, request.Author, request.PageCount, context.CancellationToken));

    public override async Task<BooksReply> GetBooks(Empty request, ServerCallContext context)
    {
        var result = await books.GetAsync(context.CancellationToken);
        var reply = new BooksReply();
        reply.Books.AddRange(result.Select(ToReply));
        return reply;
    }

    public override async Task<BookReply> UpdateBook(UpdateBookRequest request, ServerCallContext context) =>
        ToReply(await books.UpdateAsync(request.Id, request.Title, request.Author, request.PageCount, context.CancellationToken));

    public override async Task<Empty> DeleteBook(IdRequest request, ServerCallContext context)
    {
        await books.DeleteAsync(request.Id, context.CancellationToken);
        return new Empty();
    }

    public override async Task<BorrowerReply> CreateBorrower(CreateBorrowerRequest request, ServerCallContext context) =>
        ToReply(await borrowers.CreateAsync(request.Name, context.CancellationToken));

    public override async Task<BorrowersReply> GetBorrowers(Empty request, ServerCallContext context)
    {
        var result = await borrowers.GetAsync(context.CancellationToken);
        var reply = new BorrowersReply();
        reply.Borrowers.AddRange(result.Select(ToReply));
        return reply;
    }

    public override async Task<BorrowerReply> UpdateBorrower(UpdateBorrowerRequest request, ServerCallContext context) =>
        ToReply(await borrowers.UpdateAsync(request.Id, request.Name, context.CancellationToken));

    public override async Task<Empty> DeleteBorrower(IdRequest request, ServerCallContext context)
    {
        await borrowers.DeleteAsync(request.Id, context.CancellationToken);
        return new Empty();
    }

    public override async Task<LoanReply> BorrowBook(BorrowBookRequest request, ServerCallContext context) =>
        ToReply(await lending.BorrowAsync(request.BookId, request.BorrowerId,
            ToDateTime(request.BorrowedAt, "Borrow time"), context.CancellationToken));

    public override async Task<LoanReply> ReturnBook(ReturnBookRequest request, ServerCallContext context) =>
        ToReply(await lending.ReturnAsync(request.LoanId, ToDateTime(request.ReturnedAt, "Return time"), context.CancellationToken));

    public override async Task<LoansReply> GetLoans(Empty request, ServerCallContext context)
    {
        var result = await lending.GetAsync(context.CancellationToken);
        var reply = new LoansReply();
        reply.Loans.AddRange(result.Select(ToReply));
        return reply;
    }

    public override async Task<LoanReply> GetLoan(IdRequest request, ServerCallContext context) =>
        ToReply(await lending.GetAsync(request.Id, context.CancellationToken));

    public override async Task<Empty> DeleteLoan(IdRequest request, ServerCallContext context)
    {
        await lending.DeleteAsync(request.Id, context.CancellationToken);
        return new Empty();
    }

    public override async Task<BookRankingsReply> MostBorrowedBooks(LimitRequest request, ServerCallContext context) =>
        BookRankings(await insights.MostBorrowedBooksAsync(request.Limit, context.CancellationToken));

    public override async Task<BorrowerRankingsReply> TopBorrowers(TimeFrameRequest request, ServerCallContext context)
    {
        var result = await insights.TopBorrowersAsync(ToDateTime(request.From, "From"), ToDateTime(request.To, "To"),
            request.Limit, context.CancellationToken);
        var reply = new BorrowerRankingsReply();
        reply.Borrowers.AddRange(result.Select(borrower => new BorrowerRankingReply
        {
            BorrowerId = borrower.BorrowerId, Name = borrower.Name, BorrowCount = borrower.BorrowCount
        }));
        return reply;
    }

    public override async Task<ReadingPaceReply> ReadingPace(IdRequest request, ServerCallContext context)
    {
        var result = await insights.ReadingPaceAsync(request.Id, context.CancellationToken);
        return new ReadingPaceReply
        {
            LoanId = result.LoanId, BorrowerId = result.BorrowerId, BookId = result.BookId,
            Days = result.Days, PagesPerDay = result.PagesPerDay
        };
    }

    public override async Task<BookRankingsReply> RelatedBooks(RelatedBooksRequest request, ServerCallContext context) =>
        BookRankings(await insights.RelatedBooksAsync(request.BookId, request.Limit, context.CancellationToken));

    private static BookRankingsReply BookRankings(IEnumerable<BookRanking> result)
    {
        var reply = new BookRankingsReply();
        reply.Books.AddRange(result.Select(book => new BookRankingReply
        {
            BookId = book.BookId, Title = book.Title, BorrowCount = book.BorrowCount
        }));
        return reply;
    }

    private static BookReply ToReply(BookDetails book) => new()
    {
        Id = book.Id, Title = book.Title, Author = book.Author, PageCount = book.PageCount, IsAvailable = book.IsAvailable
    };

    private static BorrowerReply ToReply(BorrowerDetails borrower) => new() { Id = borrower.Id, Name = borrower.Name };

    private static LoanReply ToReply(LoanDetails loan) => new()
    {
        Id = loan.Id, BookId = loan.BookId, BorrowerId = loan.BorrowerId,
        BorrowedAt = Timestamp.FromDateTime(loan.BorrowedAt),
        ReturnedAt = loan.ReturnedAt is DateTime returnedAt ? Timestamp.FromDateTime(returnedAt) : null
    };

    private static DateTime? ToDateTime(Timestamp? value, string name)
    {
        if (value is null) return null;
        try
        {
            return value.ToDateTime();
        }
        catch (InvalidOperationException)
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, $"{name} must be a valid timestamp."));
        }
    }
}

