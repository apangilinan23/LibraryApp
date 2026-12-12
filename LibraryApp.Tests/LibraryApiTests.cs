using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace LibraryApp.Tests;

public sealed class LibraryApiTests
{
    [Fact]
    [Trait("Category", "Functional")]
    public async Task SwaggerDescribesAllBusinessEndpoints()
    {
        await using var app = new TestApplication();
        using var client = app.CreateApiClient();
        using var response = await client.GetAsync("/swagger/v1/swagger.json");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var paths = document.RootElement.GetProperty("paths");
        foreach (var path in new[] { "/api/books", "/api/borrowers", "/api/loans", "/api/loans/{id}/return",
            "/api/insights/most-borrowed-books", "/api/insights/top-borrowers", "/api/insights/loans/{id}/reading-pace", "/api/insights/books/{id}/related" })
        {
            Assert.True(paths.TryGetProperty(path, out _), $"Missing Swagger path: {path}");
        }
    }

    [Theory]
    [InlineData("/api/insights/most-borrowed-books?limit=0", HttpStatusCode.BadRequest)]
    [InlineData("/api/insights/top-borrowers?from=2026-01-02T00:00:00Z&to=2026-01-01T00:00:00Z", HttpStatusCode.BadRequest)]
    [InlineData("/api/insights/books/999/related", HttpStatusCode.NotFound)]
    [Trait("Category", "Functional")]
    public async Task ErrorsAreProblemDetails(string path, HttpStatusCode status)
    {
        await using var app = new TestApplication();
        using var client = app.CreateApiClient();
        using var response = await client.GetAsync(path);
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal((int)status, document.RootElement.GetProperty("status").GetInt32());
    }

    [Fact]
    [Trait("Category", "Functional")]
    public async Task BlankBookAndMissingTimeFrameAreRejected()
    {
        await using var app = new TestApplication();
        using var client = app.CreateApiClient();
        using var invalidBook = await client.PostAsJsonAsync("/api/books", new { title = " ", author = "Author", pageCount = 0 });
        Assert.Equal(HttpStatusCode.BadRequest, invalidBook.StatusCode);
        using var invalidDates = await client.GetAsync("/api/insights/top-borrowers");
        Assert.Equal(HttpStatusCode.BadRequest, invalidDates.StatusCode);
    }

    [Fact]
    [Trait("Category", "System")]
    public async Task CompleteFlowUsesHttpGrpcAndDatabase()
    {
        await using var app = new TestApplication();
        using var client = app.CreateApiClient();
        using var bookResponse = await client.PostAsJsonAsync("/api/books", new { title = "Dune", author = "Frank Herbert", pageCount = 300 });
        Assert.Equal(HttpStatusCode.Created, bookResponse.StatusCode);
        using var book = JsonDocument.Parse(await bookResponse.Content.ReadAsStringAsync());
        var bookId = book.RootElement.GetProperty("id").GetInt32();
        using var borrowerResponse = await client.PostAsJsonAsync("/api/borrowers", new { name = "Alice" });
        Assert.Equal(HttpStatusCode.Created, borrowerResponse.StatusCode);
        using var borrower = JsonDocument.Parse(await borrowerResponse.Content.ReadAsStringAsync());
        var borrowerId = borrower.RootElement.GetProperty("id").GetInt32();
        using var loanResponse = await client.PostAsJsonAsync("/api/loans", new { bookId, borrowerId, borrowedAt = "2026-01-01T00:00:00Z" });
        Assert.Equal(HttpStatusCode.Created, loanResponse.StatusCode);
        using var loan = JsonDocument.Parse(await loanResponse.Content.ReadAsStringAsync());
        var loanId = loan.RootElement.GetProperty("id").GetInt32();
        Assert.Equal(JsonValueKind.Null, loan.RootElement.GetProperty("returnedAt").ValueKind);
        using var conflict = await client.PostAsJsonAsync("/api/loans", new { bookId, borrowerId, borrowedAt = "2026-01-02T00:00:00Z" });
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        using var returned = await client.PutAsJsonAsync($"/api/loans/{loanId}/return", new { returnedAt = "2026-01-04T00:00:00Z" });
        Assert.Equal(HttpStatusCode.OK, returned.StatusCode);
        using var pace = JsonDocument.Parse(await client.GetStringAsync($"/api/insights/loans/{loanId}/reading-pace"));
        Assert.Equal(100, pace.RootElement.GetProperty("pagesPerDay").GetDouble());
        Assert.Equal(borrowerId, pace.RootElement.GetProperty("borrowerId").GetInt32());
        using var rankings = JsonDocument.Parse(await client.GetStringAsync("/api/insights/most-borrowed-books"));
        Assert.Equal(1, rankings.RootElement.GetArrayLength());
        Assert.Equal(bookId, rankings.RootElement[0].GetProperty("bookId").GetInt32());
        Assert.Equal(1, rankings.RootElement[0].GetProperty("borrowCount").GetInt32());
        using var books = JsonDocument.Parse(await client.GetStringAsync("/api/books"));
        Assert.True(books.RootElement[0].GetProperty("isAvailable").GetBoolean());
        using var borrowers = JsonDocument.Parse(await client.GetStringAsync("/api/borrowers"));
        Assert.Equal(borrowerId, borrowers.RootElement[0].GetProperty("id").GetInt32());
        using var top = JsonDocument.Parse(await client.GetStringAsync(
            "/api/insights/top-borrowers?from=2026-01-01T00:00:00Z&to=2026-02-01T00:00:00Z"));
        Assert.Equal(1, top.RootElement.GetArrayLength());
        Assert.Equal(borrowerId, top.RootElement[0].GetProperty("borrowerId").GetInt32());
        Assert.Equal(1, top.RootElement[0].GetProperty("borrowCount").GetInt32());
        using var related = JsonDocument.Parse(await client.GetStringAsync($"/api/insights/books/{bookId}/related"));
        Assert.Equal(0, related.RootElement.GetArrayLength());
    }
}
