using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using LibraryApp.Contracts;
using LibraryApp.Service;
using LibraryApp.Service.Business;
using Moq;
using Moq.Protected;
using Xunit;

namespace LibraryApp.Tests;

[Trait("Category", "Unit")]
public sealed class LibraryGrpcServiceUnitTests : IDisposable
{
    private static readonly DateTime Start = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    private readonly Mock<IBookService> books = new(MockBehavior.Strict);
    private readonly Mock<IBorrowerService> borrowers = new(MockBehavior.Strict);
    private readonly Mock<ILendingService> lending = new(MockBehavior.Strict);
    private readonly Mock<IInsightsService> insights = new(MockBehavior.Strict);
    private readonly Mock<ServerCallContext> context = new(MockBehavior.Strict);
    private readonly CancellationTokenSource cancellation = new();

    public LibraryGrpcServiceUnitTests()
    {
        context.Protected().SetupGet<CancellationToken>("CancellationTokenCore").Returns(cancellation.Token);
    }

    private LibraryGrpcService CreateService() => new(books.Object, borrowers.Object, lending.Object, insights.Object);

    [Fact]
    public async Task CreateBookForwardsInputsAndCancellationAndMapsResult()
    {
        books.Setup(service => service.CreateAsync("Dune", "Frank Herbert", 300, cancellation.Token))
            .ReturnsAsync(new BookDetails(7, "Dune", "Frank Herbert", 300, true));
        var reply = await CreateService().CreateBook(new CreateBookRequest
        {
            Title = "Dune", Author = "Frank Herbert", PageCount = 300
        }, context.Object);
        Assert.Equal(new BookReply { Id = 7, Title = "Dune", Author = "Frank Herbert", PageCount = 300, IsAvailable = true }, reply);
        books.Verify(service => service.CreateAsync("Dune", "Frank Herbert", 300, cancellation.Token), Times.Once);
    }

    [Fact]
    public async Task GetBooksPreservesOrderAndAvailability()
    {
        books.Setup(service => service.GetAsync(cancellation.Token)).ReturnsAsync(new[]
        {
            new BookDetails(7, "Dune", "Frank Herbert", 300, false),
            new BookDetails(9, "Foundation", "Isaac Asimov", 240, true)
        });
        var reply = await CreateService().GetBooks(new Empty(), context.Object);
        Assert.Equal(new BooksReply
        {
            Books =
            {
                new BookReply { Id = 7, Title = "Dune", Author = "Frank Herbert", PageCount = 300, IsAvailable = false },
                new BookReply { Id = 9, Title = "Foundation", Author = "Isaac Asimov", PageCount = 240, IsAvailable = true }
            }
        }, reply);
        books.Verify(service => service.GetAsync(cancellation.Token), Times.Once);
    }

    [Fact]
    public async Task CreateBorrowerForwardsNameAndMapsResult()
    {
        borrowers.Setup(service => service.CreateAsync("Demo Reader", cancellation.Token))
            .ReturnsAsync(new BorrowerDetails(4, "Demo Reader"));
        var reply = await CreateService().CreateBorrower(new CreateBorrowerRequest { Name = "Demo Reader" }, context.Object);
        Assert.Equal(new BorrowerReply { Id = 4, Name = "Demo Reader" }, reply);
        borrowers.Verify(service => service.CreateAsync("Demo Reader", cancellation.Token), Times.Once);
    }

    [Fact]
    public async Task GetBorrowersMapsResults()
    {
        borrowers.Setup(service => service.GetAsync(cancellation.Token))
            .ReturnsAsync(new[] { new BorrowerDetails(4, "Demo Reader"), new BorrowerDetails(8, "Another Reader") });
        var reply = await CreateService().GetBorrowers(new Empty(), context.Object);
        Assert.Equal(new BorrowersReply
        {
            Borrowers = { new BorrowerReply { Id = 4, Name = "Demo Reader" }, new BorrowerReply { Id = 8, Name = "Another Reader" } }
        }, reply);
        borrowers.Verify(service => service.GetAsync(cancellation.Token), Times.Once);
    }

    [Fact]
    public async Task BorrowBookConvertsTimestampAndPreservesUnreturnedLoan()
    {
        lending.Setup(service => service.BorrowAsync(7, 4, Start, cancellation.Token))
            .ReturnsAsync(new LoanDetails(12, 7, 4, Start, null));
        var reply = await CreateService().BorrowBook(new BorrowBookRequest
        {
            BookId = 7, BorrowerId = 4, BorrowedAt = Timestamp.FromDateTime(Start)
        }, context.Object);
        Assert.Equal(new LoanReply { Id = 12, BookId = 7, BorrowerId = 4, BorrowedAt = Timestamp.FromDateTime(Start) }, reply);
        Assert.Null(reply.ReturnedAt);
        lending.Verify(service => service.BorrowAsync(7, 4, Start, cancellation.Token), Times.Once);
    }

    [Fact]
    public async Task ReturnBookConvertsBothTimestamps()
    {
        var returnedAt = Start.AddDays(3);
        lending.Setup(service => service.ReturnAsync(12, returnedAt, cancellation.Token))
            .ReturnsAsync(new LoanDetails(12, 7, 4, Start, returnedAt));
        var reply = await CreateService().ReturnBook(new ReturnBookRequest
        {
            LoanId = 12, ReturnedAt = Timestamp.FromDateTime(returnedAt)
        }, context.Object);
        Assert.Equal(new LoanReply
        {
            Id = 12, BookId = 7, BorrowerId = 4, BorrowedAt = Timestamp.FromDateTime(Start), ReturnedAt = Timestamp.FromDateTime(returnedAt)
        }, reply);
        lending.Verify(service => service.ReturnAsync(12, returnedAt, cancellation.Token), Times.Once);
    }

    [Fact]
    public async Task CrudOperationsForwardInputsAndMapLoanResults()
    {
        books.Setup(service => service.UpdateAsync(7, "Dune", "Herbert", 300, cancellation.Token))
            .ReturnsAsync(new BookDetails(7, "Dune", "Herbert", 300, false));
        borrowers.Setup(service => service.UpdateAsync(4, "Alice", cancellation.Token)).ReturnsAsync(new BorrowerDetails(4, "Alice"));
        books.Setup(service => service.DeleteAsync(7, cancellation.Token)).Returns(Task.CompletedTask);
        borrowers.Setup(service => service.DeleteAsync(4, cancellation.Token)).Returns(Task.CompletedTask);
        lending.Setup(service => service.GetAsync(cancellation.Token)).ReturnsAsync(new[] { new LoanDetails(12, 7, 4, Start, null) });
        lending.Setup(service => service.GetAsync(12, cancellation.Token)).ReturnsAsync(new LoanDetails(12, 7, 4, Start, Start.AddDays(1)));
        lending.Setup(service => service.DeleteAsync(12, cancellation.Token)).Returns(Task.CompletedTask);
        var service = CreateService();
        var book = await service.UpdateBook(new UpdateBookRequest { Id = 7, Title = "Dune", Author = "Herbert", PageCount = 300 }, context.Object);
        Assert.Equal(new BookReply { Id = 7, Title = "Dune", Author = "Herbert", PageCount = 300, IsAvailable = false }, book);
        Assert.Equal(new BorrowerReply { Id = 4, Name = "Alice" }, await service.UpdateBorrower(new UpdateBorrowerRequest { Id = 4, Name = "Alice" }, context.Object));
        await service.DeleteBook(new IdRequest { Id = 7 }, context.Object);
        await service.DeleteBorrower(new IdRequest { Id = 4 }, context.Object);
        var listed = await service.GetLoans(new Empty(), context.Object);
        Assert.Equal(new LoanReply { Id = 12, BookId = 7, BorrowerId = 4, BorrowedAt = Timestamp.FromDateTime(Start) }, Assert.Single(listed.Loans));
        var single = await service.GetLoan(new IdRequest { Id = 12 }, context.Object);
        Assert.Equal(Timestamp.FromDateTime(Start.AddDays(1)), single.ReturnedAt);
        await service.DeleteLoan(new IdRequest { Id = 12 }, context.Object);
        books.VerifyAll();
        borrowers.VerifyAll();
        lending.VerifyAll();
    }

    [Fact]
    public async Task MostBorrowedBooksForwardsLimitAndMapsRankings()
    {
        insights.Setup(service => service.MostBorrowedBooksAsync(2, cancellation.Token))
            .ReturnsAsync(new[] { new BookRanking(7, "Dune", 5), new BookRanking(9, "Foundation", 3) });
        var reply = await CreateService().MostBorrowedBooks(new LimitRequest { Limit = 2 }, context.Object);
        Assert.Equal(new BookRankingsReply
        {
            Books = { new BookRankingReply { BookId = 7, Title = "Dune", BorrowCount = 5 }, new BookRankingReply { BookId = 9, Title = "Foundation", BorrowCount = 3 } }
        }, reply);
        insights.Verify(service => service.MostBorrowedBooksAsync(2, cancellation.Token), Times.Once);
    }

    [Fact]
    public async Task TopBorrowersConvertsTimeFrameAndForwardsLimit()
    {
        var end = Start.AddMonths(1);
        insights.Setup(service => service.TopBorrowersAsync(Start, end, 3, cancellation.Token))
            .ReturnsAsync(new[] { new BorrowerRanking(4, "Demo Reader", 6) });
        var reply = await CreateService().TopBorrowers(new TimeFrameRequest
        {
            From = Timestamp.FromDateTime(Start), To = Timestamp.FromDateTime(end), Limit = 3
        }, context.Object);
        Assert.Equal(new BorrowerRankingsReply
        {
            Borrowers = { new BorrowerRankingReply { BorrowerId = 4, Name = "Demo Reader", BorrowCount = 6 } }
        }, reply);
        insights.Verify(service => service.TopBorrowersAsync(Start, end, 3, cancellation.Token), Times.Once);
    }

    [Fact]
    public async Task ReadingPaceMapsUserBookAndFractionalDays()
    {
        insights.Setup(service => service.ReadingPaceAsync(12, cancellation.Token))
            .ReturnsAsync(new ReadingPaceDetails(12, 4, 7, 1.5, 200));
        var reply = await CreateService().ReadingPace(new IdRequest { Id = 12 }, context.Object);
        Assert.Equal(new ReadingPaceReply { LoanId = 12, BorrowerId = 4, BookId = 7, Days = 1.5, PagesPerDay = 200 }, reply);
        insights.Verify(service => service.ReadingPaceAsync(12, cancellation.Token), Times.Once);
    }

    [Fact]
    public async Task RelatedBooksForwardsSourceBookAndLimit()
    {
        insights.Setup(service => service.RelatedBooksAsync(7, 2, cancellation.Token))
            .ReturnsAsync(new[] { new BookRanking(9, "Foundation", 3) });
        var reply = await CreateService().RelatedBooks(new RelatedBooksRequest { BookId = 7, Limit = 2 }, context.Object);
        Assert.Equal(new BookRankingsReply
        {
            Books = { new BookRankingReply { BookId = 9, Title = "Foundation", BorrowCount = 3 } }
        }, reply);
        insights.Verify(service => service.RelatedBooksAsync(7, 2, cancellation.Token), Times.Once);
    }

    [Theory]
    [InlineData(long.MinValue)]
    [InlineData(long.MaxValue)]
    public async Task MalformedTimestampIsRejectedWithoutCallingBusinessServices(long seconds)
    {
        var error = await Assert.ThrowsAsync<RpcException>(() => CreateService().BorrowBook(new BorrowBookRequest
        {
            BookId = 7, BorrowerId = 4, BorrowedAt = new Timestamp { Seconds = seconds }
        }, context.Object));
        Assert.Equal(StatusCode.InvalidArgument, error.StatusCode);
        Assert.Equal("Borrow time must be a valid timestamp.", error.Status.Detail);
        books.VerifyNoOtherCalls();
        borrowers.VerifyNoOtherCalls();
        lending.VerifyNoOtherCalls();
        insights.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task BusinessCancellationIsNotConvertedIntoASuccessfulReply()
    {
        cancellation.Cancel();
        var failure = new OperationCanceledException(cancellation.Token);
        books.Setup(service => service.GetAsync(cancellation.Token)).ThrowsAsync(failure);
        var error = await Assert.ThrowsAsync<OperationCanceledException>(() => CreateService().GetBooks(new Empty(), context.Object));
        Assert.Same(failure, error);
        books.Verify(service => service.GetAsync(cancellation.Token), Times.Once);
    }

    public void Dispose() => cancellation.Dispose();
}
