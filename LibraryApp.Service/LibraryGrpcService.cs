using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using LibraryApp.Contracts;
using LibraryApp.Service.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace LibraryApp.Service;

public sealed class LibraryGrpcService(LibraryDbContext db) : LibraryRpc.LibraryRpcBase
{
    public override async Task<BookReply> CreateBook(CreateBookRequest request, ServerCallContext context)
    {
        var title = RequiredText(request.Title, "Title");
        var author = RequiredText(request.Author, "Author");
        if (request.PageCount <= 0) throw Invalid("Page count must be positive.");
        var book = new Book { Title = title, Author = author, PageCount = request.PageCount };
        db.Books.Add(book);
        await db.SaveChangesAsync(context.CancellationToken);
        return new BookReply { Id = book.Id, Title = title, Author = author, PageCount = book.PageCount, IsAvailable = true };
    }

    public override async Task<BooksReply> GetBooks(Empty request, ServerCallContext context)
    {
        var books = await db.Books.AsNoTracking().OrderBy(book => book.Id).Select(book => new BookReply
        {
            Id = book.Id, Title = book.Title, Author = book.Author, PageCount = book.PageCount,
            IsAvailable = !book.Loans.Any(loan => loan.ReturnedAt == null)
        }).ToListAsync(context.CancellationToken);
        var reply = new BooksReply();
        reply.Books.AddRange(books);
        return reply;
    }

    public override async Task<BorrowerReply> CreateBorrower(CreateBorrowerRequest request, ServerCallContext context)
    {
        var borrower = new Borrower { Name = RequiredText(request.Name, "Name") };
        db.Borrowers.Add(borrower);
        await db.SaveChangesAsync(context.CancellationToken);
        return new BorrowerReply { Id = borrower.Id, Name = borrower.Name };
    }

    public override async Task<BorrowersReply> GetBorrowers(Empty request, ServerCallContext context)
    {
        var borrowers = await db.Borrowers.AsNoTracking().OrderBy(borrower => borrower.Id)
            .Select(borrower => new BorrowerReply { Id = borrower.Id, Name = borrower.Name })
            .ToListAsync(context.CancellationToken);
        var reply = new BorrowersReply();
        reply.Borrowers.AddRange(borrowers);
        return reply;
    }

    public override async Task<LoanReply> BorrowBook(BorrowBookRequest request, ServerCallContext context)
    {
        PositiveId(request.BookId);
        PositiveId(request.BorrowerId);
        var borrowedAt = RequiredTime(request.BorrowedAt, "Borrow time");
        var cancellationToken = context.CancellationToken;
        if (!await db.Books.AnyAsync(book => book.Id == request.BookId, cancellationToken)) throw Missing("Book");
        if (!await db.Borrowers.AnyAsync(borrower => borrower.Id == request.BorrowerId, cancellationToken)) throw Missing("Borrower");
        if (await db.Loans.AnyAsync(loan => loan.BookId == request.BookId && loan.ReturnedAt == null, cancellationToken))
            throw Conflict("Book is already on loan.");
        var loan = new Loan { BookId = request.BookId, BorrowerId = request.BorrowerId, BorrowedAt = borrowedAt };
        db.Loans.Add(loan);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            // The filtered unique index also protects against simultaneous borrow requests.
            throw Conflict("Book is already on loan.");
        }
        return ToReply(loan);
    }

    public override async Task<LoanReply> ReturnBook(ReturnBookRequest request, ServerCallContext context)
    {
        PositiveId(request.LoanId);
        var returnedAt = RequiredTime(request.ReturnedAt, "Return time");
        var loan = await db.Loans.SingleOrDefaultAsync(loan => loan.Id == request.LoanId, context.CancellationToken)
            ?? throw Missing("Loan");
        if (loan.ReturnedAt is not null) throw Conflict("Loan has already been returned.");
        if (returnedAt <= loan.BorrowedAt) throw Invalid("Return time must be after borrow time.");
        loan.ReturnedAt = returnedAt;
        try
        {
            await db.SaveChangesAsync(context.CancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw Conflict("Loan was changed by another return request.");
        }
        return ToReply(loan);
    }

    public override async Task<BookRankingsReply> MostBorrowedBooks(LimitRequest request, ServerCallContext context)
    {
        ValidLimit(request.Limit);
        var books = await db.Books.AsNoTracking().Where(book => book.Loans.Any())
            .Select(book => new BookRankingReply { BookId = book.Id, Title = book.Title, BorrowCount = book.Loans.Count })
            .OrderByDescending(book => book.BorrowCount).ThenBy(book => book.BookId).Take(request.Limit)
            .ToListAsync(context.CancellationToken);
        return BookRankings(books);
    }

    public override async Task<BorrowerRankingsReply> TopBorrowers(TimeFrameRequest request, ServerCallContext context)
    {
        ValidLimit(request.Limit);
        var from = RequiredTime(request.From, "From");
        var to = RequiredTime(request.To, "To");
        if (from >= to) throw Invalid("From must be before to.");
        var borrowers = await db.Borrowers.AsNoTracking().Select(borrower => new BorrowerRankingReply
        {
            BorrowerId = borrower.Id, Name = borrower.Name,
            BorrowCount = borrower.Loans.Count(loan => loan.BorrowedAt >= from && loan.BorrowedAt < to)
        }).Where(borrower => borrower.BorrowCount > 0)
            .OrderByDescending(borrower => borrower.BorrowCount).ThenBy(borrower => borrower.BorrowerId)
            .Take(request.Limit).ToListAsync(context.CancellationToken);
        var reply = new BorrowerRankingsReply();
        reply.Borrowers.AddRange(borrowers);
        return reply;
    }

    public override async Task<ReadingPaceReply> ReadingPace(IdRequest request, ServerCallContext context)
    {
        PositiveId(request.Id);
        var loan = await db.Loans.AsNoTracking().Include(loan => loan.Book)
            .SingleOrDefaultAsync(loan => loan.Id == request.Id, context.CancellationToken) ?? throw Missing("Loan");
        if (loan.ReturnedAt is not DateTime returnedAt) throw Conflict("Reading pace requires a returned loan.");
        return new ReadingPaceReply
        {
            LoanId = loan.Id, BorrowerId = loan.BorrowerId, BookId = loan.BookId,
            Days = (returnedAt - loan.BorrowedAt).TotalDays,
            PagesPerDay = ReadingPaceCalculator.Calculate(loan.Book.PageCount, loan.BorrowedAt, returnedAt)
        };
    }

    public override async Task<BookRankingsReply> RelatedBooks(RelatedBooksRequest request, ServerCallContext context)
    {
        PositiveId(request.BookId);
        ValidLimit(request.Limit);
        if (!await db.Books.AnyAsync(book => book.Id == request.BookId, context.CancellationToken)) throw Missing("Book");
        var readers = db.Loans.Where(loan => loan.BookId == request.BookId).Select(loan => loan.BorrowerId).Distinct();
        var books = await db.Books.AsNoTracking().Where(book => book.Id != request.BookId)
            .Select(book => new BookRankingReply
            {
                BookId = book.Id, Title = book.Title,
                BorrowCount = book.Loans.Where(loan => readers.Contains(loan.BorrowerId))
                    .Select(loan => loan.BorrowerId).Distinct().Count()
            }).Where(book => book.BorrowCount > 0)
            .OrderByDescending(book => book.BorrowCount).ThenBy(book => book.BookId).Take(request.Limit)
            .ToListAsync(context.CancellationToken);
        return BookRankings(books);
    }

    private static BookRankingsReply BookRankings(IEnumerable<BookRankingReply> books)
    {
        var reply = new BookRankingsReply();
        reply.Books.AddRange(books);
        return reply;
    }

    private static LoanReply ToReply(Loan loan) => new()
    {
        Id = loan.Id, BookId = loan.BookId, BorrowerId = loan.BorrowerId,
        BorrowedAt = Timestamp.FromDateTime(loan.BorrowedAt),
        ReturnedAt = loan.ReturnedAt is DateTime returnedAt ? Timestamp.FromDateTime(returnedAt) : null
    };

    private static string RequiredText(string value, string name)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Trim().Length > 200)
            throw Invalid($"{name} is required and must contain at most 200 characters.");
        return value.Trim();
    }

    private static DateTime RequiredTime(Timestamp? value, string name)
    {
        if (value is null) throw Invalid($"{name} is required.");
        try
        {
            return value.ToDateTime();
        }
        catch (InvalidOperationException)
        {
            throw Invalid($"{name} must be a valid timestamp.");
        }
    }

    private static void PositiveId(int id)
    {
        if (id <= 0) throw Invalid("ID must be positive.");
    }

    private static void ValidLimit(int limit)
    {
        if (limit is < 1 or > 100) throw Invalid("Limit must be between 1 and 100.");
    }

    private static RpcException Invalid(string message) => new(new Status(StatusCode.InvalidArgument, message));
    private static RpcException Missing(string entity) => new(new Status(StatusCode.NotFound, $"{entity} was not found."));
    private static RpcException Conflict(string message) => new(new Status(StatusCode.FailedPrecondition, message));
}

