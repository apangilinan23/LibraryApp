# LibraryApp

Server-first implementation of the assignment's main Library API task. The existing client and WarmUp applications are unchanged.

## Architecture

- **LibraryApp.Server**: ASP.NET Core HTTP API and Swagger UI; communicates with the service through generated gRPC clients. It has no database dependency and does not launch or build the client app.
- **LibraryApp.Service**: separate ASP.NET Core gRPC host. `LibraryGrpcService` is a thin transport adapter; business rules live in `Business`, while `Data` owns EF Core queries and transactional persistence.
- **LibraryApp.Contracts**: shared protobuf messages and generated gRPC client/server contracts.
- **LibraryApp.Tests**: isolated unit tests with Moq for external dependencies; no application hosts or test databases.

Within LibraryApp.Service, DI injects `IBookService`, `IBorrowerService`, `ILendingService`, and `IInsightsService` into the gRPC adapter. Their scoped implementations handle validation, lending rules, and calculations using ordinary .NET inputs/results and `CancellationToken`, without depending on protobuf messages or gRPC types. They depend on the mockable `ILibraryRepository` persistence boundary; DI registers `EfLibraryRepository` as its scoped implementation, sharing the scoped `LibraryDbContext`. The repository performs the existing EF queries and transactional seeding. The adapter converts protobuf messages and timestamps and passes cancellation to the business services. `BusinessExceptionInterceptor` maps typed business failures to gRPC statuses: invalid input to `InvalidArgument`, missing records to `NotFound`, and conflicts to `FailedPrecondition`. Unexpected exceptions retain normal gRPC error handling. The HTTP API's existing status mapping remains unchanged.

```text
Angular frontend -> HTTP API -> gRPC adapter -> Business services -> Repository -> EF Core -> SQL Server
```

Authentication and authorization are outside the assignment scope. The internal gRPC endpoint is local HTTP/2; do not expose this development configuration publicly.

## Prerequisites

- .NET 10 SDK/runtime (or a newer SDK capable of targeting .NET 10).
- Your own SQL Server or SQL Server Express instance, with Windows authentication and permission to create a database.
- SQL Server Management Studio (SSMS) or `sqlcmd` for the optional SQL-script route.

The connection string is in `LibraryApp.Service\appsettings.json` and targets **LibraryApp**. Set its `Server` value to your own SQL Server instance before applying migrations or running the service. `TrustServerCertificate=True` is for local development. Alternatively, override the connection string through `ConnectionStrings__LibraryApp`; do not commit passwords.

## Create the database manually

**Nothing creates or migrates your SQL Server database at application startup.** Choose one route from the repository root:

### Option A: apply the EF Core migration yourself (recommended)

This route does not require installing SSMS or `sqlcmd`.

Open PowerShell in the repository root (`E:\Personal\LibraryApp`), then run:

```powershell
dotnet tool restore
dotnet ef database update --project .\LibraryApp.Service\LibraryApp.Service.csproj --startup-project .\LibraryApp.Service\LibraryApp.Service.csproj
```

The first command restores the repository's EF Core CLI tool. The second creates **LibraryApp** on the SQL Server instance configured in your connection string if the database does not exist, then applies `InitialCreate` to create its tables using Windows authentication. Run it manually only when you are ready to modify the database; starting either server does not apply migrations. Do not use `EnsureCreated` on the SQL Server database.

### Option B: run the supplied SQL script

Open `LibraryApp.Service\Migrations\LibraryApp.sql` in SSMS while connected to your own SQL Server instance, then execute the entire script. It creates `LibraryApp` if absent, selects it, and applies the initial migration with migration-history guards. No SQLCMD mode is required. Do not run individual table batches separately from their migration-history batches.

Alternatively, with `sqlcmd` installed, replace `<your-sql-server-instance>` with your instance name:

```powershell
sqlcmd -S "<your-sql-server-instance>" -E -b -i .\LibraryApp.Service\Migrations\LibraryApp.sql
```

Application tables use explicit singular names: **Book**, **Borrower**, **Loan**. Plural DbSet property names do not affect table names. EF's standard `__EFMigrationsHistory` table tracks applied migrations. Foreign keys restrict deletion, checks enforce positive page counts and valid return times, and a filtered unique index prevents two active loans for the same book. Returning a loan also uses optimistic concurrency protection.

## Seed demo data (recommended)

After creating the database and tables using either option above, we recommend seeding the demo data as the next setup step. Run this command manually from the repository root:

```powershell
dotnet run --project .\LibraryApp.Service\LibraryApp.Service.csproj -- --seed
```

The command uses your configured SQL Server connection, seeds the data, and exits without starting the gRPC server. It does not create the database or apply migrations. Normal server startup does not seed data.

The seeder inserts **50 books**, **30 demo borrowers**, and **20 loans** in a single transaction. Loans reference the inserted books and borrowers through EF navigation properties, so foreign keys use the database-generated IDs. The sample includes 14 returned loans, six active loans on different books, and 36 never-borrowed books. Loan timestamps are fixed, varied UTC dates from November 1 through December 15, 2026, and loan periods for each book do not overlap. Some sample dates may be in the future.

Seeding only occurs when all three application tables are empty. If any table already contains data, the command logs that seeding was skipped and leaves every record unchanged; running it again does not add duplicates.

Try the insights with a time frame of `2026-11-01T00:00:00Z` to `2026-12-16T00:00:00Z`. Dune has three loans, Demo Reader One has four loans, and the first reader's returned Dune loan has a reading pace of 100 pages/day. Foundation is related to Dune through all three borrowers. The command logs the generated loan ID and reading-pace route; get book and borrower IDs from the API's list endpoints rather than assuming fixed IDs.

## Later model changes

From the repository root, create a migration and generate its SQL script:

```powershell
dotnet ef migrations add YourMigrationName --project .\LibraryApp.Service\LibraryApp.Service.csproj --startup-project .\LibraryApp.Service\LibraryApp.Service.csproj
dotnet ef migrations script --idempotent --project .\LibraryApp.Service\LibraryApp.Service.csproj --startup-project .\LibraryApp.Service\LibraryApp.Service.csproj --output .\migration.sql
```

These commands do not update the database. To apply the migration manually, open `migration.sql` in SSMS, connect to your configured SQL Server instance, select the **LibraryApp** database, review the script, and execute the entire script.

Alternatively, apply pending migrations directly instead of executing the SQL script:

```powershell
dotnet ef database update --project .\LibraryApp.Service\LibraryApp.Service.csproj --startup-project .\LibraryApp.Service\LibraryApp.Service.csproj
```

A newly generated EF SQL script assumes the target database already exists; the supplied initial `LibraryApp.sql` adds the database-creation preamble.

## Run the servers

After manually creating the database, choose one of these options. Both LibraryApp.Service and LibraryApp.Server must be running for the library endpoints to work.

### Option A: start both projects from Visual Studio

1. Open the solution, right-click it in Solution Explorer, and select **Configure Startup Projects**.
2. Select **Multiple startup projects** and configure the actions:

   | Project | Action |
   | --- | --- |
   | LibraryApp.Service | Start |
   | LibraryApp.Server | Start |
   | libraryapp.client | None |
   | WarmUp | None |
   | LibraryApp.Contracts | None |
   | LibraryApp.Tests | None |

3. Move **LibraryApp.Service** above **LibraryApp.Server** in the startup order. Select the Server's **https** launch profile/debug target.
4. Apply the configuration and press **F5** (debugging) or **Ctrl+F5** (without debugging). Accept the HTTPS development certificate trust prompt if shown.

The gRPC service listens on `http://localhost:5196`, and the Server launch profile opens Swagger at **https://localhost:7294/swagger**.

### Option B: start both projects from PowerShell

Use two terminals from the repository root:

```powershell
# Terminal 1: gRPC service, HTTP/2 on localhost:5196
dotnet run --project .\LibraryApp.Service\LibraryApp.Service.csproj
```

```powershell
# Terminal 2: Swagger-enabled HTTP API
dotnet dev-certs https --trust
dotnet run --project .\LibraryApp.Server\LibraryApp.Server.csproj --launch-profile https
```

Open **https://localhost:7294/swagger**. The OpenAPI document is at `/swagger/v1/swagger.json`. The service address is configured under `LibraryService:Address` in the API's settings.

Use the seeded demo data above to query insights. You can also use Swagger and the requests in `LibraryApp.Server\LibraryApp.Server.http` to create a book, create a borrower, borrow, and return. Replace the example IDs with those returned by the API.

## HTTP API

| Method | Route | Purpose |
| --- | --- | --- |
| GET / POST | `/api/books` | List inventory / create a book |
| PUT / DELETE | `/api/books/{id}` | Update / delete a book |
| GET / POST | `/api/borrowers` | List / create borrowers |
| PUT / DELETE | `/api/borrowers/{id}` | Update / delete a borrower |
| GET / POST | `/api/loans` | List loans / borrow a book |
| GET / DELETE | `/api/loans/{id}` | Retrieve / delete a loan |
| PUT | `/api/loans/{id}/return` | Return a loan |
| GET | `/api/insights/most-borrowed-books?limit=10` | Rank books by total loans |
| GET | `/api/insights/top-borrowers?from=2026-11-01T00:00:00Z&to=2026-12-16T00:00:00Z&limit=10` | Rank borrowers within a time frame |
| GET | `/api/insights/loans/{id}/reading-pace` | Estimate pages/day for a returned loan |
| GET | `/api/insights/books/{id}/related?limit=10` | Other books read by the same borrowers |

Rules and assumptions:

- Each book record represents one lendable copy; availability means it has no active loan.
- Book and borrower updates use the same fields and validation as creation. Deleting a book or borrower with any loan history returns 409; delete its loans first if the history should be removed.
- Deleting a loan permanently removes it from history and insights; deleting an active loan makes its book available. Successful deletes return 204.
- Borrow/return timestamps are supplied by the caller. Use ISO 8601 with `Z` or an explicit offset; timestamps are normalized and stored as UTC.
- Time-frame filtering uses the borrow timestamp, includes `from`, and excludes `to`; both values are required and `from < to`.
- Rankings count all loans, including currently active loans. Books/borrowers without matching loans are omitted. Ties are ordered by ascending ID. `limit` defaults to 10 and must be 1-100.
- Related-book `borrowCount` means **distinct shared borrowers**, not repeated loans; the requested book is excluded.
- Reading pace = page count / elapsed fractional days, assuming continuous reading. It is reported per returned loan and includes the borrower ID. Unreturned loans yield 409; return times must be strictly after borrow times.
- Invalid requests yield 400, missing records 404, lending conflicts 409, and an unavailable service 503. Errors use Problem Details, and service failures are logged. Internal failure details are not exposed.

## Run the tests

```powershell
dotnet test .\LibraryApp.Tests\LibraryApp.Tests.csproj
```

Or build the test project and use Visual Studio Test Explorer. Run a category with, for example:

```powershell
dotnet test .\LibraryApp.Tests\LibraryApp.Tests.csproj --filter "Category=Unit"
```

All current tests are isolated unit tests. The original TDD cycle used hosted integration tests; those tests have been replaced with mocks at the user's request. `TestApplication`, SQLite, and TestServer are no longer used.

Tests use **Moq** for business-service interfaces, `ILibraryRepository`, generated gRPC clients, `ServerCallContext`, interceptor continuations, and logging dependencies where applicable. Business services run against strict repository mocks to verify validation, lending rules, reading pace, and persistence delegation. Seeder tests inspect the connected entity graph passed to mocked persistence and verify skip/failure propagation. Controller tests call actions directly with mocked gRPC replies, while exception-handler tests inspect logged Problem Details in memory. Adapter/interceptor tests verify protobuf mapping, cancellation, and business-error status mapping. Pure calculations and offline migration metadata/SQL generation run directly because they require no external operations. Swagger metadata is generated without starting an application host.

**Coverage trade-off:** this suite no longer verifies real HTTP/gRPC wiring, MVC model binding and automatic request validation, EF query translation/aggregation, SQL constraints or concurrency enforcement, transactional seeding/idempotency, or complete end-to-end flows. Mocked results do not prove those integrations work. Verify these manually after applying the migration, or reintroduce separate integration/system tests if that coverage is needed. Tests do not connect to SQL Server, apply migrations, or seed your database.
