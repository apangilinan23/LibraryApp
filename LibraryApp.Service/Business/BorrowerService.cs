using LibraryApp.Service.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace LibraryApp.Service.Business;

public interface IBorrowerService
{
    Task<BorrowerDetails> CreateAsync(string name, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BorrowerDetails>> GetAsync(CancellationToken cancellationToken = default);
    Task<BorrowerDetails> UpdateAsync(int id, string name, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public sealed class BorrowerService(ILibraryRepository repository) : IBorrowerService
{
    public async Task<BorrowerDetails> CreateAsync(string name, CancellationToken cancellationToken = default)
    {
        var borrower = new Borrower { Name = BusinessValidation.RequiredText(name, "Name") };
        repository.AddBorrower(borrower);
        await repository.SaveChangesAsync(cancellationToken);
        return new BorrowerDetails(borrower.Id, borrower.Name);
    }

    public Task<IReadOnlyList<BorrowerDetails>> GetAsync(CancellationToken cancellationToken = default) =>
        repository.GetBorrowersAsync(cancellationToken);

    public async Task<BorrowerDetails> UpdateAsync(int id, string name, CancellationToken cancellationToken = default)
    {
        BusinessValidation.PositiveId(id);
        name = BusinessValidation.RequiredText(name, "Name");
        var borrower = await repository.FindBorrowerAsync(id, cancellationToken) ?? throw LibraryBusinessException.Missing("Borrower");
        borrower.Name = name;
        try
        {
            await repository.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw LibraryBusinessException.Conflict("Borrower was changed by another request.", exception);
        }
        return new BorrowerDetails(borrower.Id, borrower.Name);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        BusinessValidation.PositiveId(id);
        var borrower = await repository.FindBorrowerAsync(id, cancellationToken) ?? throw LibraryBusinessException.Missing("Borrower");
        if (await repository.HasBorrowerLoansAsync(id, cancellationToken))
            throw LibraryBusinessException.Conflict("Borrower has loans and cannot be deleted.");
        repository.RemoveBorrower(borrower);
        try
        {
            await repository.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 547 })
        {
            throw LibraryBusinessException.Conflict("Borrower has loans and cannot be deleted.", exception);
        }
        catch (DbUpdateConcurrencyException exception)
        {
            throw LibraryBusinessException.Conflict("Borrower was changed by another request.", exception);
        }
    }
}
