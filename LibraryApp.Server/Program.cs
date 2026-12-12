using LibraryApp.Contracts;
using LibraryApp.Server;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GrpcExceptionHandler>();
builder.Services.AddGrpcClient<LibraryRpc.LibraryRpcClient>(options =>
    options.Address = new Uri(builder.Configuration["LibraryService:Address"]
        ?? throw new InvalidOperationException("LibraryService:Address is required.")));

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseSwagger();
app.UseSwaggerUI();
app.UseHttpsRedirection();
app.MapControllers();
app.Run();

namespace LibraryApp.Server
{
    public partial class ServerProgram;
}
