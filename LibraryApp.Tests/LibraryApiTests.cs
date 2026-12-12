using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using LibraryApp.Contracts;
using LibraryApp.Server.Controllers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Swashbuckle.AspNetCore.Swagger;
using Xunit;
using Api = LibraryApp.Server.Models;
using static LibraryApp.Contracts.LibraryRpc;

namespace LibraryApp.Tests;

[Trait("Category", "Unit")]
public sealed class LibraryApiTests : IDisposable
{
    private readonly Mock<LibraryRpcClient> rpc = new(MockBehavior.Strict);
    private readonly CancellationTokenSource cancellation = new();
    private static readonly DateTime Start = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private static AsyncUnaryCall<T> Reply<T>(T value) => new(Task.FromResult(value), Task.FromResult(new Metadata()),
        () => Status.DefaultSuccess, () => new Metadata(), () => { });

    [Fact]
    public void SwaggerMetadataDescribesAllBusinessEndpointsWithoutAHost()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(new Mock<IWebHostEnvironment>().Object);
        services.AddControllers().AddApplicationPart(typeof(BooksController).Assembly);
        services.AddSwaggerGen();
        using var provider = services.BuildServiceProvider();
        var document = provider.GetRequiredService<ISwaggerProvider>().GetSwagger("v1");
        foreach (var path in new[] { "/api/books", "/api/borrowers", "/api/loans", "/api/loans/{id}/return",
            "/api/insights/most-borrowed-books", "/api/insights/top-borrowers", "/api/insights/loans/{id}/reading-pace", "/api/insights/books/{id}/related" })
            Assert.True(document.Paths.ContainsKey(path), $"Missing Swagger path: {path}");
    }

    [Fact]
    public async Task BooksControllerMapsRequestsAndInventoryFromMockedRpc()
    {
        var book = new BookReply { Id = 7, Title = "Dune", Author = "Frank Herbert", PageCount = 300, IsAvailable = false };
        rpc.Setup(client => client.CreateBookAsync(It.Is<CreateBookRequest>(request => request.Title == "Dune" && request.Author == "Frank Herbert" && request.PageCount == 300),
            It.IsAny<Metadata>(), It.IsAny<DateTime?>(), cancellation.Token)).Returns(Reply(book));
        rpc.Setup(client => client.GetBooksAsync(It.IsAny<Empty>(), It.IsAny<Metadata>(), It.IsAny<DateTime?>(), cancellation.Token))
            .Returns(Reply(new BooksReply { Books = { book } }));
        var controller = new BooksController(rpc.Object);
        var created = Assert.IsType<CreatedResult>((await controller.Create(new Api.CreateBookRequest("Dune", "Frank Herbert", 300), cancellation.Token)).Result);
        Assert.Equal(201, created.StatusCode);
        Assert.Equal("/api/books", created.Location);
        var expected = new Api.BookResponse(7, "Dune", "Frank Herbert", 300, false);
        Assert.Equal(expected, Assert.IsType<Api.BookResponse>(created.Value));
        var listed = Assert.IsType<OkObjectResult>((await controller.Get(cancellation.Token)).Result);
        Assert.Equal(expected, Assert.Single(Assert.IsAssignableFrom<IReadOnlyList<Api.BookResponse>>(listed.Value)));
        rpc.VerifyAll();
    }

    [Fact]
    public async Task BorrowersControllerMapsRequestsAndResultsFromMockedRpc()
    {
        var borrower = new BorrowerReply { Id = 2, Name = "Alice" };
        rpc.Setup(client => client.CreateBorrowerAsync(It.Is<CreateBorrowerRequest>(request => request.Name == "Alice"),
            It.IsAny<Metadata>(), It.IsAny<DateTime?>(), cancellation.Token)).Returns(Reply(borrower));
        rpc.Setup(client => client.GetBorrowersAsync(It.IsAny<Empty>(), It.IsAny<Metadata>(), It.IsAny<DateTime?>(), cancellation.Token))
            .Returns(Reply(new BorrowersReply { Borrowers = { borrower } }));
        var controller = new BorrowersController(rpc.Object);
        var created = Assert.IsType<CreatedResult>((await controller.Create(new Api.CreateBorrowerRequest("Alice"), cancellation.Token)).Result);
        Assert.Equal(201, created.StatusCode);
        Assert.Equal("/api/borrowers", created.Location);
        Assert.Equal(new Api.BorrowerResponse(2, "Alice"), Assert.IsType<Api.BorrowerResponse>(created.Value));
        var listed = Assert.IsType<OkObjectResult>((await controller.Get(cancellation.Token)).Result);
        Assert.Equal(new Api.BorrowerResponse(2, "Alice"), Assert.Single(Assert.IsAssignableFrom<IReadOnlyList<Api.BorrowerResponse>>(listed.Value)));
        rpc.VerifyAll();
    }

    [Fact]
    public async Task LoansControllerNormalizesOffsetsAndMapsNullableReturnTimes()
    {
        var borrowed = new LoanReply { Id = 9, BookId = 7, BorrowerId = 2, BorrowedAt = Timestamp.FromDateTime(Start) };
        var returned = borrowed.Clone();
        returned.ReturnedAt = Timestamp.FromDateTime(Start.AddDays(3));
        rpc.Setup(client => client.BorrowBookAsync(It.Is<BorrowBookRequest>(request => request.BookId == 7 && request.BorrowerId == 2 && request.BorrowedAt.Equals(borrowed.BorrowedAt)),
            It.IsAny<Metadata>(), It.IsAny<DateTime?>(), cancellation.Token)).Returns(Reply(borrowed));
        rpc.Setup(client => client.ReturnBookAsync(It.Is<ReturnBookRequest>(request => request.LoanId == 9 && request.ReturnedAt.Equals(returned.ReturnedAt)),
            It.IsAny<Metadata>(), It.IsAny<DateTime?>(), cancellation.Token)).Returns(Reply(returned));
        var controller = new LoansController(rpc.Object);
        var offsetTime = new DateTimeOffset(2026, 1, 1, 2, 0, 0, TimeSpan.FromHours(2));
        var created = Assert.IsType<ObjectResult>((await controller.Borrow(new Api.BorrowBookRequest(7, 2, offsetTime), cancellation.Token)).Result);
        Assert.Equal(201, created.StatusCode);
        Assert.Equal(new Api.LoanResponse(9, 7, 2, Start, null), Assert.IsType<Api.LoanResponse>(created.Value));
        var result = Assert.IsType<OkObjectResult>((await controller.Return(9, new Api.ReturnBookRequest(offsetTime.AddDays(3)), cancellation.Token)).Result);
        Assert.Equal(new Api.LoanResponse(9, 7, 2, Start, Start.AddDays(3)), Assert.IsType<Api.LoanResponse>(result.Value));
        rpc.VerifyAll();
    }

    [Fact]
    public async Task InsightsControllerMapsAllReportsFromMockedRpc()
    {
        var book = new BookRankingReply { BookId = 7, Title = "Dune", BorrowCount = 3 };
        rpc.Setup(client => client.MostBorrowedBooksAsync(It.Is<LimitRequest>(request => request.Limit == 2),
            It.IsAny<Metadata>(), It.IsAny<DateTime?>(), cancellation.Token)).Returns(Reply(new BookRankingsReply { Books = { book } }));
        rpc.Setup(client => client.TopBorrowersAsync(It.Is<TimeFrameRequest>(request => request.From.ToDateTime() == Start && request.To.ToDateTime() == Start.AddMonths(1) && request.Limit == 2),
            It.IsAny<Metadata>(), It.IsAny<DateTime?>(), cancellation.Token))
            .Returns(Reply(new BorrowerRankingsReply { Borrowers = { new BorrowerRankingReply { BorrowerId = 2, Name = "Alice", BorrowCount = 4 } } }));
        rpc.Setup(client => client.ReadingPaceAsync(It.Is<IdRequest>(request => request.Id == 9), It.IsAny<Metadata>(), It.IsAny<DateTime?>(), cancellation.Token))
            .Returns(Reply(new ReadingPaceReply { LoanId = 9, BorrowerId = 2, BookId = 7, Days = 3, PagesPerDay = 100 }));
        rpc.Setup(client => client.RelatedBooksAsync(It.Is<RelatedBooksRequest>(request => request.BookId == 1 && request.Limit == 2),
            It.IsAny<Metadata>(), It.IsAny<DateTime?>(), cancellation.Token)).Returns(Reply(new BookRankingsReply { Books = { book } }));
        var controller = new InsightsController(rpc.Object);
        var most = Assert.IsType<OkObjectResult>((await controller.MostBorrowedBooks(2, cancellation.Token)).Result);
        Assert.Equal(new Api.BookRankingResponse(7, "Dune", 3), Assert.Single(Assert.IsAssignableFrom<IReadOnlyList<Api.BookRankingResponse>>(most.Value)));
        var top = Assert.IsType<OkObjectResult>((await controller.TopBorrowers(new DateTimeOffset(Start), new DateTimeOffset(Start.AddMonths(1)), 2, cancellation.Token)).Result);
        Assert.Equal(new Api.BorrowerRankingResponse(2, "Alice", 4), Assert.Single(Assert.IsAssignableFrom<IReadOnlyList<Api.BorrowerRankingResponse>>(top.Value)));
        var pace = Assert.IsType<OkObjectResult>((await controller.ReadingPace(9, cancellation.Token)).Result);
        Assert.Equal(new Api.ReadingPaceResponse(9, 2, 7, 3, 100), Assert.IsType<Api.ReadingPaceResponse>(pace.Value));
        var related = Assert.IsType<OkObjectResult>((await controller.RelatedBooks(1, 2, cancellation.Token)).Result);
        Assert.Equal(new Api.BookRankingResponse(7, "Dune", 3), Assert.Single(Assert.IsAssignableFrom<IReadOnlyList<Api.BookRankingResponse>>(related.Value)));
        rpc.VerifyAll();
    }

    [Fact]
    public async Task RpcFailuresPropagateToTheExceptionHandler()
    {
        var failure = new RpcException(new Status(StatusCode.Unavailable, "Service unavailable."));
        rpc.Setup(client => client.GetBooksAsync(It.IsAny<Empty>(), It.IsAny<Metadata>(), It.IsAny<DateTime?>(), cancellation.Token)).Throws(failure);
        var error = await Assert.ThrowsAsync<RpcException>(() => new BooksController(rpc.Object).Get(cancellation.Token));
        Assert.Same(failure, error);
    }

    public void Dispose() => cancellation.Dispose();
}
