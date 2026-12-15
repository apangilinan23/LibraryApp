using System.Net;
using System.Net.Http.Json;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using LibraryApp.Contracts;
using LibraryApp.Server;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;
using Xunit;
using static LibraryApp.Contracts.LibraryRpc;

namespace LibraryApp.Tests;

[Trait("Category", "Functional")]
public sealed class FunctionalHttpPipelineTests
{
    private static AsyncUnaryCall<T> Reply<T>(T value) => new(
        Task.FromResult(value), Task.FromResult(new Metadata()), () => Status.DefaultSuccess,
        () => new Metadata(), () => { });

    [Fact]
    public async Task CreateBookUsesTheRealHttpPipelineAndGrpcClientBoundary()
    {
        var rpc = new Mock<LibraryRpcClient>(MockBehavior.Strict);
        rpc.Setup(client => client.CreateBookAsync(
            It.Is<Contracts.CreateBookRequest>(request => request.Title == "Dune" && request.Author == "Frank Herbert" && request.PageCount == 412),
            It.IsAny<Metadata>(), It.IsAny<DateTime?>(), It.IsAny<CancellationToken>()))
            .Returns(Reply(new BookReply { Id = 27, Title = "Dune", Author = "Frank Herbert", PageCount = 412, IsAvailable = true }));

        await using var factory = new WebApplicationFactory<ServerProgram>().WithWebHostBuilder(builder =>
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<LibraryRpcClient>();
                services.AddSingleton(rpc.Object);
            }));
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/books", new { title = "Dune", author = "Frank Herbert", pageCount = 412 });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("/api/books", response.Headers.Location?.ToString());
        var body = await response.Content.ReadFromJsonAsync<JsonBook>();
        Assert.NotNull(body);
        Assert.Equal(27, body.Id);
        Assert.Equal("Dune", body.Title);
        Assert.True(body.IsAvailable);
        rpc.VerifyAll();
    }

    [Fact]
    public async Task InvalidBookIsRejectedByRealModelValidationWithoutCallingGrpc()
    {
        var rpc = new Mock<LibraryRpcClient>(MockBehavior.Strict);
        await using var factory = new WebApplicationFactory<ServerProgram>().WithWebHostBuilder(builder =>
            builder.ConfigureServices(services =>
            {
                services.RemoveAll<LibraryRpcClient>();
                services.AddSingleton(rpc.Object);
            }));
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/books", new { title = " ", author = "", pageCount = 0 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        rpc.VerifyNoOtherCalls();
    }

    private sealed record JsonBook(int Id, string Title, string Author, int PageCount, bool IsAvailable);
}
