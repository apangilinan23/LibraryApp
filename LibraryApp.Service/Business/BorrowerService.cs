using LibraryApp.Service.Data;

namespace LibraryApp.Service.Business;

public interface IBorrowerService
{
    Task<BorrowerDetails> CreateAsync(string name, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<BorrowerDetails>> GetAsync(CancellationToken cancellationToken = default);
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
}
