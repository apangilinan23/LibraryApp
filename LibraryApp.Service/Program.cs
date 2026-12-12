using LibraryApp.Service;
using LibraryApp.Service.Data;
using Microsoft.EntityFrameworkCore;

var seedRequested = args.Contains("--seed", StringComparer.OrdinalIgnoreCase);
var builder = WebApplication.CreateBuilder(args.Where(arg => !string.Equals(arg, "--seed", StringComparison.OrdinalIgnoreCase)).ToArray());
builder.Services.AddGrpc();
builder.Services.AddDbContext<LibraryDbContext>(options => options.UseSqlServer(
    builder.Configuration.GetConnectionString("LibraryApp")
    ?? throw new InvalidOperationException("ConnectionStrings:LibraryApp is required.")));
await using var app = builder.Build();
if (seedRequested)
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<LibraryDbContext>();
    if ((await db.Database.GetPendingMigrationsAsync()).Any())
    {
        throw new InvalidOperationException("Apply the database migrations manually before running the seeder.");
    }
    await DatabaseSeeder.SeedAsync(db, app.Logger);
    return;
}
app.MapGrpcService<LibraryGrpcService>();
await app.RunAsync();

namespace LibraryApp.Service
{
    public partial class ServiceProgram;
}
