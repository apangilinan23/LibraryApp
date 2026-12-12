using LibraryApp.Service;
using LibraryApp.Service.Business;
using LibraryApp.Service.Data;
using Microsoft.EntityFrameworkCore;

var seedRequested = args.Contains("--seed", StringComparer.OrdinalIgnoreCase);
var builder = WebApplication.CreateBuilder(args.Where(arg => !string.Equals(arg, "--seed", StringComparison.OrdinalIgnoreCase)).ToArray());
builder.Services.AddGrpc(options => options.Interceptors.Add<BusinessExceptionInterceptor>());
builder.Services.AddScoped<ILibraryRepository, EfLibraryRepository>();
builder.Services.AddScoped<IBookService, BookService>();
builder.Services.AddScoped<IBorrowerService, BorrowerService>();
builder.Services.AddScoped<ILendingService, LendingService>();
builder.Services.AddScoped<IInsightsService, InsightsService>();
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
    await DatabaseSeeder.SeedAsync(scope.ServiceProvider.GetRequiredService<ILibraryRepository>(), app.Logger);
    return;
}
app.MapGrpcService<LibraryGrpcService>();
await app.RunAsync();

namespace LibraryApp.Service
{
    public partial class ServiceProgram;
}
