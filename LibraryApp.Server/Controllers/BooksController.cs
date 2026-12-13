using Google.Protobuf.WellKnownTypes;
using LibraryApp.Server.Models;
using Microsoft.AspNetCore.Mvc;
using static LibraryApp.Contracts.LibraryRpc;

namespace LibraryApp.Server.Controllers;

[ApiController]
[Route("api/books")]
public sealed class BooksController(LibraryRpcClient rpcClient) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<BookResponse>>> Get(CancellationToken cancellationToken)
    {
        var reply = await rpcClient.GetBooksAsync(new Empty(), deadline: DateTime.UtcNow.AddSeconds(30), cancellationToken: cancellationToken);
        return Ok(reply.Books.Select(BookResponse.From).ToArray());
    }

    [HttpPost]
    [ProducesResponseType<BookResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<BookResponse>> Create(CreateBookRequest request, CancellationToken cancellationToken)
    {
        var reply = await rpcClient.CreateBookAsync(new Contracts.CreateBookRequest
        {
            Title = request.Title, Author = request.Author, PageCount = request.PageCount
        }, deadline: DateTime.UtcNow.AddSeconds(30), cancellationToken: cancellationToken);
        return Created("/api/books", BookResponse.From(reply));
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<BookResponse>> Update(int id, CreateBookRequest request, CancellationToken cancellationToken)
    {
        var reply = await rpcClient.UpdateBookAsync(new Contracts.UpdateBookRequest
        {
            Id = id, Title = request.Title, Author = request.Author, PageCount = request.PageCount
        }, deadline: DateTime.UtcNow.AddSeconds(30), cancellationToken: cancellationToken);
        return Ok(BookResponse.From(reply));
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await rpcClient.DeleteBookAsync(new Contracts.IdRequest { Id = id },
            deadline: DateTime.UtcNow.AddSeconds(30), cancellationToken: cancellationToken);
        return NoContent();
    }
}
