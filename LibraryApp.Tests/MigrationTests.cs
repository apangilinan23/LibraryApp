using LibraryApp.Service.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Xunit;

namespace LibraryApp.Tests;

[Trait("Category", "Integration")]
public sealed class MigrationTests
{
    [Fact]
    public void SqlServerMigrationMatchesModelAndCreatesSingularTablesWithConstraints()
    {
        var options = new DbContextOptionsBuilder<LibraryDbContext>()
            .UseSqlServer("Server=Adrian\\SQLEXPRESS;Database=LibraryApp;Trusted_Connection=True;TrustServerCertificate=True")
            .Options;
        using var db = new LibraryDbContext(options);
        var migrations = db.GetService<IMigrationsAssembly>();
        var entry = Assert.Single(migrations.Migrations);
        var migration = migrations.CreateMigration(entry.Value, "Microsoft.EntityFrameworkCore.SqlServer");
        var tables = migration.UpOperations.OfType<CreateTableOperation>().ToArray();
        Assert.Equal(new[] { "Book", "Borrower", "Loan" }, tables.Select(table => table.Name).OrderBy(name => name));
        var loan = tables.Single(table => table.Name == "Loan");
        Assert.Equal(new[] { "Book", "Borrower" }, loan.ForeignKeys.Select(key => key.PrincipalTable).OrderBy(name => name));
        Assert.Single(loan.CheckConstraints);
        var index = migration.UpOperations.OfType<CreateIndexOperation>().Single(index => index.Name == "IX_Loan_ActiveBook");
        Assert.True(index.IsUnique);
        Assert.Equal("[ReturnedAt] IS NULL", index.Filter);
        Assert.False(db.Database.HasPendingModelChanges());
        var sql = db.GetService<IMigrator>().GenerateScript(options: MigrationsSqlGenerationOptions.Idempotent);
        Assert.Contains("CREATE TABLE [Book]", sql);
        Assert.Contains("CREATE TABLE [Borrower]", sql);
        Assert.Contains("CREATE TABLE [Loan]", sql);
        Assert.Contains("CREATE UNIQUE INDEX [IX_Loan_ActiveBook]", sql);
    }
}
