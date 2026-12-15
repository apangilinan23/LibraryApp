# LibraryApp

A simple library management app built with .NET, Angular, and SQL featuring a RESTful API that communicates with an internal gRPC backend.

## Architecture

- **libraryapp.client**: Angular web app; sends REST requests to the API.
- **LibraryApp.Server**: ASP.NET Core HTTP API and Swagger; forwards requests to the service.
- **LibraryApp.Service**: Contains gRPC host, business logic, and SQL Server persistence.
- **LibraryApp.Contracts**: shared protobuf and gRPC contracts.
- **LibraryApp.Tests**: unit, functional, integration, and system tests.

```text
Angular client -> HTTP API -> gRPC service -> business logic -> SQL Server
```

## Design decisions and trade-offs

**REST at the edge, gRPC internally.** The assignment asks for HTTP API endpoints and makes gRPC mandatory for internal communication. The client-facing API is therefore REST (`LibraryApp.Server`), and every call is forwarded over gRPC to the service layer (`LibraryApp.Service`), which owns the business logic and data access. This was a deliberate choice over having clients call gRPC directly:

- Browsers cannot call gRPC natively; a pure-gRPC design would require gRPC-Web on the service and a generated gRPC-Web client in Angular.
- REST is easy to consume from any tool, and Swagger makes every endpoint discoverable and testable without gRPC tooling.
- The client-facing HTTP contract is separate from the internal gRPC contract, so each can change independently. The API owns REST conventions (201/404/409 status codes, ProblemDetails errors, query validation), and gRPC status codes are translated at the boundary.

> **Disclaimer — the cost of this approach.** Each operation is defined more than once: a `.proto` message, a REST request/response DTO, and a domain model, with hand-written mapping at both boundaries. Adding a field (for example, an ISBN) touches the proto, the DTOs, both mappings, and the entity. There is also an extra network hop per request. For an app of this size the duplication is the main maintenance drawback, and the extra hop is negligible.
>
> **What I would consider at larger scale:** [gRPC JSON transcoding](https://learn.microsoft.com/aspnet/core/grpc/json-transcoding) (`Microsoft.AspNetCore.Grpc.JsonTranscoding` with `Microsoft.AspNetCore.Grpc.Swagger`) would expose the gRPC service as REST with Swagger and remove the controllers and DTOs, at the cost of less control over the HTTP shape. Alternatively, a compile-time mapper such as Mapperly would remove the hand-written mapping code.

## Setup

If you have cloned the `docker_setup` branch and completed the prerequisites, skip to step 5.

1. Install the .NET 10 SDK, Node.js/npm, and either SQL Server or Docker Desktop with Linux containers. Docker is optional.
2. Clone this repository and check out the `docker_setup` branch.
3. Open `LibraryApp.slnx` in Visual Studio.
   - Your solution should look like this:
   - <img width="640" height="629" alt="image" src="https://github.com/user-attachments/assets/a677bbba-6f71-4544-9efa-4af7afccac3c" />
   - If your solution looks like the following, double-click `LibraryApp.slnx` to load the actual solution:
   - <img width="447" height="311" alt="Screenshot 2026-12-14 094623" src="https://github.com/user-attachments/assets/a9d1b65b-3188-4abb-a0c5-7e4d4491c286" />
4. Open a PowerShell terminal at the repository root. Start Docker Desktop if using Docker.
5. Set up the database using **one** of these options:

   - **Docker (optional):** Follow the [Docker database setup](docker/README.md), then continue to step 6.
   - **Local SQL Server:** Set the `LibraryApp` connection string in `LibraryApp.Service\appsettings.json` to your SQL Server instance, then run:

     ```powershell
     dotnet tool restore
     dotnet restore .\LibraryApp.Service\LibraryApp.Service.csproj
     dotnet ef database update --project .\LibraryApp.Service\LibraryApp.Service.csproj --startup-project .\LibraryApp.Service\LibraryApp.Service.csproj
     ```

     In Development, a connection string previously stored in user secrets or an environment variable takes precedence over `appsettings.json`.

6. Install the client dependencies:

```powershell
Push-Location .\libraryapp.client
npm install
Pop-Location
```

7. Optionally, load demo data into the migrated database:

```powershell
dotnet run --project .\LibraryApp.Service\LibraryApp.Service.csproj -- --seed
```

## Run

In Visual Studio, right click your solution then properties. In **Configure Startup Projects**, select **Multiple startup projects** and set:

| Project | Action |
| --- | --- |
| LibraryApp.Service | Start |
| LibraryApp.Server | Start |
| libraryapp.client | Start |
| LibraryApp.Contracts | None |
| LibraryApp.Tests | None |
| WarmUp | None |

Hit **F5**. Client should reside in <https://127.0.0.1:58844> and Swagger at <https://localhost:7294/swagger> while gRPC service is in <https://localhost:5196>. Trust the local HTTPS development certificate if prompted:
```powershell
dotnet dev-certs https --trust
```

- <img width="1267" height="948" alt="image" src="https://github.com/user-attachments/assets/39173562-4067-48d2-a2b2-2d7b173a69fa" />
- If you encounter errors on the landing page, just try to refresh and make sure gRPC and server applications are up.



Alternatively, run each project in a separate terminal from the repository root.

```powershell
# gRPC service
dotnet run --project .\LibraryApp.Service\LibraryApp.Service.csproj
```

```powershell
# HTTP API
dotnet run --project .\LibraryApp.Server\LibraryApp.Server.csproj --launch-profile https
```

```powershell
# Angular client
Push-Location .\libraryapp.client
npm start
Pop-Location
```

## Test

```powershell
dotnet test .\LibraryApp.Tests\LibraryApp.Tests.csproj
```

Tests are tagged by category, so each level can be run on its own:

| Category | What it covers | Needs SQL Server |
| --- | --- | --- |
| `Unit` | Business services, gRPC service, controllers, mappers and error handlers, with dependencies mocked | No |
| `Functional` | The real HTTP pipeline (routing, model validation, ProblemDetails) with the gRPC client mocked | No |
| `Integration` | The EF Core repository and insight queries against a real, migrated SQL Server database | Yes |
| `System` | Complete user flows: HTTP API → gRPC → service → SQL Server, using both hosts' real startup | Yes |

```powershell
# No database required
dotnet test .\LibraryApp.Tests\LibraryApp.Tests.csproj --filter "Category=Unit|Category=Functional"
```

```powershell
# SQL Server required
dotnet test .\LibraryApp.Tests\LibraryApp.Tests.csproj --filter "Category=Integration|Category=System"
```

The system tests start the real `LibraryApp.Server` and `LibraryApp.Service` hosts in memory with `WebApplicationFactory`. Only the database connection (pointed at an isolated test database) and the API's gRPC transport (an in-memory handler instead of a network port) are replaced.

### SQL Server test prerequisites

The integration and system tests require a reachable SQL Server and permission to create and drop databases. Follow the [Docker test instructions](docker/README.md#run-database-tests) to use the container. Without `LIBRARYAPP_TEST_SQLSERVER`, tests use local SQL Express (`.\SQLEXPRESS`) with Windows authentication.

## Other notes
- The WarmUp exercise is also included in the solution as a Windows Form application.

See [libraryapp.client/README.md](./libraryapp.client/README.md) for client details.
