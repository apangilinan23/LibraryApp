using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LibraryApp.Service.Data;

public static class DatabaseSeeder
{
    public static async Task<bool> SeedAsync(LibraryDbContext db, ILogger logger, CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        if (await db.Books.AnyAsync(cancellationToken) || await db.Borrowers.AnyAsync(cancellationToken)
            || await db.Loans.AnyAsync(cancellationToken))
        {
            logger.LogInformation("Demo seeding skipped: a library table already contains data. No records were changed.");
            return false;
        }

        Book[] books =
        [
            new() { Title = "Dune", Author = "Frank Herbert", PageCount = 300 },
            new() { Title = "Foundation", Author = "Isaac Asimov", PageCount = 240 },
            new() { Title = "The Hobbit", Author = "J. R. R. Tolkien", PageCount = 310 },
            new() { Title = "1984", Author = "George Orwell", PageCount = 328 },
            new() { Title = "Pride and Prejudice", Author = "Jane Austen", PageCount = 432 }
        ];
        Borrower[] borrowers =
        [
            new() { Name = "Demo Reader One" },
            new() { Name = "Demo Reader Two" },
            new() { Name = "Demo Reader Three" }
        ];
        var start = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        Loan[] loans =
        [
            new() { Book = books[0], Borrower = borrowers[0], BorrowedAt = start, ReturnedAt = start.AddDays(3) },
            new() { Book = books[1], Borrower = borrowers[0], BorrowedAt = start.AddDays(4), ReturnedAt = start.AddDays(7) },
            new() { Book = books[2], Borrower = borrowers[0], BorrowedAt = start.AddDays(8), ReturnedAt = start.AddDays(13) },
            new() { Book = books[0], Borrower = borrowers[1], BorrowedAt = start.AddDays(4), ReturnedAt = start.AddDays(9) },
            new() { Book = books[1], Borrower = borrowers[1], BorrowedAt = start.AddDays(9), ReturnedAt = start.AddDays(13) },
            new() { Book = books[0], Borrower = borrowers[2], BorrowedAt = start.AddDays(11), ReturnedAt = start.AddDays(17) },
            new() { Book = books[3], Borrower = borrowers[2], BorrowedAt = start.AddDays(19), ReturnedAt = start.AddDays(23) },
            new() { Book = books[2], Borrower = borrowers[1], BorrowedAt = start.AddDays(15) },
            new() { Book = books[1], Borrower = borrowers[2], BorrowedAt = start.AddDays(19) },
            new() { Book = books[3], Borrower = borrowers[0], BorrowedAt = start.AddDays(24), ReturnedAt = start.AddDays(28) }
        ];

        db.Books.AddRange(books);
        db.Borrowers.AddRange(borrowers);
        db.Loans.AddRange(loans);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        logger.LogInformation("Demo data seeded: {BookCount} books, {BorrowerCount} borrowers, {LoanCount} related loans.",
            books.Length, borrowers.Length, loans.Length);
        logger.LogInformation("Demo reading pace: GET /api/insights/loans/{LoanId}/reading-pace (book {BookId}, borrower {BorrowerId}).",
            loans[0].Id, loans[0].BookId, loans[0].BorrowerId);
        return true;
    }
}

