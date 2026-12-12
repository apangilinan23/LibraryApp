using System.ComponentModel.DataAnnotations;
using Google.Protobuf.WellKnownTypes;
using LibraryApp.Contracts;
using LibraryApp.Server.Models;
using Microsoft.AspNetCore.Mvc;
using static LibraryApp.Contracts.LibraryRpc;

namespace LibraryApp.Server.Controllers;

[ApiController]
[Route("api/insights")]
public sealed class InsightsController(LibraryRpcClient library) : ControllerBase
{
    [HttpGet("most-borrowed-books")]
    public async Task<ActionResult<IReadOnlyList<BookRankingResponse>>> MostBorrowedBooks([FromQuery] int limit = 10,
        CancellationToken cancellationToken = default)
    {
        var reply = await library.MostBorrowedBooksAsync(new LimitRequest { Limit = limit },
            deadline: DateTime.UtcNow.AddSeconds(30), cancellationToken: cancellationToken);
        return Ok(reply.Books.Select(BookRankingResponse.From).ToArray());
    }

    [HttpGet("top-borrowers")]
    public async Task<ActionResult<IReadOnlyList<BorrowerRankingResponse>>> TopBorrowers(
        [FromQuery, Required] DateTimeOffset? from, [FromQuery, Required] DateTimeOffset? to,
        [FromQuery] int limit = 10, CancellationToken cancellationToken = default)
    {
        var reply = await library.TopBorrowersAsync(new TimeFrameRequest
        {
            From = Timestamp.FromDateTime(from!.Value.UtcDateTime), To = Timestamp.FromDateTime(to!.Value.UtcDateTime), Limit = limit
        }, deadline: DateTime.UtcNow.AddSeconds(30), cancellationToken: cancellationToken);
        return Ok(reply.Borrowers.Select(borrower => new BorrowerRankingResponse(borrower.BorrowerId, borrower.Name, borrower.BorrowCount)).ToArray());
    }

    [HttpGet("loans/{id}/reading-pace")]
    public async Task<ActionResult<ReadingPaceResponse>> ReadingPace(int id, CancellationToken cancellationToken)
    {
        var reply = await library.ReadingPaceAsync(new IdRequest { Id = id },
            deadline: DateTime.UtcNow.AddSeconds(30), cancellationToken: cancellationToken);
        return Ok(new ReadingPaceResponse(reply.LoanId, reply.BorrowerId, reply.BookId, reply.Days, reply.PagesPerDay));
    }

    [HttpGet("books/{id}/related")]
    public async Task<ActionResult<IReadOnlyList<BookRankingResponse>>> RelatedBooks(int id, [FromQuery] int limit = 10,
        CancellationToken cancellationToken = default)
    {
        var reply = await library.RelatedBooksAsync(new RelatedBooksRequest { BookId = id, Limit = limit },
            deadline: DateTime.UtcNow.AddSeconds(30), cancellationToken: cancellationToken);
        return Ok(reply.Books.Select(BookRankingResponse.From).ToArray());
    }
}
