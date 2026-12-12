using LibraryApp.Service.Data;
using Microsoft.EntityFrameworkCore;

namespace LibraryApp.Service.Business;

public interface IBorrowerService
{
    Task<BorrowerDetails> CreateAsync(string name, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BorrowerDetails>> GetAsync(CancellationToken cancellationToken = default);
}

public sealed class BorrowerService(LibraryDbContext db) : IBorrowerService
{
    public async Task<BorrowerDetails> CreateAsync(string name, CancellationToken cancellationToken = default)
    {
        var borrower = new Borrower { Name = BusinessValidation.RequiredText(name, "Name") };
        db.Borrowers.Add(borrower);
        await db.SaveChangesAsync(cancellationToken);
        return new BorrowerDetails(borrower.Id, borrower.Name);
    }

    public async Task<IReadOnlyList<BorrowerDetails>> GetAsync(CancellationToken cancellationToken = default) =>
        await db.Borrowers.AsNoTracking().OrderBy(borrower => borrower.Id)
            .Select(borrower => new BorrowerDetails(borrower.Id, borrower.Name)).ToListAsync(cancellationToken);
}
