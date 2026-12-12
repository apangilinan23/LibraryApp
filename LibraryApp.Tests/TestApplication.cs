using Grpc.Net.Client;
using LibraryApp.Contracts;
using LibraryApp.Server;
using LibraryApp.Service;
using LibraryApp.Service.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace LibraryApp.Tests;

internal sealed class TestApplication : IAsyncDisposable
{
    private readonly SqliteConnection connection = new("Data Source=:memory:");
    private readonly WebApplicationFactory<ServiceProgram> service;
    private readonly GrpcChannel channel;
    private WebApplicationFactory<ServerProgram>? api;

    public LibraryRpc.LibraryRpcClient Rpc { get; }

    public TestApplication()
    {
        connection.Open();
        service = new WebApplicationFactory<ServiceProgram>().WithWebHostBuilder(builder =>
            builder.UseEnvironment("Testing").ConfigureServices(services =>
            {
                services.RemoveAll<LibraryDbContext>();
                services.RemoveAll<DbContextOptions<LibraryDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<LibraryDbContext>>();
                services.AddDbContext<LibraryDbContext>(options => options.UseSqlite(connection));
            }));
        using (var scope = service.Services.CreateScope())
        {
            scope.ServiceProvider.GetRequiredService<LibraryDbContext>().Database.EnsureCreated();
        }
        channel = GrpcChannel.ForAddress("http://localhost", new GrpcChannelOptions
        {
            HttpHandler = service.Server.CreateHandler()
        });
        Rpc = new LibraryRpc.LibraryRpcClient(channel);
    }

    public HttpClient CreateApiClient()
    {
        api ??= new WebApplicationFactory<ServerProgram>().WithWebHostBuilder(builder =>
            builder.UseEnvironment("Testing").ConfigureServices(services =>
                services.AddGrpcClient<LibraryRpc.LibraryRpcClient>(options => options.Address = new Uri("http://localhost"))
                    .ConfigurePrimaryHttpMessageHandler(() => service.Server.CreateHandler())));
        return api.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
    }

    public async Task WithDatabase(Func<LibraryDbContext, Task> action)
    {
        using var scope = service.Services.CreateScope();
        await action(scope.ServiceProvider.GetRequiredService<LibraryDbContext>());
    }

    public async ValueTask DisposeAsync()
    {
        if (api is not null) await api.DisposeAsync();
        channel.Dispose();
        await service.DisposeAsync();
        await connection.DisposeAsync();
    }
}
