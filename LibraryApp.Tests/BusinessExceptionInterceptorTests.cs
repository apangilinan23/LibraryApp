using Grpc.Core;
using LibraryApp.Contracts;
using LibraryApp.Service;
using LibraryApp.Service.Business;
using Moq;
using Xunit;

namespace LibraryApp.Tests;

[Trait("Category", "Unit")]
public sealed class BusinessExceptionInterceptorTests
{
    [Theory]
    [InlineData(BusinessErrorKind.InvalidInput, StatusCode.InvalidArgument)]
    [InlineData(BusinessErrorKind.NotFound, StatusCode.NotFound)]
    [InlineData(BusinessErrorKind.Conflict, StatusCode.FailedPrecondition)]
    public async Task BusinessFailuresMapToGrpcStatusesAndPreserveDetails(BusinessErrorKind kind, StatusCode expectedStatus)
    {
        var failure = kind switch
        {
            BusinessErrorKind.InvalidInput => LibraryBusinessException.Invalid("Invalid request."),
            BusinessErrorKind.NotFound => LibraryBusinessException.Missing("Book"),
            BusinessErrorKind.Conflict => LibraryBusinessException.Conflict("Book is already on loan."),
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
        var request = new IdRequest { Id = 12 };
        var context = new Mock<ServerCallContext>(MockBehavior.Strict);
        var continuation = new Mock<UnaryServerMethod<IdRequest, ReadingPaceReply>>(MockBehavior.Strict);
        continuation.Setup(call => call(request, context.Object)).ThrowsAsync(failure);
        var error = await Assert.ThrowsAsync<RpcException>(() => new BusinessExceptionInterceptor()
            .UnaryServerHandler(request, context.Object, continuation.Object));
        Assert.Equal(expectedStatus, error.StatusCode);
        Assert.Equal(failure.Message, error.Status.Detail);
        continuation.Verify(call => call(request, context.Object), Times.Once);
    }

    [Fact]
    public async Task SuccessfulContinuationReceivesOriginalRequestAndContext()
    {
        var request = new IdRequest { Id = 12 };
        var context = new Mock<ServerCallContext>(MockBehavior.Strict);
        var expected = new ReadingPaceReply { LoanId = 12, BorrowerId = 4, BookId = 7, Days = 3, PagesPerDay = 100 };
        var continuation = new Mock<UnaryServerMethod<IdRequest, ReadingPaceReply>>(MockBehavior.Strict);
        continuation.Setup(call => call(request, context.Object)).ReturnsAsync(expected);
        var reply = await new BusinessExceptionInterceptor().UnaryServerHandler(request, context.Object, continuation.Object);
        Assert.Same(expected, reply);
        continuation.Verify(call => call(request, context.Object), Times.Once);
    }

    [Fact]
    public async Task UnexpectedFailuresAreNotDisguisedAsBusinessErrors()
    {
        var request = new IdRequest { Id = 12 };
        var context = new Mock<ServerCallContext>(MockBehavior.Strict);
        var failure = new InvalidOperationException("Unexpected failure.");
        var continuation = new Mock<UnaryServerMethod<IdRequest, ReadingPaceReply>>(MockBehavior.Strict);
        continuation.Setup(call => call(request, context.Object)).ThrowsAsync(failure);
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => new BusinessExceptionInterceptor()
            .UnaryServerHandler(request, context.Object, continuation.Object));
        Assert.Same(failure, error);
        continuation.Verify(call => call(request, context.Object), Times.Once);
    }
}
