using Microsoft.EntityFrameworkCore;

namespace LibraryApp.Service.Data;

public sealed class LibraryDbContext(DbContextOptions<LibraryDbContext> options) : DbContext(options)
{
    public DbSet<Book> Books => Set<Book>();
    public DbSet<Borrower> Borrowers => Set<Borrower>();
    public DbSet<Loan> Loans => Set<Loan>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Book>(entity =>
        {
            entity.ToTable(nameof(Book), table => table.HasCheckConstraint("CK_Book_PageCount", "[PageCount] > 0"));
            entity.Property(book => book.Title).HasMaxLength(200).IsRequired();
            entity.Property(book => book.Author).HasMaxLength(200).IsRequired();
        });
        modelBuilder.Entity<Borrower>(entity =>
        {
            entity.ToTable(nameof(Borrower));
            entity.Property(borrower => borrower.Name).HasMaxLength(200).IsRequired();
        });
        modelBuilder.Entity<Loan>(entity =>
        {
            entity.ToTable(nameof(Loan), table => table.HasCheckConstraint(
                "CK_Loan_ReturnedAt", "[ReturnedAt] IS NULL OR [ReturnedAt] > [BorrowedAt]"));
            entity.HasOne(loan => loan.Book).WithMany(book => book.Loans)
                .HasForeignKey(loan => loan.BookId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(loan => loan.Borrower).WithMany(borrower => borrower.Loans)
                .HasForeignKey(loan => loan.BorrowerId).OnDelete(DeleteBehavior.Restrict);
            entity.HasIndex(loan => loan.BookId).IsUnique().HasFilter("[ReturnedAt] IS NULL")
                .HasDatabaseName("IX_Loan_ActiveBook");
            entity.HasIndex(loan => new { loan.BorrowerId, loan.BorrowedAt });
            entity.HasIndex(loan => loan.BorrowedAt);
            entity.Property(loan => loan.ReturnedAt).IsConcurrencyToken();
            entity.Property(loan => loan.BorrowedAt).HasConversion(
                value => value, value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
            entity.Property(loan => loan.ReturnedAt).HasConversion(
                value => value, value => value.HasValue ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc) : (DateTime?)null);
        });
    }
}
