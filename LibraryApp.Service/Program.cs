using LibraryApp.Service;
using LibraryApp.Service.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddGrpc();
builder.Services.AddDbContext<LibraryDbContext>(options => options.UseSqlServer(
    builder.Configuration.GetConnectionString("LibraryApp")
    ?? throw new InvalidOperationException("ConnectionStrings:LibraryApp is required.")));
var app = builder.Build();
app.MapGrpcService<LibraryGrpcService>();
app.Run();

namespace LibraryApp.Service
{
    public partial class ServiceProgram;
}
