# LibraryApp

A library management app with an Angular client, an HTTP API, and a gRPC service.

## Architecture

- **libraryapp.client**: Angular web app; sends REST requests to the API.
- **LibraryApp.Server**: ASP.NET Core HTTP API and Swagger; forwards requests to the service.
- **LibraryApp.Service**: gRPC host containing business logic and SQL Server persistence.
- **LibraryApp.Contracts**: shared protobuf and gRPC contracts.
- **LibraryApp.Tests**: unit tests.

```text
Angular client -> HTTP API -> gRPC service -> business logic -> SQL Server
```

## Setup

Install the .NET 10 SDK, Node.js/npm, and Docker Desktop (or Docker Engine with
Compose). Start Docker with Linux containers. The commands below use PowerShell
from the repository root.

1. Copy `.env.example` to `.env` and replace the placeholder with a local SQL
   Server password. Use at least 8 characters with uppercase and lowercase
   letters, numbers, and a symbol. For the commands below, use `!`, `_`, or `-`
   for symbols and avoid `$`, semicolons, and quotes.

```powershell
Copy-Item .env.example .env
```

2. Store the same password in the service's development user secrets. Enter it
   when prompted; do not commit `.env` or put credentials in `appsettings.json`.
   User secrets are stored unencrypted on your machine and are for local
   development only.

```powershell
$password = Read-Host "SQL Server password from .env"
dotnet user-secrets set "ConnectionStrings:LibraryApp" "Server=127.0.0.1,14333;Database=LibraryApp;User Id=sa;Password=$password;TrustServerCertificate=True" --project .\LibraryApp.Service\LibraryApp.Service.csproj
Remove-Variable password
```

3. Start SQL Server and wait until `docker compose ps` reports the container as
   healthy. SQL Server runs in a container, while the app runs on the host.

```powershell
docker compose up -d
docker compose ps
```

4. Create the database, apply the EF Core migrations, and install the client
   dependencies. The migrations define the schema; no separate SQL creation
   script is needed.

```powershell
dotnet tool restore
dotnet ef database update --project .\LibraryApp.Service\LibraryApp.Service.csproj --startup-project .\LibraryApp.Service\LibraryApp.Service.csproj
Push-Location .\libraryapp.client
npm install
Pop-Location
```

Migrations are not applied automatically at startup. To load optional demo
data after creating the database:

```powershell
dotnet run --project .\LibraryApp.Service\LibraryApp.Service.csproj -- --seed
```

The container uses a persistent Docker volume. `docker compose down` stops and
removes the container without deleting the database. The Docker database is
separate from any existing local SQL Server database; existing data is not
copied automatically. The `sa` password is initialized when the volume is
created, so editing `.env` later does not change it in an existing database.

The development secret overrides the connection string in `appsettings.json`.
Environment variables take precedence over user secrets; set
`ConnectionStrings__LibraryApp` if you need to use another SQL Server instance.
For non-development environments, supply the connection string through secure
environment-specific configuration.

## Run

In Visual Studio, right click `LibraryApp.slnx`, then properties. In **Configure Startup Projects**, select **Multiple startup projects** and set:

| Project | Action |
| --- | --- |
| LibraryApp.Service | Start |
| LibraryApp.Server | Start |
| libraryapp.client | Start |
| LibraryApp.Contracts | None |
| LibraryApp.Tests | None |
| WarmUp | None |

Place the service before the server, select the server's **https** launch profile, and press **F5**. Open the client at <https://127.0.0.1:58844> or Swagger at <https://localhost:7294/swagger>. Trust the local HTTPS development certificate if prompted:

```powershell
dotnet dev-certs https --trust
```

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

See [libraryapp.client/README.md](./libraryapp.client/README.md) for client details.
