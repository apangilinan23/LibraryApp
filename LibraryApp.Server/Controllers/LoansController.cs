using Google.Protobuf.WellKnownTypes;
using LibraryApp.Server.Models;
using Microsoft.AspNetCore.Mvc;
using static LibraryApp.Contracts.LibraryRpc;

namespace LibraryApp.Server.Controllers;

[ApiController]
[Route("api/loans")]
public sealed class LoansController(LibraryRpcClient library) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType<LoanResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<LoanResponse>> Borrow(Models.BorrowBookRequest request, CancellationToken cancellationToken)
    {
        var reply = await library.BorrowBookAsync(new Contracts.BorrowBookRequest
        {
            BookId = request.BookId, BorrowerId = request.BorrowerId,
            BorrowedAt = Timestamp.FromDateTime(request.BorrowedAt!.Value.UtcDateTime)
        }, deadline: DateTime.UtcNow.AddSeconds(30), cancellationToken: cancellationToken);
        return StatusCode(StatusCodes.Status201Created, LoanResponse.From(reply));
    }

    [HttpPut("{id}/return")]
    public async Task<ActionResult<LoanResponse>> Return(int id, Models.ReturnBookRequest request, CancellationToken cancellationToken)
    {
        var reply = await library.ReturnBookAsync(new Contracts.ReturnBookRequest
        {
            LoanId = id, ReturnedAt = Timestamp.FromDateTime(request.ReturnedAt!.Value.UtcDateTime)
        }, deadline: DateTime.UtcNow.AddSeconds(30), cancellationToken: cancellationToken);
        return Ok(LoanResponse.From(reply));
    }
}
