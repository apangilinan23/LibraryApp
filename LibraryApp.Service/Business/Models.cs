namespace LibraryApp.Service.Business;

public sealed record BookDetails(int Id, string Title, string Author, int PageCount, bool IsAvailable);
public sealed record BorrowerDetails(int Id, string Name);
public sealed record LoanDetails(int Id, int BookId, int BorrowerId, DateTime BorrowedAt, DateTime? ReturnedAt);
public sealed record BookRanking(int BookId, string Title, int BorrowCount);
public sealed record BorrowerRanking(int BorrowerId, string Name, int BorrowCount);
public sealed record ReadingPaceDetails(int LoanId, int BorrowerId, int BookId, double Days, double PagesPerDay);
