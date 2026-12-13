using Google.Protobuf.WellKnownTypes;
using LibraryApp.Server.Models;
using Microsoft.AspNetCore.Mvc;
using static LibraryApp.Contracts.LibraryRpc;

namespace LibraryApp.Server.Controllers;

[ApiController]
[Route("api/loans")]
public sealed class LoansController(LibraryRpcClient library) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<LoanResponse>>> Get(CancellationToken cancellationToken)
    {
        var reply = await library.GetLoansAsync(new Empty(), deadline: DateTime.UtcNow.AddSeconds(30), cancellationToken: cancellationToken);
        return Ok(reply.Loans.Select(LoanResponse.From).ToArray());
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<LoanResponse>> Get(int id, CancellationToken cancellationToken)
    {
        var reply = await library.GetLoanAsync(new Contracts.IdRequest { Id = id },
            deadline: DateTime.UtcNow.AddSeconds(30), cancellationToken: cancellationToken);
        return Ok(LoanResponse.From(reply));
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await library.DeleteLoanAsync(new Contracts.IdRequest { Id = id },
            deadline: DateTime.UtcNow.AddSeconds(30), cancellationToken: cancellationToken);
        return NoContent();
    }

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
