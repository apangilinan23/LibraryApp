using System.Net;
using System.Net.Http.Json;
using LibraryApp.Contracts;
using LibraryApp.Server;
using LibraryApp.Service;
using LibraryApp.Service.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace LibraryApp.Tests;

/// <summary>
/// Runs the real HTTP API and the real gRPC service (their own Program.cs startup) in memory,
/// wired together over gRPC, against an isolated SQL Server database.
/// Only the database connection and the API's gRPC transport are replaced.
/// </summary>
internal sealed class LibrarySystemHarness : IAsyncDisposable
{
    private readonly SqlServerTestDatabase database;
    private readonly WebApplicationFactory<ServiceProgram> service;
    private readonly WebApplicationFactory<ServerProgram> api;

    private LibrarySystemHarness(SqlServerTestDatabase database, WebApplicationFactory<ServiceProgram> service,
        WebApplicationFactory<ServerProgram> api)
    {
        this.database = database;
        this.service = service;
        this.api = api;
        Http = api.CreateClient();
    }

    public HttpClient Http { get; }

    public static async Task<LibrarySystemHarness> StartAsync()
    {
        var database = await SqlServerTestDatabase.CreateAsync();
        var service = new WebApplicationFactory<ServiceProgram>().WithWebHostBuilder(builder =>
            builder.ConfigureServices(services =>
            {
                // Point the service's real registrations at the isolated test database, never the app database.
                services.RemoveAll<DbContextOptions<LibraryDbContext>>();
                services.RemoveAll<IDbContextOptionsConfiguration<LibraryDbContext>>();
                services.AddDbContext<LibraryDbContext>(options => options.UseSqlServer(database.ConnectionString));
            }));
        var api = new WebApplicationFactory<ServerProgram>().WithWebHostBuilder(builder =>
            builder.ConfigureServices(services =>
                services.AddGrpcClient<LibraryRpc.LibraryRpcClient>(options => options.Address = service.Server.BaseAddress)
                    .ConfigurePrimaryHttpMessageHandler(() => service.Server.CreateHandler())));
        return new LibrarySystemHarness(database, service, api);
    }

    public LibraryDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<LibraryDbContext>().UseSqlServer(database.ConnectionString).Options);

    public async Task<T> CreatedAsync<T>(string url, object body)
    {
        var response = await Http.PostAsJsonAsync(url, body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<T>() ?? throw new InvalidOperationException($"Empty body from {url}.");
    }

    public async Task<T> OkAsync<T>(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<T>() ?? throw new InvalidOperationException("Empty response body.");
    }

    public async ValueTask DisposeAsync()
    {
        Http.Dispose();
        await api.DisposeAsync();
        await service.DisposeAsync();
        await database.DisposeAsync();
    }
}
