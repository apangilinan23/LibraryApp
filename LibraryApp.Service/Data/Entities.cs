namespace LibraryApp.Service.Data;

public sealed class Book
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public int PageCount { get; set; }
    public List<Loan> Loans { get; set; } = [];
}

public sealed class Borrower
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public List<Loan> Loans { get; set; } = [];
}

public sealed class Loan
{
    public int Id { get; set; }
    public int BookId { get; set; }
    public Book Book { get; set; } = null!;
    public int BorrowerId { get; set; }
    public Borrower Borrower { get; set; } = null!;
    public DateTime BorrowedAt { get; set; }
    public DateTime? ReturnedAt { get; set; }
}
