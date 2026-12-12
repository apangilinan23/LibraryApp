using System.Text.Json;
using Grpc.Core;
using LibraryApp.Server;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace LibraryApp.Tests;

[Trait("Category", "Unit")]
public sealed class GrpcExceptionHandlerTests
{
    [Theory]
    [InlineData(StatusCode.InvalidArgument, 400)]
    [InlineData(StatusCode.NotFound, 404)]
    [InlineData(StatusCode.FailedPrecondition, 409)]
    [InlineData(StatusCode.AlreadyExists, 409)]
    [InlineData(StatusCode.Aborted, 409)]
    [InlineData(StatusCode.Unavailable, 503)]
    [InlineData(StatusCode.DeadlineExceeded, 504)]
    [InlineData(StatusCode.Unknown, 500)]
    public async Task RpcErrorsProduceLoggedProblemDetailsWithoutExposingServerFailures(StatusCode code, int status)
    {
        var logger = new Mock<ILogger<GrpcExceptionHandler>>();
        var services = new Mock<IServiceProvider>(MockBehavior.Strict);
        services.Setup(provider => provider.GetService(typeof(IOptions<Microsoft.AspNetCore.Http.Json.JsonOptions>)))
            .Returns(Options.Create(new Microsoft.AspNetCore.Http.Json.JsonOptions()));
        var context = new DefaultHttpContext { RequestServices = services.Object };
        context.Request.Path = "/api/books";
        using var body = new MemoryStream();
        context.Response.Body = body;
        var exception = new RpcException(new Status(code, "Service detail."));
        Assert.True(await new GrpcExceptionHandler(logger.Object).TryHandleAsync(context, exception, CancellationToken.None));
        Assert.Equal(status, context.Response.StatusCode);
        Assert.Equal("application/problem+json", context.Response.ContentType?.Split(';')[0]);
        using var document = JsonDocument.Parse(body.ToArray());
        Assert.Equal(status, document.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("/api/books", document.RootElement.GetProperty("instance").GetString());
        Assert.Equal(status < 500 ? "Service detail." : "The library service could not complete the request.",
            document.RootElement.GetProperty("detail").GetString());
        logger.Verify(log => log.Log(LogLevel.Warning, It.IsAny<EventId>(), It.IsAny<It.IsAnyType>(), exception,
            It.IsAny<Func<It.IsAnyType, Exception?, string>>()), Times.Once);
    }

    [Fact]
    public async Task NonRpcExceptionsAreLeftForOtherHandlers()
    {
        var logger = new Mock<ILogger<GrpcExceptionHandler>>(MockBehavior.Strict);
        Assert.False(await new GrpcExceptionHandler(logger.Object).TryHandleAsync(new DefaultHttpContext(),
            new InvalidOperationException("Not a gRPC failure."), CancellationToken.None));
        logger.VerifyNoOtherCalls();
    }
}
