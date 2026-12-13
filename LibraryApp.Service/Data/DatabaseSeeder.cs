using Microsoft.Extensions.Logging;

namespace LibraryApp.Service.Data;

public static class DatabaseSeeder
{
    public static async Task<bool> SeedAsync(ILibraryRepository repository, ILogger logger, CancellationToken cancellationToken = default)
    {
        Book[] books =
        [
            new() { Title = "Dune", Author = "Frank Herbert", PageCount = 300 },
            new() { Title = "Foundation", Author = "Isaac Asimov", PageCount = 240 },
            new() { Title = "The Hobbit", Author = "J. R. R. Tolkien", PageCount = 310 },
            new() { Title = "1984", Author = "George Orwell", PageCount = 328 },
            new() { Title = "Pride and Prejudice", Author = "Jane Austen", PageCount = 432 },
            new() { Title = "Jane Eyre", Author = "Charlotte Bronte", PageCount = 500 },
            new() { Title = "Wuthering Heights", Author = "Emily Bronte", PageCount = 416 },
            new() { Title = "Moby-Dick", Author = "Herman Melville", PageCount = 635 },
            new() { Title = "War and Peace", Author = "Leo Tolstoy", PageCount = 1225 },
            new() { Title = "Crime and Punishment", Author = "Fyodor Dostoevsky", PageCount = 671 },
            new() { Title = "The Brothers Karamazov", Author = "Fyodor Dostoevsky", PageCount = 824 },
            new() { Title = "Anna Karenina", Author = "Leo Tolstoy", PageCount = 864 },
            new() { Title = "Great Expectations", Author = "Charles Dickens", PageCount = 544 },
            new() { Title = "A Tale of Two Cities", Author = "Charles Dickens", PageCount = 448 },
            new() { Title = "Oliver Twist", Author = "Charles Dickens", PageCount = 480 },
            new() { Title = "David Copperfield", Author = "Charles Dickens", PageCount = 882 },
            new() { Title = "Sense and Sensibility", Author = "Jane Austen", PageCount = 409 },
            new() { Title = "Emma", Author = "Jane Austen", PageCount = 474 },
            new() { Title = "Persuasion", Author = "Jane Austen", PageCount = 249 },
            new() { Title = "Little Women", Author = "Louisa May Alcott", PageCount = 449 },
            new() { Title = "The Secret Garden", Author = "Frances Hodgson Burnett", PageCount = 331 },
            new() { Title = "A Little Princess", Author = "Frances Hodgson Burnett", PageCount = 242 },
            new() { Title = "Anne of Green Gables", Author = "L. M. Montgomery", PageCount = 320 },
            new() { Title = "The Wind in the Willows", Author = "Kenneth Grahame", PageCount = 256 },
            new() { Title = "Alice's Adventures in Wonderland", Author = "Lewis Carroll", PageCount = 192 },
            new() { Title = "Through the Looking-Glass", Author = "Lewis Carroll", PageCount = 224 },
            new() { Title = "Treasure Island", Author = "Robert Louis Stevenson", PageCount = 240 },
            new() { Title = "Kidnapped", Author = "Robert Louis Stevenson", PageCount = 288 },
            new() { Title = "The Adventures of Tom Sawyer", Author = "Mark Twain", PageCount = 274 },
            new() { Title = "Adventures of Huckleberry Finn", Author = "Mark Twain", PageCount = 366 },
            new() { Title = "The Call of the Wild", Author = "Jack London", PageCount = 128 },
            new() { Title = "White Fang", Author = "Jack London", PageCount = 272 },
            new() { Title = "The Jungle Book", Author = "Rudyard Kipling", PageCount = 277 },
            new() { Title = "The Time Machine", Author = "H. G. Wells", PageCount = 118 },
            new() { Title = "The War of the Worlds", Author = "H. G. Wells", PageCount = 192 },
            new() { Title = "The Invisible Man", Author = "H. G. Wells", PageCount = 192 },
            new() { Title = "Twenty Thousand Leagues Under the Seas", Author = "Jules Verne", PageCount = 426 },
            new() { Title = "Journey to the Centre of the Earth", Author = "Jules Verne", PageCount = 240 },
            new() { Title = "Around the World in Eighty Days", Author = "Jules Verne", PageCount = 288 },
            new() { Title = "The Count of Monte Cristo", Author = "Alexandre Dumas", PageCount = 1276 },
            new() { Title = "The Three Musketeers", Author = "Alexandre Dumas", PageCount = 625 },
            new() { Title = "Les Miserables", Author = "Victor Hugo", PageCount = 1463 },
            new() { Title = "The Hunchback of Notre-Dame", Author = "Victor Hugo", PageCount = 512 },
            new() { Title = "Dracula", Author = "Bram Stoker", PageCount = 418 },
            new() { Title = "Frankenstein", Author = "Mary Shelley", PageCount = 280 },
            new() { Title = "The Picture of Dorian Gray", Author = "Oscar Wilde", PageCount = 254 },
            new() { Title = "The Adventures of Sherlock Holmes", Author = "Arthur Conan Doyle", PageCount = 307 },
            new() { Title = "The Hound of the Baskervilles", Author = "Arthur Conan Doyle", PageCount = 256 },
            new() { Title = "A Study in Scarlet", Author = "Arthur Conan Doyle", PageCount = 188 },
            new() { Title = "The Sign of the Four", Author = "Arthur Conan Doyle", PageCount = 160 }
        ];
        Borrower[] borrowers =
        [
            new() { Name = "Demo Reader One" },
            new() { Name = "Demo Reader Two" },
            new() { Name = "Demo Reader Three" },
            .. Enumerable.Range(4, 27).Select(number => new Borrower { Name = $"Demo Reader {number:D2}" })
        ];
        var start = new DateTime(2026, 11, 1, 8, 0, 0, DateTimeKind.Utc);
        Loan[] loans =
        [
            new() { Book = books[0], Borrower = borrowers[0], BorrowedAt = start.AddDays(2), ReturnedAt = start.AddDays(5) },
            new() { Book = books[1], Borrower = borrowers[0], BorrowedAt = start.AddDays(4).AddHours(2), ReturnedAt = start.AddDays(7).AddHours(1) },
            new() { Book = books[2], Borrower = borrowers[0], BorrowedAt = start.AddDays(9).AddHours(3), ReturnedAt = start.AddDays(14).AddHours(2) },
            new() { Book = books[0], Borrower = borrowers[1], BorrowedAt = start.AddDays(12).AddHours(1), ReturnedAt = start.AddDays(17).AddHours(2) },
            new() { Book = books[1], Borrower = borrowers[1], BorrowedAt = start.AddDays(18).AddHours(3), ReturnedAt = start.AddDays(22) },
            new() { Book = books[0], Borrower = borrowers[2], BorrowedAt = start.AddDays(26).AddHours(2), ReturnedAt = start.AddDays(32).AddHours(1) },
            new() { Book = books[3], Borrower = borrowers[2], BorrowedAt = start.AddDays(10).AddHours(1), ReturnedAt = start.AddDays(13).AddHours(3) },
            new() { Book = books[2], Borrower = borrowers[1], BorrowedAt = start.AddDays(30).AddHours(2) },
            new() { Book = books[1], Borrower = borrowers[2], BorrowedAt = start.AddDays(35).AddHours(1) },
            new() { Book = books[3], Borrower = borrowers[0], BorrowedAt = start.AddDays(33).AddHours(3), ReturnedAt = start.AddDays(37).AddHours(2) },
            new() { Book = books[4], Borrower = borrowers[3], BorrowedAt = start.AddDays(5).AddHours(2), ReturnedAt = start.AddDays(7).AddHours(1) },
            new() { Book = books[5], Borrower = borrowers[4], BorrowedAt = start.AddDays(16).AddHours(1), ReturnedAt = start.AddDays(21).AddHours(2) },
            new() { Book = books[6], Borrower = borrowers[5], BorrowedAt = start.AddDays(20).AddHours(3), ReturnedAt = start.AddDays(24).AddHours(1) },
            new() { Book = books[7], Borrower = borrowers[6], BorrowedAt = start.AddDays(23), ReturnedAt = start.AddDays(30).AddHours(2) },
            new() { Book = books[8], Borrower = borrowers[7], BorrowedAt = start.AddDays(25).AddHours(2), ReturnedAt = start.AddDays(35).AddHours(1) },
            new() { Book = books[9], Borrower = borrowers[8], BorrowedAt = start.AddDays(29).AddHours(1), ReturnedAt = start.AddDays(37).AddHours(3) },
            new() { Book = books[10], Borrower = borrowers[9], BorrowedAt = start.AddDays(36) },
            new() { Book = books[11], Borrower = borrowers[10], BorrowedAt = start.AddDays(39).AddHours(2) },
            new() { Book = books[12], Borrower = borrowers[11], BorrowedAt = start.AddDays(42).AddHours(1) },
            new() { Book = books[13], Borrower = borrowers[12], BorrowedAt = start.AddDays(44).AddHours(3) }
        ];

        if (!await repository.TrySeedAsync(books, borrowers, loans, cancellationToken))
        {
            logger.LogInformation("Demo seeding skipped: a library table already contains data. No records were changed.");
            return false;
        }
        logger.LogInformation("Demo data seeded: {BookCount} books, {BorrowerCount} borrowers, {LoanCount} related loans.",
            books.Length, borrowers.Length, loans.Length);
        logger.LogInformation("Demo reading pace: GET /api/insights/loans/{LoanId}/reading-pace (book {BookId}, borrower {BorrowerId}).",
            loans[0].Id, loans[0].BookId, loans[0].BorrowerId);
        return true;
    }
}

