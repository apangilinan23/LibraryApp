using Google.Protobuf.WellKnownTypes;
using LibraryApp.Server.Models;
using Microsoft.AspNetCore.Mvc;
using static LibraryApp.Contracts.LibraryRpc;

namespace LibraryApp.Server.Controllers;

[ApiController]
[Route("api/borrowers")]
public sealed class BorrowersController(LibraryRpcClient library) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<BorrowerResponse>>> Get(CancellationToken cancellationToken)
    {
        var reply = await library.GetBorrowersAsync(new Empty(), deadline: DateTime.UtcNow.AddSeconds(30), cancellationToken: cancellationToken);
        return Ok(reply.Borrowers.Select(BorrowerResponse.From).ToArray());
    }

    [HttpPost]
    [ProducesResponseType<BorrowerResponse>(StatusCodes.Status201Created)]
    public async Task<ActionResult<BorrowerResponse>> Create(CreateBorrowerRequest request, CancellationToken cancellationToken)
    {
        var reply = await library.CreateBorrowerAsync(new Contracts.CreateBorrowerRequest { Name = request.Name },
            deadline: DateTime.UtcNow.AddSeconds(30), cancellationToken: cancellationToken);
        return Created("/api/borrowers", BorrowerResponse.From(reply));
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<BorrowerResponse>> Update(int id, CreateBorrowerRequest request, CancellationToken cancellationToken)
    {
        var reply = await library.UpdateBorrowerAsync(new Contracts.UpdateBorrowerRequest { Id = id, Name = request.Name },
            deadline: DateTime.UtcNow.AddSeconds(30), cancellationToken: cancellationToken);
        return Ok(BorrowerResponse.From(reply));
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await library.DeleteBorrowerAsync(new Contracts.IdRequest { Id = id },
            deadline: DateTime.UtcNow.AddSeconds(30), cancellationToken: cancellationToken);
        return NoContent();
    }
}
